using System.Collections.Generic;
using System.Linq;
using TowerDefense.Gameplay;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;

namespace TowerDefense.Editor
{
    public static class WireRenLv4
    {
        [MenuItem("TowerDefense/Build & Wire Ren Lv4 Evolution")]
        public static void Run()
        {
            const string idlePath = "Assets/Art/Defenders/Ren/Ren_Lv4_Idle_4Dir.png";
            const string atkPath  = "Assets/Art/Defenders/Ren/Ren_Lv4_Attack_East.png";

            SliceSheet(idlePath, 64, 64, 4, "RenLv4_Idle", 38f, new Vector2(0.5f, 0.14f));
            SliceSheet(atkPath,  88, 88, 9, "RenLv4_Atk",  38f, new Vector2(0.5f, 0.20f));

            Sprite[] atkFrames = AssetDatabase.LoadAllAssetsAtPath(atkPath)
                .OfType<Sprite>()
                .OrderBy(s => s.name)
                .ToArray();

            if (atkFrames.Length < 9)
            {
                Debug.LogError($"[WireRenLv4] Expected 9 attack frames, got {atkFrames.Length}");
                return;
            }

            const string animDir = "Assets/Animations/Defenders";
            if (!AssetDatabase.IsValidFolder(animDir))
            {
                AssetDatabase.CreateFolder("Assets/Animations", "Defenders");
            }

            AnimationClip idleClip = CreateSpriteClip($"{animDir}/Ren_Lv4_Idle.anim", new[] { atkFrames[0] }, 6f, true, -1);
            AnimationClip atkClip  = CreateSpriteClip($"{animDir}/Ren_Lv4_Attack.anim", atkFrames, 14f, false, 4);

            string ctrlPath = $"{animDir}/Ren_Lv4_Controller.controller";
            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(ctrlPath) != null)
            {
                AssetDatabase.DeleteAsset(ctrlPath);
            }

            AnimatorController ctrl = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);
            ctrl.AddParameter("Attack", AnimatorControllerParameterType.Trigger);

            var sm = ctrl.layers[0].stateMachine;
            var idleState = sm.AddState("Idle");
            idleState.motion = idleClip;
            sm.defaultState = idleState;

            var atkState = sm.AddState("Attack");
            atkState.motion = atkClip;

            var toAtk = idleState.AddTransition(atkState);
            toAtk.hasExitTime = false;
            toAtk.duration = 0f;
            toAtk.AddCondition(AnimatorConditionMode.If, 0f, "Attack");

            var backIdle = atkState.AddTransition(idleState);
            backIdle.hasExitTime = true;
            backIdle.exitTime = 0.95f;
            backIdle.duration = 0f;

            EditorUtility.SetDirty(ctrl);

            // Also build Mira Lv4 Archmage controller (using east pose until PixelLab attack frames are added)
            const string miraIdlePath = "Assets/Art/Defenders/Mira/Mira_Lv4_Idle_4Dir.png";
            AnimatorController miraCtrl = null;
            if (System.IO.File.Exists(miraIdlePath))
            {
                SliceSheet(miraIdlePath, 64, 64, 4, "MiraLv4_Idle", 38f, new Vector2(0.5f, 0.14f));
                Sprite[] miraFrames = AssetDatabase.LoadAllAssetsAtPath(miraIdlePath)
                    .OfType<Sprite>()
                    .OrderBy(s => s.name)
                    .ToArray();
                if (miraFrames.Length >= 2)
                {
                    Sprite east = miraFrames[1]; // index 1 = east
                    AnimationClip mIdle = CreateSpriteClip($"{animDir}/Mira_Lv4_Idle.anim", new[] { east }, 6f, true, -1);
                    AnimationClip mAtk  = CreateSpriteClip($"{animDir}/Mira_Lv4_Attack.anim", new[] { east, east, east, east }, 12f, false, 1);

                    string mCtrlPath = $"{animDir}/Mira_Lv4_Controller.controller";
                    if (AssetDatabase.LoadAssetAtPath<AnimatorController>(mCtrlPath) != null)
                        AssetDatabase.DeleteAsset(mCtrlPath);

                    miraCtrl = AnimatorController.CreateAnimatorControllerAtPath(mCtrlPath);
                    miraCtrl.AddParameter("Attack", AnimatorControllerParameterType.Trigger);
                    var msm = miraCtrl.layers[0].stateMachine;
                    var mIdleSt = msm.AddState("Idle"); mIdleSt.motion = mIdle; msm.defaultState = mIdleSt;
                    var mAtkSt  = msm.AddState("Attack"); mAtkSt.motion = mAtk;
                    var mt1 = mIdleSt.AddTransition(mAtkSt); mt1.hasExitTime = false; mt1.duration = 0f; mt1.AddCondition(AnimatorConditionMode.If, 0f, "Attack");
                    var mt2 = mAtkSt.AddTransition(mIdleSt); mt2.hasExitTime = true; mt2.exitTime = 0.95f; mt2.duration = 0f;
                    EditorUtility.SetDirty(miraCtrl);
                }
            }

