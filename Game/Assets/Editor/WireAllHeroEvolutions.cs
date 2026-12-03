using System.Collections.Generic;
using System.IO;
using System.Linq;
using TowerDefense.Gameplay;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;

namespace TowerDefense.Editor
{
    public static class WireAllHeroEvolutions
    {
        [MenuItem("TowerDefense/Wire All Hero Lv4 & Lv7 Evolutions")]
        public static void Run()
        {
            const string animDir = "Assets/Animations/Defenders";
            if (!AssetDatabase.IsValidFolder(animDir))
                AssetDatabase.CreateFolder("Assets/Animations", "Defenders");

            // 1. Mira Lv4 (9-frame 88x88 east spell-cast strip!)
            BuildStripController("Assets/Art/Defenders/Mira/Mira_Lv4_Attack_East.png", "Mira_Lv4", 88, 88, 9, 38f, new Vector2(0.5f, 0.20f), 14f, 4, animDir);

            // 2. Oru Lv1 (base quadruped cat matching Lv4 & Lv7!), Oru Lv4, Oru Lv7
            if (File.Exists("Assets/Art/Defenders/Oru/Oru_Lv1_Attack_East.png"))
                BuildStripController("Assets/Art/Defenders/Oru/Oru_Lv1_Attack_East.png", "Oru_Lv1", 92, 92, 9, 46f, new Vector2(0.5f, 0.22f), 14f, 4, animDir);
            BuildStripController("Assets/Art/Defenders/Oru/Oru_Lv4_Attack_East.png", "Oru_Lv4", 92, 92, 9, 44f, new Vector2(0.5f, 0.22f), 14f, 4, animDir);

            // 3. Oru Lv7 (9-frame 92x92 east celestial lightning strike strip!)
            BuildStripController("Assets/Art/Defenders/Oru/Oru_Lv7_Attack_East.png", "Oru_Lv7", 92, 92, 9, 42f, new Vector2(0.5f, 0.22f), 14f, 4, animDir);

            // 4. Optional Ren Lv7 & Mira Lv7 if present on disk
            if (File.Exists("Assets/Art/Defenders/Ren/Ren_Lv7_Attack_East.png"))
                BuildStripController("Assets/Art/Defenders/Ren/Ren_Lv7_Attack_East.png", "Ren_Lv7", 88, 88, 9, 36f, new Vector2(0.5f, 0.20f), 14f, 4, animDir);
            if (File.Exists("Assets/Art/Defenders/Mira/Mira_Lv7_Attack_East.png"))
                BuildStripController("Assets/Art/Defenders/Mira/Mira_Lv7_Attack_East.png", "Mira_Lv7", 92, 92, 9, 38f, new Vector2(0.5f, 0.22f), 14f, 4, animDir);

            AssetDatabase.SaveAssets();

            for (int s = 1; s <= 15; s++)
            {
                string scenePath = $"Assets/Scenes/Stage_{s:D2}.unity";
                var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);

                // Reload controllers AFTER OpenScene(Single) for Unity 6 safety
                var ren4  = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>($"{animDir}/Ren_Lv4_Controller.controller");
                var ren7  = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>($"{animDir}/Ren_Lv7_Controller.controller") ?? ren4;
                var bram4 = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>($"{animDir}/Bram_Lv4_Controller.controller");
                var bram7 = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>($"{animDir}/Bram_Lv7_Controller.controller") ?? bram4;
                var mira4 = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>($"{animDir}/Mira_Lv4_Controller.controller");
                var mira7 = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>($"{animDir}/Mira_Lv7_Controller.controller") ?? mira4;
                var oru1  = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>($"{animDir}/Oru_Lv1_Controller.controller");
                Sprite oru1Icon = AssetDatabase.LoadAllAssetsAtPath("Assets/Art/Defenders/Oru/Oru_Lv1_Attack_East.png").OfType<Sprite>().OrderBy(sp => sp.name).FirstOrDefault();
                var oru4  = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>($"{animDir}/Oru_Lv4_Controller.controller");
                var oru7  = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>($"{animDir}/Oru_Lv7_Controller.controller") ?? oru4;

                var gm = UnityEngine.Object.FindAnyObjectByType<TDGameManager>();
                if (gm != null && gm.defenders != null)
                {
                    foreach (var d in gm.defenders)
                    {
                        if (d == null) continue;
                        if (d.id == "Ren" && ren4 != null)   { d.tier4AnimatorController = ren4;  d.tier7AnimatorController = ren7; }
                        if (d.id == "Bram" && bram4 != null) { d.tier4AnimatorController = bram4; d.tier7AnimatorController = bram7; }
                        if (d.id == "Mira" && mira4 != null) { d.tier4AnimatorController = mira4; d.tier7AnimatorController = mira7; }
                        if (d.id == "Oru" && oru4 != null)
                        {
                            if (oru1 != null) d.animatorController = oru1;
                            if (oru1Icon != null) d.defaultSprite = oru1Icon;
                            d.tier4AnimatorController = oru4;
                            d.tier7AnimatorController = oru7;
                        }
                    }
                    EditorUtility.SetDirty(gm);
                }
                EditorSceneManager.SaveScene(scene);
            }

            EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity", OpenSceneMode.Single);
            AssetDatabase.SaveAssets();
            Debug.Log("[WireAllHeroEvolutions] Wired Ren, Bram, Mira, Oru Lv4 & Lv7 controllers across all 15 stages!");
        }

        private static AnimatorController BuildStripController(
            string sheetPath, string namePrefix, int cellW, int cellH, int count,
            float ppu, Vector2 pivot, float fps, int hitFrame, string animDir)
        {
            if (!File.Exists(sheetPath)) return null;
            SliceSheet(sheetPath, cellW, cellH, count, namePrefix, ppu, pivot);
            Sprite[] frames = AssetDatabase.LoadAllAssetsAtPath(sheetPath)
                .OfType<Sprite>()
                .OrderBy(s => s.name)
                .ToArray();

            if (frames.Length < count)
            {
                Debug.LogError($"[WireAllHeroEvolutions] Expected {count} frames in {sheetPath}, got {frames.Length}");
                return null;
            }

            AnimationClip idleClip = CreateSpriteClip($"{animDir}/{namePrefix}_Idle.anim", new[] { frames[0] }, 6f, true, -1);
            AnimationClip atkClip  = CreateSpriteClip($"{animDir}/{namePrefix}_Attack.anim", frames, fps, false, hitFrame);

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
