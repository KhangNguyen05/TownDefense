using System.Collections.Generic;
using System.IO;
using System.Linq;
using TowerDefense.Gameplay;
using TowerDefense.VerticalSlice;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;

namespace TowerDefense.Editor
{
    public static class WireNewHeroes
    {
        [MenuItem("TowerDefense/Build & Wire 3 New Heroes (Kael, Lina, Vex)")]
        public static void Run()
        {
            const string animDir = "Assets/Animations/Defenders";
            if (!AssetDatabase.IsValidFolder(animDir))
                AssetDatabase.CreateFolder("Assets/Animations", "Defenders");

            // 1. Build all 9 AnimatorControllers for Kael, Lina, Vex (Lv1, Lv4, Lv7)
            BuildStripController("Assets/Art/Defenders/Kael/Kael_Lv1_Attack_East.png", "Kael_Lv1", 88, 88, 9, 40f, new Vector2(0.5f, 0.20f), 14f, 4, animDir);
            BuildStripController("Assets/Art/Defenders/Kael/Kael_Lv4_Attack_East.png", "Kael_Lv4", 92, 92, 9, 40f, new Vector2(0.5f, 0.20f), 14f, 4, animDir);
            BuildStripController("Assets/Art/Defenders/Kael/Kael_Lv7_Attack_East.png", "Kael_Lv7", 92, 92, 9, 38f, new Vector2(0.5f, 0.20f), 14f, 4, animDir);

            BuildStripController("Assets/Art/Defenders/Lina/Lina_Lv1_Attack_East.png", "Lina_Lv1", 84, 84, 9, 40f, new Vector2(0.5f, 0.20f), 14f, 4, animDir);
            BuildStripController("Assets/Art/Defenders/Lina/Lina_Lv4_Attack_East.png", "Lina_Lv4", 84, 84, 9, 38f, new Vector2(0.5f, 0.20f), 14f, 4, animDir);
            BuildStripController("Assets/Art/Defenders/Lina/Lina_Lv7_Attack_East.png", "Lina_Lv7", 84, 84, 9, 36f, new Vector2(0.5f, 0.20f), 14f, 4, animDir);

            BuildStripController("Assets/Art/Defenders/Vex/Vex_Lv1_Attack_East.png", "Vex_Lv1", 84, 84, 9, 40f, new Vector2(0.5f, 0.20f), 14f, 4, animDir);
            BuildStripController("Assets/Art/Defenders/Vex/Vex_Lv4_Attack_East.png", "Vex_Lv4", 88, 88, 9, 38f, new Vector2(0.5f, 0.20f), 14f, 4, animDir);
            BuildStripController("Assets/Art/Defenders/Vex/Vex_Lv7_Attack_East.png", "Vex_Lv7", 88, 88, 9, 36f, new Vector2(0.5f, 0.20f), 14f, 4, animDir);

            // Configure South portrait sprites for Codex & Hero Squad UI
            ConfigurePortrait("Assets/Art/Defenders/Kael/Kael_Lv1_South.png");
            ConfigurePortrait("Assets/Art/Defenders/Lina/Lina_Lv1_South.png");
            ConfigurePortrait("Assets/Art/Defenders/Vex/Vex_Lv1_South.png");

            AssetDatabase.SaveAssets();

            // 2. Wire Kael, Lina, Vex blueprints into ALL 15 stages!
            for (int s = 1; s <= 15; s++)
            {
                string scenePath = $"Assets/Scenes/Stage_{s:D2}.unity";
                var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);

                var gm = UnityEngine.Object.FindAnyObjectByType<TDGameManager>();
                if (gm != null && gm.defenders != null)
                {
                    var list = new List<DefenderBlueprint>(gm.defenders);
                    // Remove any existing Kael/Lina/Vex before re-adding cleanly
                    list.RemoveAll(d => d != null && (d.id == "Kael" || d.id == "Lina" || d.id == "Vex"));

                    // Borrow existing VFX frames from Mira & Ren so all 3 new heroes have rich multi-layer VFX!
                    DefenderBlueprint miraRef = list.FirstOrDefault(d => d != null && d.id == "Mira");
                    DefenderBlueprint renRef  = list.FirstOrDefault(d => d != null && d.id == "Ren");

                    Sprite kaelPort = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Defenders/Kael/Kael_Lv1_South.png");
                    Sprite linaPort = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Defenders/Lina/Lina_Lv1_South.png");
                    Sprite vexPort  = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Defenders/Vex/Vex_Lv1_South.png");

                    list.Add(MakeBlueprint("Kael", "Kael", 85, 6.2f, 1.05f, 7, true, 12.5f, kaelPort, animDir, renRef, miraRef));
                    list.Add(MakeBlueprint("Lina", "Lina", 75, 4.6f, 1.15f, 4, true, 9.5f,  linaPort, animDir, miraRef, renRef));
                    list.Add(MakeBlueprint("Vex",  "Vex",  95, 4.5f, 1.25f, 6, true, 9.0f,  vexPort,  animDir, miraRef, renRef));

                    gm.defenders = list.ToArray();
                    EditorUtility.SetDirty(gm);
                }
                EditorSceneManager.SaveScene(scene);
            }

