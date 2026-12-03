using UnityEngine;

namespace TowerDefense.Gameplay
{
    public static class TDUiTheme
    {
        private static bool initialized;
        private static Texture2D panelTex;
        private static Texture2D barTex;
        private static Texture2D btnNormalTex;
        private static Texture2D btnHoverTex;
        private static Texture2D btnActiveTex;
        private static Texture2D nodeGlowTex;
        private static Texture2D nodeReadyTex;
        private static Texture2D nodeLockedTex;

        public static Texture2D LineGlowTex { get; private set; }
        public static Texture2D LineDarkTex { get; private set; }
        public static Texture2D RibbonTex { get; private set; }

        public static Texture2D IconSwords { get; private set; }
        public static Texture2D IconHammer { get; private set; }
        public static Texture2D IconBook { get; private set; }
        public static Texture2D IconShield { get; private set; }
        public static Texture2D IconStarGold { get; private set; }
        public static Texture2D IconStarEmpty { get; private set; }

        private static Texture2D[,] starNodeIcons;

        public static GUIStyle PanelBox { get; private set; }
        public static GUIStyle TopBarBox { get; private set; }
        public static GUIStyle RibbonBanner { get; private set; }
        public static GUIStyle Button { get; private set; }
        public static GUIStyle SmallButton { get; private set; }
        public static GUIStyle Title { get; private set; }
        public static GUIStyle Label { get; private set; }
        public static GUIStyle CenterLabel { get; private set; }

        public static GUIStyle NodeUnlocked { get; private set; }
        public static GUIStyle NodeAvailable { get; private set; }
        public static GUIStyle NodeLocked { get; private set; }

        private static Texture2D LoadUiTex(string name, Texture2D fallback)
        {
            Texture2D t = Resources.Load<Texture2D>("UI/" + name);
            if (t != null)
            {
                t.filterMode = FilterMode.Point;
                return t;
            }
            return fallback;
        }

        public static Texture2D GetStarNodeIcon(StarUpgradeType type, int tier)
        {
            EnsureInit();
            int idx = Mathf.Clamp(tier - 1, 0, 2);
            if (starNodeIcons == null) return null;
            switch (type)
            {
                case StarUpgradeType.StartGold:      return starNodeIcons[0, idx];
                case StarUpgradeType.KillGold:       return starNodeIcons[1, idx];
                case StarUpgradeType.DefenderDamage: return starNodeIcons[2, idx];
                case StarUpgradeType.AttackSpeed:    return starNodeIcons[2, (idx + 1) % 3];
                case StarUpgradeType.AttackRange:    return starNodeIcons[1, (idx + 1) % 3];
                case StarUpgradeType.BaseHealth:     return starNodeIcons[0, (idx + 2) % 3];
                case StarUpgradeType.SellRefund:     return starNodeIcons[3, idx];
                default:                             return starNodeIcons[0, idx];
            }
        }

