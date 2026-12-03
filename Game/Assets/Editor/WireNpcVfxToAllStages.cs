using System;
using System.Collections.Generic;
using System.Linq;
using TowerDefense.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;

namespace TowerDefense.Editor
{
    public static class WireNpcVfxToAllStages
    {
        [MenuItem("TowerDefense/Slice & Wire NPC VFX to All 15 Stages")]
        public static void Run()
        {
            SliceVfx("Assets/Art/VFX/VFX_BarrelExplosion.png", 300, 240, 8, 10, "BarrelExp");
            SliceVfx("Assets/Art/VFX/VFX_FrostNova.png",       288, 192, 6, 9,  "FrostNova");
            SliceVfx("Assets/Art/VFX/VFX_WaterGeyser.png",     184, 168, 9, 9,  "WaterGeyser");
            SliceVfx("Assets/Art/VFX/VFX_FireRing.png",        224, 128, 6, 10, "FireRing");
            SliceVfx("Assets/Art/VFX/VFX_ChargeUp.png",        272, 184, 6, 7,  "ChargeUp");
            SliceVfx("Assets/Art/VFX/VFX_Meteor.png",          272, 232, 9, 9,  "Meteor");
            SliceVfx("Assets/Art/VFX/VFX_BlizzardVortex.png",  128, 116, 6, 5,  "Blizzard");
            SliceVfx("Assets/Art/VFX/VFX_LightningStrike.png", 240, 264, 8, 6,  "Lightning");
            SliceVfx("Assets/Art/VFX/VFX_FireTornado.png",     120, 152, 7, 5,  "FireTornado");
            SliceVfx("Assets/Art/VFX/VFX_HolySmite.png",       252, 182, 6, 8,  "HolySmite");
            SliceVfx("Assets/Art/VFX/VFX_EarthStomp.png",      290, 142, 6, 9,  "EarthStomp");
            SliceVfx("Assets/Art/VFX/VFX_GroundPound.png",     304, 204, 7, 9,  "GroundPound");

            // Slice curated BDragon1727 top-down VFX & animated aura strips
            SliceVfx("Assets/Art/VFX/BDragon/BD_Slash_Fire.png",      48, 48, 9,  1, "BDSlashFire", 36f);
            SliceVfx("Assets/Art/VFX/BDragon/BD_Slash_Cyan.png",      48, 48, 9,  1, "BDSlashCyan", 36f);
            SliceVfx("Assets/Art/VFX/BDragon/BD_Slash_Green.png",     48, 48, 9,  1, "BDSlashGreen", 36f);
            SliceVfx("Assets/Art/VFX/BDragon/BD_Aura_Fire.png",       64, 64, 9,  1, "BDAuraFire", 44f);
            SliceVfx("Assets/Art/VFX/BDragon/BD_Aura_Frost.png",      64, 64, 9,  1, "BDAuraFrost", 44f);
            SliceVfx("Assets/Art/VFX/BDragon/BD_Aura_Poison.png",     64, 64, 7,  1, "BDAuraPoison", 44f);
            SliceVfx("Assets/Art/VFX/BDragon/BD_Aura_Holy.png",       64, 64, 10, 1, "BDAuraHoly", 44f);
            SliceVfx("Assets/Art/VFX/BDragon/BD_Aura_Arcane.png",     64, 64, 9,  1, "BDAuraArcane", 44f);
            SliceVfx("Assets/Art/VFX/BDragon/BD_Proj_Fire.png",       32, 32, 4,  1, "BDProjFire", 32f);
            SliceVfx("Assets/Art/VFX/BDragon/BD_Proj_Ice.png",        32, 32, 4,  1, "BDProjIce", 32f);
            SliceVfx("Assets/Art/VFX/BDragon/BD_Proj_SwordFire.png",  32, 32, 4,  1, "BDProjSwordFire", 32f);
            SliceVfx("Assets/Art/VFX/BDragon/BD_Proj_SwordCyan.png",  32, 32, 4,  1, "BDProjSwordCyan", 32f);
            SliceVfx("Assets/Art/VFX/BDragon/BD_Proj_SwordGold.png",  32, 32, 4,  1, "BDProjSwordGold", 32f);
            SliceVfx("Assets/Art/VFX/BDragon/BD_Explos_Fire.png",     32, 32, 4,  1, "BDExplosFire", 24f);
            SliceVfx("Assets/Art/VFX/BDragon/BD_Explos_Ice.png",      32, 32, 4,  1, "BDExplosIce", 24f);
            SliceVfx("Assets/Art/VFX/BDragon/BD_Explos_Poison.png",   32, 32, 4,  1, "BDExplosPoison", 24f);
            SliceVfx("Assets/Art/VFX/BDragon/BD_Explos_Gold.png",     32, 32, 4,  1, "BDExplosGold", 24f);
            SliceVfx("Assets/Art/VFX/BDragon/BD_Lightning_Orb.png",   32, 32, 4,  1, "BDLightOrb", 24f);
            SliceVfx("Assets/Art/VFX/BDragon/BD_Shockwave_Ice.png",   32, 32, 4,  1, "BDShockIce", 24f);
            SliceVfx("Assets/Art/VFX/BDragon/BD_Shockwave_Holy.png",  32, 32, 4,  1, "BDShockHoly", 24f);

            Sprite[] bdSlashFire   = LoadFrames("Assets/Art/VFX/BDragon/BD_Slash_Fire.png", 9);
            Sprite[] bdSlashCyan   = LoadFrames("Assets/Art/VFX/BDragon/BD_Slash_Cyan.png", 9);
            Sprite[] bdSlashGreen  = LoadFrames("Assets/Art/VFX/BDragon/BD_Slash_Green.png", 9);
            Sprite[] bdAuraFire    = LoadFrames("Assets/Art/VFX/BDragon/BD_Aura_Fire.png", 9);
            Sprite[] bdAuraFrost   = LoadFrames("Assets/Art/VFX/BDragon/BD_Aura_Frost.png", 9);
            Sprite[] bdAuraPoison  = LoadFrames("Assets/Art/VFX/BDragon/BD_Aura_Poison.png", 7);
            Sprite[] bdAuraHoly    = LoadFrames("Assets/Art/VFX/BDragon/BD_Aura_Holy.png", 10);
            Sprite[] bdAuraArcane  = LoadFrames("Assets/Art/VFX/BDragon/BD_Aura_Arcane.png", 9);
            Sprite[] bdProjFire    = LoadFrames("Assets/Art/VFX/BDragon/BD_Proj_Fire.png", 4);
            Sprite[] bdProjIce     = LoadFrames("Assets/Art/VFX/BDragon/BD_Proj_Ice.png", 4);
            Sprite[] bdProjSwFire  = LoadFrames("Assets/Art/VFX/BDragon/BD_Proj_SwordFire.png", 4);
            Sprite[] bdProjSwCyan  = LoadFrames("Assets/Art/VFX/BDragon/BD_Proj_SwordCyan.png", 4);
            Sprite[] bdExplosFire  = LoadFrames("Assets/Art/VFX/BDragon/BD_Explos_Fire.png", 4);
            Sprite[] bdExplosIce   = LoadFrames("Assets/Art/VFX/BDragon/BD_Explos_Ice.png", 4);
            Sprite[] bdExplosGold  = LoadFrames("Assets/Art/VFX/BDragon/BD_Explos_Gold.png", 4);
            Sprite[] bdLightOrb    = LoadFrames("Assets/Art/VFX/BDragon/BD_Lightning_Orb.png", 4);
            Sprite[] bdShockIce    = LoadFrames("Assets/Art/VFX/BDragon/BD_Shockwave_Ice.png", 4);
            Sprite[] bdShockHoly   = LoadFrames("Assets/Art/VFX/BDragon/BD_Shockwave_Holy.png", 4);

            Sprite[] expFrames     = LoadFrames("Assets/Art/VFX/VFX_BarrelExplosion.png", 79);
            Sprite[] frostFrames   = LoadFrames("Assets/Art/VFX/VFX_FrostNova.png", 52);
            Sprite[] waterFrames   = LoadFrames("Assets/Art/VFX/VFX_WaterGeyser.png", 76);
            Sprite[] fireFrames    = LoadFrames("Assets/Art/VFX/VFX_FireRing.png", 60);
            Sprite[] chargeFrames  = LoadFrames("Assets/Art/VFX/VFX_ChargeUp.png", 42);
            Sprite[] slashFrames   = LoadFrames("Assets/Art/VFX/VFX_SwordSlash.png", 12);
            Sprite[] meteorFrames  = LoadFrames("Assets/Art/VFX/VFX_Meteor.png", 76);
            Sprite[] blizFrames    = LoadFrames("Assets/Art/VFX/VFX_BlizzardVortex.png", 30);
            Sprite[] lightFrames   = LoadFrames("Assets/Art/VFX/VFX_LightningStrike.png", 46);
            Sprite[] tornadoFrames = LoadFrames("Assets/Art/VFX/VFX_FireTornado.png", 30);
            Sprite[] smiteFrames   = LoadFrames("Assets/Art/VFX/VFX_HolySmite.png", 43);
            Sprite[] stompFrames   = LoadFrames("Assets/Art/VFX/VFX_EarthStomp.png", 53);
            Sprite[] poundFrames   = LoadFrames("Assets/Art/VFX/VFX_GroundPound.png", 58);

            for (int s = 1; s <= 15; s++)
            {
                string path = $"Assets/Scenes/Stage_{s:D2}.unity";
                var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                var sup = UnityEngine.Object.FindAnyObjectByType<TDSupportManager>();
                if (sup != null)
                {
                    sup.explosionVfxFrames = expFrames;
                    sup.frostNovaVfxFrames = frostFrames;
                    sup.waterGeyserVfxFrames = waterFrames;
                    sup.fireRingVfxFrames = fireFrames;
                    sup.chargeUpVfxFrames = chargeFrames;
                    sup.slashVfxFrames = slashFrames;
                    sup.meteorVfxFrames = meteorFrames;
                    sup.blizzardVfxFrames = blizFrames;
                    sup.lightningVfxFrames = lightFrames;
                    sup.fireTornadoVfxFrames = tornadoFrames;
                    sup.holySmiteVfxFrames = smiteFrames;
                    sup.earthStompVfxFrames = stompFrames;
                    sup.groundPoundVfxFrames = poundFrames;
                    EditorUtility.SetDirty(sup);
                }

                // Wire per-branch Lv4 & Lv7 Evolution VFX for ALL 4 Main Defenders!
                var gm = UnityEngine.Object.FindAnyObjectByType<TDGameManager>();
                if (gm != null && gm.defenders != null)
                {
                    foreach (var d in gm.defenders)
                    {
                        if (d == null) continue;
                        if (d.id == "Ren")
                        {
                            d.branchAProjectileFrames  = bdProjSwFire;
                            d.branchBProjectileFrames  = bdProjSwCyan;
                            d.branchASlashVfxFrames    = bdSlashFire;
                            d.branchBSlashVfxFrames    = bdSlashCyan;
                            d.branchAImpactVfxFrames   = bdExplosFire;
                            d.branchBImpactVfxFrames   = bdExplosIce;
                            d.ultimateVfxFrames        = bdAuraHoly;
                            d.ultimateBranchAVfxFrames = tornadoFrames;
                            d.ultimateBranchBVfxFrames = smiteFrames;
                            d.branchAAuraFrames        = bdAuraFire;
                            d.branchBAuraFrames        = bdAuraArcane;
                        }
                        else if (d.id == "Bram")
                        {
                            d.hitVfxFrames             = stompFrames;
                            d.hitVfxFps                = 24f;
                            d.hitVfxScale              = 1.25f;
                            d.branchAImpactVfxFrames   = bdShockHoly;  // Earth-brown tinted shockwave
                            d.branchBImpactVfxFrames   = bdShockHoly;  // White-gold Holy shockwave
                            d.branchASlashVfxFrames    = bdAuraHoly;   // Earth-brown swirling dust spiral
                            d.branchBSlashVfxFrames    = bdAuraHoly;   // White-gold Holy spiral
                            d.ultimateVfxFrames        = bdExplosGold;
                            d.ultimateBranchAVfxFrames = poundFrames;  // Massive GroundPound earthquake
                            d.ultimateBranchBVfxFrames = smiteFrames;  // Radiant HolySmite beam
                            d.branchAAuraFrames        = bdAuraHoly;   // Earth-brown aura
                            d.branchBAuraFrames        = bdAuraHoly;   // White-gold aura
                        }
                        else if (d.id == "Mira")
                        {
                            d.branchAProjectileFrames  = bdProjFire;
                            d.branchBProjectileFrames  = bdProjIce;
                            d.branchAImpactVfxFrames   = bdExplosFire;
                            d.branchBImpactVfxFrames   = bdExplosIce;
                            d.ultimateVfxFrames        = bdAuraFire;
                            d.ultimateBranchAVfxFrames = meteorFrames;
                            d.ultimateBranchBVfxFrames = blizFrames;
                            d.branchAAuraFrames        = bdAuraFire;
                            d.branchBAuraFrames        = bdAuraFrost;
                        }
                        else if (d.id == "Oru")
                        {
                            d.branchASlashVfxFrames    = bdSlashFire;
                            d.branchBSlashVfxFrames    = bdSlashGreen;
                            d.branchAImpactVfxFrames   = bdLightOrb;
                            d.branchBImpactVfxFrames   = bdAuraPoison;
                            d.ultimateVfxFrames        = bdExplosGold;
                            d.ultimateBranchAVfxFrames = lightFrames;
                            d.ultimateBranchBVfxFrames = bdAuraPoison;
                            d.branchAAuraFrames        = bdAuraArcane;
                            d.branchBAuraFrames        = bdAuraPoison;
                        }
                    }
                    EditorUtility.SetDirty(gm);
                }

                EditorSceneManager.SaveScene(scene);
            }

            EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity", OpenSceneMode.Single);
            AssetDatabase.SaveAssets();
            Debug.Log("[WireNpcVfxToAllStages] Wired 5 new pixelfx VFX sheets into all 15 stages!");
        }