            // 3. Wire Kael, Lina, Vex portraits into MainMenu.unity Codex & Hero Squad UI!
            var menuScene = EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity", OpenSceneMode.Single);
            var menu = UnityEngine.Object.FindAnyObjectByType<MainMenuUI>();
            if (menu != null)
            {
                var sprites = menu.codexSprites != null ? new List<CodexSpriteEntry>(menu.codexSprites) : new List<CodexSpriteEntry>();
                sprites.RemoveAll(e => e != null && (e.id == "Kael" || e.id == "Lina" || e.id == "Vex"));
                sprites.Add(new CodexSpriteEntry { id = "Kael", sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Defenders/Kael/Kael_Lv1_South.png") });
                sprites.Add(new CodexSpriteEntry { id = "Lina", sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Defenders/Lina/Lina_Lv1_South.png") });
                sprites.Add(new CodexSpriteEntry { id = "Vex",  sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Defenders/Vex/Vex_Lv1_South.png") });
                menu.codexSprites = sprites.ToArray();
                EditorUtility.SetDirty(menu);
            }
            EditorSceneManager.SaveScene(menuScene);
            AssetDatabase.SaveAssets();

            Debug.Log("[WireNewHeroes] Built 9 AnimatorControllers & wired Kael, Lina, Vex into all 15 stages + MainMenu!");
        }

        private static DefenderBlueprint MakeBlueprint(
            string id, string name, int cost, float range, float cd, int dmg, bool air, float projSpeed,
            Sprite portrait, string animDir, DefenderBlueprint vfxPrimary, DefenderBlueprint vfxSecondary)
        {
            var bp = new DefenderBlueprint
            {
                id = id,
                displayName = name,
                cost = cost,
                attackStyle = vfxPrimary != null ? vfxPrimary.attackStyle : default,
                canHitAir = air,
                range = range,
                cooldown = cd,
                damage = dmg,
                projectileSpeed = projSpeed,
                defaultSprite = portrait,
                animatorController      = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>($"{animDir}/{id}_Lv1_Controller.controller"),
                tier4AnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>($"{animDir}/{id}_Lv4_Controller.controller"),
                tier7AnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>($"{animDir}/{id}_Lv7_Controller.controller"),
                shadowSprite            = vfxPrimary != null ? vfxPrimary.shadowSprite : null,
                projectileFrames        = vfxPrimary != null ? vfxPrimary.projectileFrames : null,
                branchAProjectileFrames = vfxPrimary != null ? vfxPrimary.branchAProjectileFrames : null,
                branchBProjectileFrames = vfxPrimary != null ? vfxPrimary.branchBProjectileFrames : null,
                hitVfxFrames            = vfxPrimary != null ? vfxPrimary.hitVfxFrames : null,
                branchAImpactVfxFrames  = vfxPrimary != null ? vfxPrimary.branchAImpactVfxFrames : null,
                branchBImpactVfxFrames  = vfxPrimary != null ? vfxPrimary.branchBImpactVfxFrames : null,
                branchAAuraFrames       = vfxSecondary != null ? vfxSecondary.branchAAuraFrames : null,
                branchBAuraFrames       = vfxSecondary != null ? vfxSecondary.branchBAuraFrames : null,
                ultimateVfxFrames       = vfxPrimary != null ? vfxPrimary.ultimateVfxFrames : null,
                hitVfxScale = 0.9f,
                hitVfxFps = 20f
            };
            return bp;
        }

        private static void ConfigurePortrait(string assetPath)
        {
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            TextureImporter ti = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (ti == null) return;
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.spritePixelsPerUnit = 38f;
            ti.filterMode = FilterMode.Point;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.mipmapEnabled = false;
            ti.alphaIsTransparency = true;
            ti.SaveAndReimport();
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

            if (frames.Length < count) return null;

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