        public static void EnsureInit()
        {
            if (initialized && panelTex != null && barTex != null && IconSwords != null && IconHammer != null && IconBook != null && IconShield != null && IconStarGold != null && IconStarEmpty != null && LineGlowTex != null) return;
            initialized = true;

            bool hasBDragonPanel = Resources.Load<Texture2D>("UI/UI_Panel") != null;
            RectOffset frameSlice = hasBDragonPanel ? new RectOffset(14, 14, 14, 14) : new RectOffset(3, 3, 3, 3);

            panelTex      = LoadUiTex("UI_Panel",         MakeBorderedTex(new Color(0.11f, 0.09f, 0.08f, 0.92f), new Color(0.76f, 0.59f, 0.29f, 0.95f)));
            barTex        = MakeBorderedTex(new Color(0.10f, 0.08f, 0.07f, 0.94f), new Color(0.76f, 0.59f, 0.29f, 0.95f));
            btnNormalTex  = LoadUiTex("UI_Btn_Normal",    MakeBorderedTex(new Color(0.24f, 0.17f, 0.12f, 0.96f), new Color(0.78f, 0.60f, 0.28f, 1.0f)));
            btnHoverTex   = LoadUiTex("UI_Btn_Hover",     MakeBorderedTex(new Color(0.36f, 0.25f, 0.16f, 1.00f), new Color(0.98f, 0.82f, 0.40f, 1.0f)));
            btnActiveTex  = btnNormalTex;

            // Star Tree node textures: Glowing Gold (unlocked), Warm Wood (ready), Dark Iron (locked)
            nodeGlowTex   = LoadUiTex("UI_Node_Unlocked", MakeBorderedTex(new Color(0.68f, 0.46f, 0.10f, 0.98f), new Color(1.00f, 0.92f, 0.42f, 1.0f)));
            nodeReadyTex  = btnNormalTex;
            nodeLockedTex = LoadUiTex("UI_Node_Locked",   MakeBorderedTex(new Color(0.10f, 0.10f, 0.11f, 0.86f), new Color(0.28f, 0.28f, 0.30f, 0.85f)));
            RibbonTex     = LoadUiTex("UI_Ribbon",        btnNormalTex);

            LineGlowTex = MakeSolidTex(new Color(1.00f, 0.85f, 0.32f, 0.95f));
            LineDarkTex = MakeSolidTex(new Color(0.24f, 0.24f, 0.26f, 0.80f));

            IconSwords    = BuildCrossedSwordsIcon();
            IconHammer    = BuildHammerIcon();
            IconBook      = BuildBookIcon();
            IconShield    = BuildShieldIcon();
            IconStarGold  = BuildStarIcon(true);
            IconStarEmpty = BuildStarIcon(false);

            starNodeIcons = new Texture2D[4, 3];
            string[] prefixes = { "UI_Icon_StartGold_", "UI_Icon_KillGold_", "UI_Icon_Damage_", "UI_Icon_Sell_" };
            for (int b = 0; b < 4; b++)
                for (int t = 0; t < 3; t++)
                    starNodeIcons[b, t] = LoadUiTex(prefixes[b] + (t + 1), null);

            PanelBox = new GUIStyle(GUI.skin.box) { border = frameSlice, padding = new RectOffset(10, 10, 10, 10) };
            PanelBox.normal.background = panelTex;
            PanelBox.normal.textColor = new Color(0.98f, 0.94f, 0.84f, 1f);

            TopBarBox = new GUIStyle(GUI.skin.box) { border = new RectOffset(3, 3, 3, 3), padding = new RectOffset(8, 8, 6, 6) };
            TopBarBox.normal.background = barTex;
            TopBarBox.normal.textColor = new Color(0.98f, 0.94f, 0.84f, 1f);

            RibbonBanner = new GUIStyle(GUI.skin.box)
            {
                fontSize = 18, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter,
                border = new RectOffset(14, 14, 6, 6), padding = new RectOffset(16, 16, 4, 4)
            };
            RibbonBanner.normal.background = RibbonTex;
            RibbonBanner.normal.textColor = new Color(0.24f, 0.11f, 0.04f, 1f);

            Button = new GUIStyle(GUI.skin.button)
            {
                fontSize = 15, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter,
                wordWrap = true, border = frameSlice, padding = new RectOffset(8, 8, 4, 4)
            };
            Button.normal.background = btnNormalTex; Button.normal.textColor = new Color(1.0f, 0.95f, 0.82f, 1f);
            Button.hover.background = btnHoverTex;   Button.hover.textColor = Color.white;
            Button.active.background = btnActiveTex; Button.active.textColor = new Color(1.0f, 0.88f, 0.50f, 1f);
            Button.focused.background = btnNormalTex; Button.focused.textColor = Button.normal.textColor;

            SmallButton = new GUIStyle(Button) { fontSize = 13 };

            Title = new GUIStyle(GUI.skin.label) { fontSize = 24, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            Title.normal.textColor = new Color(1.0f, 0.87f, 0.45f, 1f);

            Label = new GUIStyle(GUI.skin.label) { fontSize = 15, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft };
            Label.normal.textColor = new Color(0.97f, 0.93f, 0.84f, 1f);

            CenterLabel = new GUIStyle(Label) { alignment = TextAnchor.MiddleCenter };

            NodeUnlocked = new GUIStyle(Button) { fontSize = 13, alignment = TextAnchor.MiddleLeft, padding = new RectOffset(52, 8, 4, 4) };
            NodeUnlocked.normal.background = nodeGlowTex; NodeUnlocked.normal.textColor = Color.white;
            NodeUnlocked.hover.background = nodeGlowTex;  NodeUnlocked.hover.textColor = Color.white;

            NodeAvailable = new GUIStyle(Button) { fontSize = 13, alignment = TextAnchor.MiddleLeft, padding = new RectOffset(52, 8, 4, 4) };
            NodeAvailable.normal.background = nodeReadyTex; NodeAvailable.normal.textColor = new Color(1f, 0.94f, 0.78f, 1f);
            NodeAvailable.hover.background = btnHoverTex;   NodeAvailable.hover.textColor = Color.white;

            NodeLocked = new GUIStyle(Button) { fontSize = 13, alignment = TextAnchor.MiddleLeft, padding = new RectOffset(52, 8, 4, 4) };
            NodeLocked.normal.background = nodeLockedTex; NodeLocked.normal.textColor = new Color(0.55f, 0.55f, 0.58f, 0.92f);
            NodeLocked.hover.background = nodeLockedTex;  NodeLocked.hover.textColor = NodeLocked.normal.textColor;
        }

        private static Texture2D MakeSolidTex(Color c)
        {
            Texture2D t = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            t.hideFlags = HideFlags.HideAndDontSave;
            t.filterMode = FilterMode.Point;
            for (int y = 0; y < 2; y++) for (int x = 0; x < 2; x++) t.SetPixel(x, y, c);
            t.Apply();
            return t;
        }

        private static Texture2D MakeBorderedTex(Color fill, Color border)
        {
            const int s = 12;
            Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            tex.hideFlags = HideFlags.HideAndDontSave;
            tex.filterMode = FilterMode.Point;
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                    tex.SetPixel(x, y, (x < 2 || x >= s - 2 || y < 2 || y >= s - 2) ? border : fill);
            tex.Apply();
            return tex;
        }

        private static Texture2D NewIcon()
        {
            Texture2D t = new Texture2D(24, 24, TextureFormat.RGBA32, false);
            t.hideFlags = HideFlags.HideAndDontSave;
            t.filterMode = FilterMode.Point;
            for (int y = 0; y < 24; y++) for (int x = 0; x < 24; x++) t.SetPixel(x, y, Color.clear);
            return t;
        }

        private static void SetPx(Texture2D t, int x, int y, Color c)
        {
            if (x >= 0 && x < 24 && y >= 0 && y < 24) t.SetPixel(x, y, c);
        }

        private static Texture2D BuildCrossedSwordsIcon()
        {
            Texture2D t = NewIcon();
            Color blade = new Color(0.88f, 0.93f, 0.98f, 1f);
            Color edge  = new Color(0.55f, 0.62f, 0.72f, 1f);
            Color gold  = new Color(1.00f, 0.80f, 0.24f, 1f);
            Color grip  = new Color(0.48f, 0.26f, 0.14f, 1f);

            // Two crossed diagonal blades
            for (int i = 4; i <= 20; i++)
            {
                // Sword 1: bottom-left to top-right
                SetPx(t, i, i, blade); SetPx(t, i - 1, i, edge); SetPx(t, i, i - 1, edge);
                // Sword 2: bottom-right to top-left
                int rx = 23 - i;
                SetPx(t, rx, i, blade); SetPx(t, rx + 1, i, edge); SetPx(t, rx, i - 1, edge);
            }
            // Crossguards (gold)
            for (int k = -2; k <= 2; k++)
            {
                SetPx(t, 6 + k, 8 - k, gold); SetPx(t, 6 + k, 7 - k, gold);
                SetPx(t, 17 - k, 8 - k, gold); SetPx(t, 17 - k, 7 - k, gold);
            }
            // Grips & pommels
            for (int g = 2; g <= 5; g++)
            {
                SetPx(t, g, g, grip); SetPx(t, g + 1, g, grip);
                SetPx(t, 23 - g, g, grip); SetPx(t, 22 - g, g, grip);
            }
            SetPx(t, 2, 2, gold); SetPx(t, 21, 2, gold);
            t.Apply();
            return t;
        }

        private static Texture2D BuildHammerIcon()
        {
            Texture2D t = NewIcon();
            Color steel = new Color(0.75f, 0.80f, 0.86f, 1f);
            Color dark  = new Color(0.38f, 0.42f, 0.48f, 1f);
            Color wood  = new Color(0.62f, 0.38f, 0.18f, 1f);
            Color gold  = new Color(1.00f, 0.82f, 0.28f, 1f);

            // Wooden handle (diagonal)
            for (int i = 3; i <= 15; i++)
            {
                SetPx(t, i, i, wood); SetPx(t, i + 1, i, wood); SetPx(t, i, i + 1, wood);
            }
            SetPx(t, 3, 3, gold);
            // Heavy forge hammer head (top-right)
            for (int y = 13; y <= 21; y++)
            {
                for (int x = 10; x <= 20; x++)
                {
                    int d = (x - 15) + (y - 17);
                    int s = (x - 15) - (y - 17);
                    if (Mathf.Abs(d) <= 4 && Mathf.Abs(s) <= 3)
                    {
                        bool border = Mathf.Abs(d) == 4 || Mathf.Abs(s) == 3;
                        SetPx(t, x, y, border ? dark : steel);
                    }
                }
            }
            t.Apply();
            return t;
        }

        private static Texture2D BuildBookIcon()
        {
            Texture2D t = NewIcon();
            Color cover = new Color(0.58f, 0.18f, 0.14f, 1f);
            Color gold  = new Color(0.96f, 0.78f, 0.28f, 1f);
            Color page  = new Color(0.96f, 0.92f, 0.78f, 1f);
            Color ink   = new Color(0.45f, 0.38f, 0.30f, 1f);

            // Open book cover
            for (int y = 4; y <= 19; y++)
                for (int x = 2; x <= 21; x++)
                    SetPx(t, x, y, (y == 4 || y == 19 || x == 2 || x == 21) ? gold : cover);

            // Left & right pages
            for (int y = 6; y <= 18; y++)
            {
                for (int x = 4; x <= 10; x++) SetPx(t, x, y, page);
                for (int x = 13; x <= 19; x++) SetPx(t, x, y, page);
            }
            // Text lines on pages
            for (int y = 8; y <= 16; y += 3)
            {
                for (int x = 5; x <= 9; x++) SetPx(t, x, y, ink);
                for (int x = 14; x <= 18; x++) SetPx(t, x, y, ink);
            }
            t.Apply();
            return t;
        }

        private static Texture2D BuildShieldIcon()
        {
            Texture2D t = NewIcon();
            Color fill = new Color(0.22f, 0.45f, 0.72f, 1f);
            Color gold = new Color(0.98f, 0.80f, 0.26f, 1f);

            for (int y = 3; y <= 20; y++)
            {
                int halfW = y >= 10 ? 7 : Mathf.Max(1, y - 3);
                for (int x = 12 - halfW; x <= 11 + halfW; x++)
                {
                    bool edge = x == 12 - halfW || x == 11 + halfW || y == 20 || y == 3;
                    SetPx(t, x, y, edge ? gold : fill);
                }
            }
            // Golden cross emblem
            for (int y = 7; y <= 17; y++) SetPx(t, 11, y, gold);
            for (int x = 8; x <= 14; x++) SetPx(t, x, 13, gold);
            t.Apply();
            return t;
        }

        private static Texture2D BuildStarIcon(bool filled)
        {
            Texture2D t = NewIcon();
            // Crisp 24x24 5-point pixel-art star with dark outline, golden fill, and bright highlight!
            Color outline = filled ? new Color(0.42f, 0.22f, 0.04f, 1f) : new Color(0.18f, 0.18f, 0.22f, 0.95f);
            Color fill    = filled ? new Color(1.00f, 0.82f, 0.22f, 1f) : new Color(0.28f, 0.28f, 0.34f, 0.85f);
            Color shine   = filled ? new Color(1.00f, 0.96f, 0.68f, 1f) : new Color(0.38f, 0.38f, 0.44f, 0.85f);

            Vector2 center = new Vector2(11.5f, 11.5f);
            bool[,] mask = new bool[24, 24];
            for (int y = 0; y < 24; y++)
            {
                for (int x = 0; x < 24; x++)
                {
                    float dx = x - center.x;
                    float dy = y - center.y;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float ang = Mathf.Atan2(dy, dx) - Mathf.PI * 0.5f;
                    // 5-pointed star polar radius
                    float sector = Mathf.Abs(((ang * 5f / (2f * Mathf.PI)) % 1f + 1f) % 1f - 0.5f) * 2f; // 0 at tips, 1 at valleys
                    float starR = Mathf.Lerp(10.5f, 4.4f, Mathf.Pow(sector, 0.85f));
                    if (r <= starR) mask[x, y] = true;
                }
            }

            for (int y = 0; y < 24; y++)
            {
                for (int x = 0; x < 24; x++)
                {
                    if (!mask[x, y]) continue;
                    bool isEdge = x == 0 || y == 0 || x == 23 || y == 23 ||
                                  !mask[x - 1, y] || !mask[x + 1, y] || !mask[x, y - 1] || !mask[x, y + 1];
                    if (isEdge) SetPx(t, x, y, outline);
                    else if (y > 13 && x < 14) SetPx(t, x, y, shine);
                    else SetPx(t, x, y, fill);
                }
            }
            t.Apply();
            return t;
        }
    }
}
