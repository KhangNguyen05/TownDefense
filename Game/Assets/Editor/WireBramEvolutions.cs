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
    public static class WireBramEvolutions
    {
        [MenuItem("TowerDefense/Build & Wire Bram Lv4 & Lv7 Evolutions")]
        public static void Run()
        {
            const string lv4Path = "Assets/Art/Defenders/Bram/Bram_Lv4_Sheet.png";
            const string lv7Path = "Assets/Art/Defenders/Bram/Bram_Lv7_Sheet.png";
            const string animDir = "Assets/Animations/Defenders";

            if (!AssetDatabase.IsValidFolder(animDir))
                AssetDatabase.CreateFolder("Assets/Animations", "Defenders");

            AnimatorController lv4Ctrl = BuildController(lv4Path, "Bram_Lv4", 38f, animDir);
            AnimatorController lv7Ctrl = BuildController(lv7Path, "Bram_Lv7", 36f, animDir);

            if (lv4Ctrl == null || lv7Ctrl == null)
            {
                Debug.LogError("[WireBramEvolutions] Failed to build Bram Lv4 or Lv7 controller!");
                return;
            }

            AssetDatabase.SaveAssets();

            int wiredCount = 0;
            for (int s = 1; s <= 15; s++)
            {
                string scenePath = $"Assets/Scenes/Stage_{s:D2}.unity";
                var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);

                // Reload controllers after OpenScene(Single) for Unity 6 safety
                RuntimeAnimatorController c4 = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>($"{animDir}/Bram_Lv4_Controller.controller");
                RuntimeAnimatorController c7 = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>($"{animDir}/Bram_Lv7_Controller.controller");

                var gm = UnityEngine.Object.FindAnyObjectByType<TDGameManager>();
                if (gm != null && gm.defenders != null)
                {
                    foreach (var d in gm.defenders)
                    {
                        if (d != null && d.id == "Bram")
                        {
                            d.tier4AnimatorController = c4;
                            d.tier7AnimatorController = c7;
                            wiredCount++;
                        }
                    }
                    EditorUtility.SetDirty(gm);
                }
                EditorSceneManager.SaveScene(scene);
            }

            EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity", OpenSceneMode.Single);
            AssetDatabase.SaveAssets();
            Debug.Log($"[WireBramEvolutions] Built & wired Bram_Lv4 (Lv4-6) & Bram_Lv7 (Lv7) across {wiredCount} stages!");
        }

        private static AnimatorController BuildController(string sheetPath, string namePrefix, float ppu, string animDir)
        {
            SliceSheet(sheetPath, 64, 64, 4, namePrefix, ppu, new Vector2(0.5f, 0.14f));
            Sprite[] frames = AssetDatabase.LoadAllAssetsAtPath(sheetPath)
                .OfType<Sprite>()
                .OrderBy(s => s.name)
                .ToArray();

            if (frames.Length < 4)
            {
                Debug.LogError($"[WireBramEvolutions] Expected 4 frames in {sheetPath}, got {frames.Length}");
                return null;
            }

            // Idle = Frame 0 (consistent hero stance); Attack = Frame 0 -> Frame 1 (wind-up) -> Frame 2 (cleave + hit event) -> Frame 3 (recover)
            AnimationClip idleClip = CreateSpriteClip($"{animDir}/{namePrefix}_Idle.anim", new[] { frames[0] }, 6f, true, -1);
            AnimationClip atkClip  = CreateSpriteClip($"{animDir}/{namePrefix}_Attack.anim", new[] { frames[0], frames[1], frames[2], frames[3] }, 10f, false, 2);

            string ctrlPath = $"{animDir}/{namePrefix}_Controller.controller";
            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(ctrlPath) != null)
                AssetDatabase.DeleteAsset(ctrlPath);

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
            return ctrl;
        }

        private static AnimationClip CreateSpriteClip(string path, Sprite[] frames, float fps, bool loop, int hitEventFrame)
        {
            AnimationClip clip = new AnimationClip { frameRate = fps };
            EditorCurveBinding binding = EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite");
            ObjectReferenceKeyframe[] keys = new ObjectReferenceKeyframe[frames.Length];
            for (int i = 0; i < frames.Length; i++)
                keys[i] = new ObjectReferenceKeyframe { time = i / fps, value = frames[i] };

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
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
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