            AssetDatabase.SaveAssets();

            for (int s = 1; s <= 15; s++)
            {
                string scenePath = $"Assets/Scenes/Stage_{s:D2}.unity";
                var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
                var gm = UnityEngine.Object.FindAnyObjectByType<TDGameManager>();
                if (gm != null && gm.defenders != null)
                {
                    foreach (var d in gm.defenders)
                    {
                        if (d != null && d.id == "Ren")
                        {
                            d.tier4AnimatorController = ctrl;
                            d.tier7AnimatorController = ctrl;
                        }
                        else if (d != null && d.id == "Mira" && miraCtrl != null)
                        {
                            d.tier4AnimatorController = miraCtrl;
                            d.tier7AnimatorController = miraCtrl;
                        }
                    }
                    EditorUtility.SetDirty(gm);
                }
                EditorSceneManager.SaveScene(scene);
            }

            EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity", OpenSceneMode.Single);
            AssetDatabase.SaveAssets();
            Debug.Log("[WireRenLv4] Built Ren_Lv4_Controller and wired to Ren Lv4 & Lv7 across all 15 stages!");
        }

        private static AnimationClip CreateSpriteClip(string path, Sprite[] frames, float fps, bool loop, int hitEventFrame)
        {
            AnimationClip clip = new AnimationClip { frameRate = fps };
            EditorCurveBinding binding = EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite");
            ObjectReferenceKeyframe[] keys = new ObjectReferenceKeyframe[frames.Length];
            for (int i = 0; i < frames.Length; i++)
            {
                keys[i] = new ObjectReferenceKeyframe { time = i / fps, value = frames[i] };
            }
            AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);

            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = loop;
            AnimationUtility.SetAnimationClipSettings(clip, settings);

            if (hitEventFrame >= 0 && hitEventFrame < frames.Length)
            {
                AnimationUtility.SetAnimationEvents(clip, new[]
                {
                    new AnimationEvent { time = hitEventFrame / fps, functionName = "OnAttackHitFrame" }
                });
            }

            if (AssetDatabase.LoadAssetAtPath<AnimationClip>(path) != null)
                AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(clip, path);
            return clip;
        }

        private static void SliceSheet(string assetPath, int cellW, int cellH, int count, string prefix, float ppu, Vector2 pivot)
        {
            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null) return;

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.spritePixelsPerUnit = ppu;
            importer.maxTextureSize = 2048;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.SaveAndReimport();

            var factory = new SpriteDataProviderFactories();
            factory.Init();
            ISpriteEditorDataProvider dp = factory.GetSpriteEditorDataProviderFromObject(importer);
            dp.InitSpriteEditorDataProvider();

            var rects = new List<SpriteRect>(count);
            var pairs = new List<SpriteNameFileIdPair>(count);
            for (int i = 0; i < count; i++)
            {
                string name = $"{prefix}_{i:D2}";
                GUID guid = GUID.Generate();
                rects.Add(new SpriteRect
                {
                    name = name,
                    spriteID = guid,
                    rect = new Rect(i * cellW, 0, cellW, cellH),
                    alignment = SpriteAlignment.Custom,
                    pivot = pivot
                });
                pairs.Add(new SpriteNameFileIdPair(name, guid));
            }

            dp.SetSpriteRects(rects.ToArray());
            var np = dp.GetDataProvider<ISpriteNameFileIdDataProvider>();
            if (np != null) np.SetNameFileIdPairs(pairs);
            dp.Apply();
            importer.SaveAndReimport();
        }
    }
}