        private static void SliceVfx(string assetPath, int cellW, int cellH, int cols, int rows, string prefix, float ppu = 56f)
        {
            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null) return;

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.spritePixelsPerUnit = ppu;
            importer.maxTextureSize = 4096;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.SaveAndReimport();

            var factory = new SpriteDataProviderFactories();
            factory.Init();
            ISpriteEditorDataProvider dataProvider = factory.GetSpriteEditorDataProviderFromObject(importer);
            dataProvider.InitSpriteEditorDataProvider();

            ITextureDataProvider texProvider = dataProvider.GetDataProvider<ITextureDataProvider>();
            texProvider.GetTextureActualWidthAndHeight(out int texW, out int texH);

            var rects = new List<SpriteRect>(cols * rows);
            var pairs = new List<SpriteNameFileIdPair>(cols * rows);
            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < cols; c++)
                {
                    float x = c * cellW;
                    float y = texH - (r + 1) * cellH;
                    if (x + cellW > texW || y < 0) continue;
                    string name = $"{prefix}_{r * cols + c:D3}";
                    GUID guid = GUID.Generate();
                    rects.Add(new SpriteRect
                    {
                        name = name,
                        spriteID = guid,
                        rect = new Rect(x, y, cellW, cellH),
                        alignment = SpriteAlignment.Custom,
                        pivot = new Vector2(0.5f, 0.5f)
                    });
                    pairs.Add(new SpriteNameFileIdPair(name, guid));
                }
            }

            dataProvider.SetSpriteRects(rects.ToArray());
            var nameProvider = dataProvider.GetDataProvider<ISpriteNameFileIdDataProvider>();
            if (nameProvider != null) nameProvider.SetNameFileIdPairs(pairs);
            dataProvider.Apply();
            importer.SaveAndReimport();
        }

        private static Sprite[] LoadFrames(string assetPath, int maxFrames) =>
            AssetDatabase.LoadAllAssetsAtPath(assetPath).OfType<Sprite>().OrderBy(s => s.name, StringComparer.Ordinal).Take(maxFrames).ToArray();
    }
}
