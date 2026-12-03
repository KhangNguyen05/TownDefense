using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TowerDefense.Gameplay
{
    [Serializable]
    public class CodexSpriteEntry
    {
        public string id;
        public Sprite sprite;
    }

    public class MainMenuUI : MonoBehaviour
    {
        public Texture2D backgroundTexture;
        public CodexSpriteEntry[] codexSprites;
        public string donateOrItchUrl = "https://itch.io/";

        public enum MenuScreen { Home, SaveSlots, SlotHub, StageSelect, HeroLoadout, StarUpgrades, Codex, NpcLoadout, Credits, Online }
        public static MenuScreen? RequestedScreenOnLoad;

        private MenuScreen currentScreen = MenuScreen.Home;
        private int codexTab; // 0 = Defenders, 1 = Enemies
        private int stagePage; // 0 = Ch1-5 (Stages 1-15), 1 = Ch6-10 (Stages 16-30)
        private Vector2 codexScroll;
        private Vector2 npcScroll;
        private Vector2 heroScroll;

        private readonly string[] chapterTitlesVi =
        {
            "Chương 1: Ngoại Ô Làng (Ải 1–3)",
            "Chương 2: Rừng Sâu (Ải 4–6)",
            "Chương 3: Đầm Lầy — 1 NPC Hỗ Trợ (Ải 7–9)",
            "Chương 4: Núi Tuyết — 2 NPC Hỗ Trợ (Ải 10–12)",
            "Chương 5: Thành Quỷ — 3 NPC Hỗ Trợ (Ải 13–15)",
            "Chương 6: Hang Động Hầm Ngục — Bản Đồ Rộng (Ải 16–18)",
            "Chương 7: Sa Mạc Cổ Đại — 2 Nhánh Đường (Ải 19–21)",
            "Chương 8: Lâu Đài Bóng Đêm — Tử Thần Triệu Hồi (Ải 22–24)",
            "Chương 9: Đảo Bay Bầu Trời — Không Chiến Dữ Dội (Ải 25–27)",
            "Chương 10: Vực Thẳm Hư Không — Đại Chiến Tối Thượng (Ải 28–30)"
        };

        private readonly string[] chapterTitlesEn =
        {
            "Chapter 1: Village Outskirts (Stages 1-3)",
            "Chapter 2: Deep Forest (Stages 4-6)",
            "Chapter 3: Murky Swamp - 1 Support NPC (Stages 7-9)",
            "Chapter 4: Snow Mountain - 2 Support NPCs (Stages 10-12)",
            "Chapter 5: Demon Citadel - 3 Support NPCs (Stages 13-15)",
            "Chapter 6: Abyssal Caverns - Wide Map (Stages 16-18)",
            "Chapter 7: Ancient Desert - Dual Lanes (Stages 19-21)",
            "Chapter 8: Shadow Keep - Reaper Summoner (Stages 22-24)",
            "Chapter 9: Sky Citadel - Aerial Siege (Stages 25-27)",
            "Chapter 10: Void Sanctum - Endgame Gauntlet (Stages 28-30)"
        };

        private struct CodexInfo
        {
            public string id;
            public string name;
            public string nameEn;
            public string stats;
            public string statsEn;
            public string story;
            public string storyEn;
            public bool isEnemy;
        }

        private readonly CodexInfo[] defenderEntries =
        {
            new CodexInfo
            {
                id = "Ren",
                name = "Ren — Kiếm Sĩ Khăn Đỏ",
                nameEn = "Ren — Red-Scarf Swordsman",
                stats = "DMG: 4  |  Tầm: 4.2  |  Loại: Kiếm khí Đơn (Đất + Không)  |  Giá: 60g",
                statsEn = "DMG: 4  |  Rng: 4.2  |  Type: Sword Wave (Ground + Air)  |  Cost: 60g",
                story = "Cậu nhóc luyện kiếm bằng kiếm gỗ đến mức chém ra cả kiếm khí. Hỏi bí quyết thì cậu bảo: 'Tại hôm qua mẹ cắt tiền ăn vặt nên chém hăng hơn bình thường.'",
                storyEn = "Trained so hard with a wooden sword that he started unleashing sword waves. His secret? 'Mom cut my snack allowance yesterday, so I'm swinging extra hard.'"
            },
            new CodexInfo
            {
                id = "Bram",
                name = "Bram — Hiệp Sĩ Khiên Sắt",
                nameEn = "Bram — Iron Shield Knight",
                stats = "DMG: 8  |  Tầm: 3.4  |  Loại: Sóng chấn động AOE (Mặt đất)  |  Giá: 80g",
                statsEn = "DMG: 8  |  Rng: 3.4  |  Type: Shockwave AOE (Ground)  |  Cost: 80g",
                story = "Đội trưởng cận vệ với chiếc khiên nặng 40 ký. Mỗi lần đập khiên xuống đất là quái văng tung tóe, còn chén trà của Trưởng làng cách đó 20 mét cũng rung lắc.",
                storyEn = "Captain of the guard wielding a 40kg iron shield. Every slam sends monsters flying—and rattles the Village Chief's teacup 20 meters away."
            },
            new CodexInfo
            {
                id = "Mira",
                name = "Mira — Pháp Sư Nguyên Tố",
                nameEn = "Mira — Elemental Mage",
                stats = "DMG: 7  |  Tầm: 4.8  |  Loại: Cầu lửa tầm xa (Đất + Không)  |  Giá: 90g",
                statsEn = "DMG: 7  |  Rng: 4.8  |  Type: Long-Range Fireball (Ground + Air)  |  Cost: 90g",
                story = "Thiên tài phép thuật từng vô tình nướng chín luôn cái lò bánh mì của Mama Lúa. Từ đó làng mời cô ra đứng gác cổng cho... an toàn cháy nổ.",
                storyEn = "A magical prodigy who accidentally overcooked the village bakery oven. Since then, the villagers politely stationed her at the front gate for fire safety."
            },
            new CodexInfo
            {
                id = "Oru",
                name = "Oru — Linh Miêu Hộ Vệ",
                nameEn = "Oru — Guardian Spirit Cat",
                stats = "DMG: 3  |  Tầm: 3.2  |  Loại: Cào nhanh Đơn (Mặt đất)  |  Giá: 70g",
                statsEn = "DMG: 3  |  Rng: 3.2  |  Type: Rapid Claws (Ground)  |  Cost: 70g",
                story = "Thần thú mèo trắng ngàn năm tuổi, tự xưng là chúa tể rừng xanh nhưng hễ thấy cá khô của Ông Cần Câu là lập tức ngồi ngoan như mèo nhà.",
                storyEn = "A thousand-year-old white spirit cat claiming to be Lord of the Forest-until the Angler pulls out dried fish, turning Oru into an obedient housecat."
            },
            new CodexInfo
            {
                id = "Kael",
                name = "Kael - Cung Thủ Xạ Thủ",
                nameEn = "Kael - Long-Range Wind Archer",
                stats = "DMG: 7 | Tầm: 6.2 | Loại: Bắn tỉa Cực Xa (Đất + Không) | Giá: 85g",
                statsEn = "DMG: 7 | Range: 6.2 | Type: Sniper (Ground + Air) | Cost: 85g",
                story = "Xạ thủ rừng xanh có tầm bắn xa nhất đội hình, chuyên hạ quái bay và Skeleton từ xa.",
                storyEn = "Master forest marksman with the longest range in the squad. Specializes in sniping flying swarms and distant Skeletons."
            },
            new CodexInfo
            {
                id = "Lina",
                name = "Lina - Nhạc Sư Hỗ Trợ",
                nameEn = "Lina - Support Bard & Muse",
                stats = "DMG: 4 | Tầm: 4.6 | Loại: Buff +DMG Đồng Đội & Vàng | Giá: 75g",
                statsEn = "DMG: 4 | Range: 4.6 | Type: Ally DMG Aura & Bonus Gold | Cost: 75g",
                story = "Nữ nhạc sư vui tính chơi đàn hạc giúp tăng sức mạnh toàn bộ đồng đội đứng xung quanh và tạo thêm vàng.",
                storyEn = "Cheerful village bard whose enchanted harp passively boosts all nearby allies' attack power and generates bonus gold."
            },
            new CodexInfo
            {
                id = "Vex",
                name = "Vex - Triệu Hồi Sư Bóng Tối",
                nameEn = "Vex - Dark Soul Summoner",
                stats = "DMG: 6 | Tầm: 4.5 | Loại: Triệu Hồi Chặn Đường + AOE | Giá: 95g",
                statsEn = "DMG: 6 | Range: 4.5 | Type: Path Blocker Summon + AOE | Cost: 95g",
                story = "Pháp sư bóng tối bí ẩn triệu hồi linh hồn chặn bước quái ngay trên đường đi mỗi 3 đòn đánh.",
                storyEn = "Mysterious dark summoner who calls forth spectral blockers onto the road every 3rd attack to halt advancing waves."
            }
        };

        private readonly CodexInfo[] enemyEntries =
        {
            new CodexInfo { id = "Goblin", isEnemy = true, name = "Goblin Đạo Tặc", nameEn = "Goblin Raider", stats = "HP: 10 | Tốc độ: Rất nhanh (2.5) | 12g | Mặt đất", statsEn = "HP: 10 | Speed: Very Fast (2.5) | 12g | Ground", story = "Nhỏ con, chạy nhanh như cắt và cầm cuốc chim đi... trộm bí ngô của làng. Rất sợ Bram đập khiên AOE.", storyEn = "Tiny, blazing fast, and armed with a pickaxe to steal village pumpkins. Terrified of Bram's AOE shield slam." },
            new CodexInfo { id = "Skeleton", isEnemy = true, name = "Xương Xạ Thủ", nameEn = "Skeleton Crossbowman", stats = "HP: 18 | Tốc độ: Khá (1.9) | 16g | Bắn nỏ CHOÁNG 0.75s", statsEn = "HP: 18 | Speed: Fair (1.9) | 16g | Crossbow STUN 0.75s", story = "Bộ xương cầm nỏ tự tin nhất nghĩa địa dù không có nhãn cầu để ngắm. Thỉnh thoảng bắn trúng làm tướng bị choáng nhẹ!", storyEn = "The graveyard's most confident sharpshooter despite having no eyeballs. Occasionally fires bolts that briefly stun defenders!" },
            new CodexInfo { id = "Zombie", isEnemy = true, name = "Zombie Lờ Đờ", nameEn = "Shambling Zombie", stats = "HP: 32 | Tốc độ: Chậm (1.3) | 20g | Máu trâu", statsEn = "HP: 32 | Speed: Slow (1.3) | 20g | Tanky Ground", story = "Đi chậm như người mất ngủ sáng thứ Hai, nhưng da dày thịt chắc bất ngờ. Lọt vào làng mất 2 Máu.", storyEn = "Walks like someone on a Monday morning, yet surprisingly tough. Costs 2 Village HP if it leaks." },
            new CodexInfo { id = "MiniBat", isEnemy = true, name = "Dơi Con (Bay)", nameEn = "Mini Bat (Flying)", stats = "HP: 8 | Tốc độ: Cực nhanh (3.0) | 8g | BAY TRÊN KHÔNG", statsEn = "HP: 8 | Speed: Ultra Fast (3.0) | 8g | FLYING", story = "Nhỏ xíu, bay vù vù thành đàn làm các tướng mặt đất chỉ biết ngước nhìn bất lực.", storyEn = "Tiny, swift flyers that swarm overhead while ground-only defenders can only watch helplessly." },
            new CodexInfo { id = "Bat", isEnemy = true, name = "Dơi Quỷ Một Mắt (Bay)", nameEn = "Demon Bat (Flying)", stats = "HP: 15 | Tốc độ: Nhanh (2.3) | 22g | BAY TRÊN KHÔNG", statsEn = "HP: 15 | Speed: Fast (2.3) | 22g | FLYING", story = "Vỗ cánh phành phạch bay lượn qua đầu Bram và Oru đầy thách thức. Cần Ren hoặc Mira bắn hạ!", storyEn = "Flaps boldly right over Bram and Oru. Deploy Ren or Mira to shoot them out of the sky!" },
            new CodexInfo { id = "Mosquito", isEnemy = true, name = "Muỗi Khổng Lồ (Bay)", nameEn = "Giant Mosquito (Flying)", stats = "HP: 11 | Tốc độ: Nhanh (2.6) | 15g | BAY TRÊN KHÔNG", statsEn = "HP: 11 | Speed: Fast (2.6) | 15g | FLYING", story = "Tiếng vo ve đủ khiến cả làng mất ngủ. Rất ghét cầu lửa của Mira.", storyEn = "Its loud buzzing keeps the whole village awake. Absolutely hates Mira's fireballs." },
            new CodexInfo { id = "Eyeball", isEnemy = true, name = "Nhãn Cầu Bay (Bay Tinh Anh)", nameEn = "Floating Eyeball (Elite Air)", stats = "HP: 28 | Tốc độ: Chậm (1.5) | 35g | BAY TRÊN KHÔNG (Trâu máu)", statsEn = "HP: 28 | Speed: Slow (1.5) | 35g | ELITE FLYING", story = "Con mắt lơ lửng nhìn chằm chằm vào kho vàng của làng. Cực trâu trên không, nổ tung khá vui mắt khi bị hạ.", storyEn = "A giant floating eye staring straight at the village vault. Tough in the air, pops dramatically when defeated." },
            new CodexInfo { id = "LizardDemon", isEnemy = true, name = "Thằn Lằn Quỷ Tinh Anh", nameEn = "Lizard Demon (Elite)", stats = "HP: 55 | Tốc độ: Trung bình (1.55) | 38g | Mặt đất giáp dày", statsEn = "HP: 55 | Speed: Medium (1.55) | 38g | Heavy Ground", story = "Có cặp cánh to nhưng lười bay vì... nặng bụng. Bù lại sức trâu và đi qua cầu gỗ làm cầu kêu răng rắc.", storyEn = "Has huge wings but is too heavy to fly. Makes wooden bridges creak under its heavy armored footsteps." },
            new CodexInfo { id = "Orc", isEnemy = true, name = "Boss Orc Khổng Lồ", nameEn = "Giant Orc Boss", stats = "HP: 110 | Tốc độ: Chậm (1.1) | 70g | BOSS (5 DMG làng)", statsEn = "HP: 110 | Speed: Slow (1.1) | 70g | BOSS (5 Village DMG)", story = "Gã khổng lồ to gấp đôi Zombie, mỗi bước chân như động đất. Cần dồn hỏa lực Mira + Ren nâng cấp để hạ gục.", storyEn = "Towering twice as tall as a Zombie with earth-shaking steps. Focus upgraded Mira and Ren firepower to bring it down." },
            new CodexInfo { id = "MechaGolem", isEnemy = true, name = "Golem Đá Cơ Khí", nameEn = "Mecha-Stone Golem", stats = "HP: 135 | Tốc độ: Rất chậm (0.95) | 65g | GIÁP -40% DMG", statsEn = "HP: 135 | Speed: Very Slow (0.95) | 65g | ARMOR -40% DMG", story = "Cổ máy đá khắc cổ ngữ giảm 40% sát thương trực tiếp (sát thương đốt/độc DOT vẫn xuyên giáp tốt!).", storyEn = "Ancient rune-forged stone automaton that reduces direct damage by 40% (DOT burn/poison pierces its armor!)." },
            new CodexInfo { id = "Minotaur", isEnemy = true, name = "Ngưu Ma Vương (Cuồng Nộ)", nameEn = "Berserker Minotaur", stats = "HP: 120 | Tốc độ: Khá (1.65) | 68g | CUỒNG NỘ <50% HP • Kháng Chậm", statsEn = "HP: 120 | Speed: Fair (1.65) | 68g | RAGE <50% HP • Slow Resist", story = "Chiến binh đầu bò cực kỳ hung hãn. Khi tụt dưới 50% máu sẽ hóa Cuồng Nộ chạy nhanh gấp rưỡi và gần như kháng làm chậm!", storyEn = "Ferocious bull warrior. Below 50% HP it enters RAGE, surging forward at +55% speed and shrugging off slows!" },
            new CodexInfo { id = "FlyingDemon", isEnemy = true, name = "Ác Quỷ Bay (Không Chiến)", nameEn = "Infernal Flying Demon", stats = "HP: 72 | Tốc độ: Nhanh (2.0) | 55g | BAY • Phun lửa CHOÁNG 1.1s", statsEn = "HP: 72 | Speed: Fast (2.0) | 55g | FLYING • Fireball STUN 1.1s", story = "Ác quỷ địa ngục vỗ cánh lửa bay thẳng qua tuyến phòng thủ và phun cầu lửa làm choáng các tướng bắn tỉa.", storyEn = "Hellish winged fiend that flies over ground defenses and hurls stunning fireballs at your ranged heroes." },
            new CodexInfo { id = "UndeadExecutioner", isEnemy = true, name = "Tử Thần Đao Phủ (Boss Triệu Hồi)", nameEn = "Undead Executioner (Summoner Boss)", stats = "HP: 185 | Tốc độ: Chậm (1.05) | 95g | BOSS • TRIỆU HỒI HỒN MA", statsEn = "HP: 185 | Speed: Slow (1.05) | 95g | BOSS • SUMMONS SOUL WISPS", story = "Chúa tể nghĩa địa cầm lưỡi hái khổng lồ, liên tục triệu hồi Hồn Ma Bay dọc đường đi. Hãy hạ gục nó càng sớm càng tốt!", storyEn = "Dread reaper wielding a giant scythe, periodically summoning flying Soul Wisps right along the path. Focus fire immediately!" },
            new CodexInfo { id = "SoulWisp", isEnemy = true, name = "Hồn Ma Bay (Triệu Hồi)", nameEn = "Soul Wisp (Summoned Air)", stats = "HP: 22 | Tốc độ: Nhanh (2.45) | 12g | BAY TRÊN KHÔNG", statsEn = "HP: 22 | Speed: Fast (2.45) | 12g | FLYING", story = "Linh hồn oán niệm do Tử Thần Đao Phủ triệu hồi. Bay nhanh theo bầy đàn và có thể lọt qua phòng tuyến nếu thiếu tướng đánh không!", storyEn = "Restless spirit conjured by the Undead Executioner. Swarms swiftly through the air if anti-air coverage is lacking." }
        };

        private void Start()
        {
            Time.timeScale = 1f;
            if (RequestedScreenOnLoad.HasValue)
            {
                currentScreen = RequestedScreenOnLoad.Value;
                RequestedScreenOnLoad = null;
            }
        }

        private Sprite FindSprite(string id)
        {
            if (codexSprites == null) return null;
            foreach (var e in codexSprites)
                if (e != null && e.id == id) return e.sprite;
            return null;
        }

        private void DrawPortrait(Rect rect, string id)
        {
            Sprite sp = FindSprite(id);
            if (sp != null && sp.texture != null)
            {
                Texture2D tex = sp.texture;
                Rect tr = sp.textureRect;
                Rect uv = new Rect(tr.x / tex.width, tr.y / tex.height, tr.width / tex.width, tr.height / tex.height);
                GUI.DrawTextureWithTexCoords(rect, tex, uv, true);
            }
            else
            {
                GUI.Box(rect, "?");
            }
        }

        private float uiW = 1024f;
        private float uiH = 576f;

        private void OnGUI()
        {
            TDUiTheme.EnsureInit();
            GUI.skin.box = TDUiTheme.PanelBox;
            GUI.skin.button = TDUiTheme.Button;

            float scale = Mathf.Clamp(Mathf.Min(Screen.width / 1024f, Screen.height / 576f), 0.72f, 2.25f);
            uiW = Screen.width / scale;
            uiH = Screen.height / scale;

            Matrix4x4 prevMatrix = GUI.matrix;
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(scale, scale, 1f));

            if (backgroundTexture != null)
            {
                GUI.DrawTexture(new Rect(0, 0, uiW, uiH), backgroundTexture, ScaleMode.ScaleAndCrop);
            }

            switch (currentScreen)
            {
                case MenuScreen.Home: DrawHome(); break;
                case MenuScreen.SaveSlots: DrawSaveSlots(); break;
                case MenuScreen.SlotHub: DrawSlotHub(); break;
                case MenuScreen.StageSelect: DrawStageSelect(); break;
                case MenuScreen.HeroLoadout: DrawHeroLoadout(); break;
                case MenuScreen.StarUpgrades: DrawStarUpgrades(); break;
                case MenuScreen.Codex: DrawCodex(); break;
                case MenuScreen.NpcLoadout: DrawNpcLoadout(); break;
                case MenuScreen.Credits: DrawCredits(); break;
                case MenuScreen.Online: if (TDOnlinePanel.Draw(uiW, uiH)) currentScreen = MenuScreen.Home; break;
            }

            GUI.matrix = prevMatrix;
        }

        // Clean 3-option Main Menu + Language Toggle + Quit
        private void DrawHome()
        {
            float w = 460f;
            float h = 446f;
            float x = (uiW - w) * 0.5f;
            float y = (uiH - h) * 0.5f;

            GUI.Box(new Rect(x, y, w, h), "", TDUiTheme.PanelBox);

            GUIStyle subStyle = new GUIStyle(TDUiTheme.CenterLabel) { fontSize = 13, fontStyle = FontStyle.Normal };
            subStyle.normal.textColor = new Color(1f, 0.88f, 0.48f, 1f);

            GUI.Box(new Rect(x + 36, y + 18, w - 72, 46), "TOWER DEFENSE PIXEL", TDUiTheme.RibbonBanner);
            GUI.Label(new Rect(x + 16, y + 68, w - 32, 24), TDLoc.T("30 Ải • 10 Chương • Chế Độ Vô Tận", "30 Stages • 10 Chapters • Endless Mode"), subStyle);

            if (GUI.Button(new Rect(x + 64, y + 112, w - 128, 48), TDLoc.T("Bắt Đầu", "Play Game"), TDUiTheme.Button))
            {
                currentScreen = MenuScreen.SaveSlots;
            }

            if (GUI.Button(new Rect(x + 64, y + 172, w - 128, 44), TDLoc.T("Credits & Bản Quyền", "Credits & Licenses"), TDUiTheme.Button))
            {
                currentScreen = MenuScreen.Credits;
            }

            if (GUI.Button(new Rect(x + 64, y + 228, w - 128, 44), TDLoc.T("Ủng Hộ / Trang Itch.io", "Support / Itch.io Page"), TDUiTheme.Button))
            {
                if (!string.IsNullOrEmpty(donateOrItchUrl)) Application.OpenURL(donateOrItchUrl);
            }

            if (GUI.Button(new Rect(x + 64, y + 284, w - 128, 44), TDLoc.T("Online • AI • AR", "Online • AI • AR"), TDUiTheme.Button))
            {
                currentScreen = MenuScreen.Online;
            }

            if (GUI.Button(new Rect(x + 145, y + 348, w - 290, 40), TDLoc.T("Thoát Game", "Quit"), TDUiTheme.SmallButton))
            {
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#else
                Application.Quit();
#endif
            }
        }

        // 3 Independent Save Slots
        private void DrawSaveSlots()
        {
            float w = 580f;
            float h = 380f;
            float x = (uiW - w) * 0.5f;
            float y = (uiH - h) * 0.5f;

            GUI.Box(new Rect(x, y, w, h), "", TDUiTheme.PanelBox);

            GUIStyle nameStyle = TDUiTheme.Label;
            GUIStyle descStyle = new GUIStyle(TDUiTheme.Label) { fontSize = 13, fontStyle = FontStyle.Normal };
            GUIStyle btnStyle = TDUiTheme.Button;

            GUI.Box(new Rect(x + 20, y + 14, 340, 38), TDLoc.T("CHỌN TIẾN TRÌNH LƯU (3 Ô)", "SELECT SAVE SLOT (3 SLOTS)"), TDUiTheme.RibbonBanner);
            if (GUI.Button(new Rect(x + w - 110, y + 16, 90, 34), TDLoc.T("Quay lại", "Back"), btnStyle))
            {
                currentScreen = MenuScreen.Home;
            }

            for (int slot = 1; slot <= TDProgressManager.SaveSlotCount; slot++)
            {
                float ry = y + 72f + (slot - 1) * 94f;
                bool hasSave = TDProgressManager.SlotHasSave(slot);

                GUI.Box(new Rect(x + 20, ry, w - 40, 82), "");
                GUI.Label(new Rect(x + 36, ry + 12, 340, 26), TDLoc.T($"Tiến Trình {slot}", $"Save Slot {slot}"), nameStyle);
                GUI.Label(new Rect(x + 36, ry + 42, 350, 26),
                    TDLoc.IsEnglish ? (hasSave ? $"In Progress — Click Continue" : "Empty Slot — Start New Game") : TDProgressManager.GetSlotSummary(slot), descStyle);

                if (GUI.Button(new Rect(x + w - 196, ry + 20, 100, 42), hasSave ? TDLoc.T("Tiếp Tục", "Continue") : TDLoc.T("Chơi Mới", "New Game"), btnStyle))
                {
                    TDProgressManager.SelectOrCreateSlot(slot);
                    currentScreen = MenuScreen.SlotHub;
                }

                GUI.enabled = hasSave;
                if (GUI.Button(new Rect(x + w - 88, ry + 20, 56, 42), TDLoc.T("Xóa", "Del")))
                {
                    TDProgressManager.DeleteSlot(slot);
                }
                GUI.enabled = true;
            }
        }

        // Scenic Village Hub: Distinct Icon Buttons placed around the fantasy village backdrop!
        private void DrawSlotHub()
        {
            // Clean top info bar
            GUI.Box(new Rect(0, 0, uiW, 54), "", TDUiTheme.TopBarBox);
            if (GUI.Button(new Rect(14, 10, 120, 34), TDLoc.T("◀ Đổi Ô Lưu", "◀ Save Slots"), TDUiTheme.Button))
            {
                currentScreen = MenuScreen.SaveSlots;
            }
            GUI.Label(new Rect(144, 10, uiW - 390, 34),
                TDLoc.T(
                    $"TIẾN TRÌNH {TDProgressManager.ActiveSlot}  •  {TDProgressManager.AvailableStars} ★ (Tổng: {TDProgressManager.TotalEarnedStars} ★)  •  Ải {TDProgressManager.HighestUnlockedStage}/{TDProgressManager.ImplementedStages}",
                    $"SLOT {TDProgressManager.ActiveSlot}  •  {TDProgressManager.AvailableStars} ★ (Total: {TDProgressManager.TotalEarnedStars} ★)  •  Stage {TDProgressManager.HighestUnlockedStage}/{TDProgressManager.ImplementedStages}"),
                TDUiTheme.Label);

#if !UNITY_WEBGL
            if (GUI.Button(new Rect(uiW - 238, 10, 224, 34), TDLoc.T("Phòng Test (∞ Vàng • ∞ Quái)", "Sandbox (∞ Gold • ∞ Mobs)"), TDUiTheme.SmallButton))
            {
                TDGameManager.SandboxTestMode = true;
                SceneManager.LoadScene("Stage_01");
                return;
            }
#endif

            float sw = uiW;
            float sh = uiH;

            if (DrawHubIconButton(new Rect(sw * 0.10f, sh * 0.25f, 168f, 130f), TDUiTheme.IconSwords, TDLoc.T("CHỌN ẢI", "STAGES"), TDLoc.T("Ải 1 - 30 (10 Chương)", "Stages 1 - 30 (10 Ch)")))
                currentScreen = MenuScreen.StageSelect;

            var eqH = TDProgressManager.GetEquippedHeroes();
            if (DrawHubIconButton(new Rect(sw * 0.42f, sh * 0.22f, 168f, 130f), TDUiTheme.IconStarGold, TDLoc.T("ĐỘI HÌNH TƯỚNG", "HERO SQUAD"), TDLoc.T($"{eqH.Count}/4 (7 Tướng)", $"{eqH.Count}/4 (7 Heroes)")))
                currentScreen = MenuScreen.HeroLoadout;

            if (DrawHubIconButton(new Rect(sw * 0.74f, sh * 0.25f, 168f, 130f), TDUiTheme.IconHammer, TDLoc.T("NÂNG CẤP SAO", "STAR TREE"), TDLoc.T($"{TDProgressManager.AvailableStars} ★ khả dụng", $"{TDProgressManager.AvailableStars} ★ available")))
                currentScreen = MenuScreen.StarUpgrades;

            if (DrawHubIconButton(new Rect(sw * 0.10f, sh * 0.63f, 168f, 128f), TDUiTheme.IconBook, TDLoc.T("TỪ ĐIỂN", "CODEX"), TDLoc.T("7 Tướng • 14 Quái", "7 Heroes • 14 Mobs")))
                currentScreen = MenuScreen.Codex;

            bool endlessOpen = TDProgressManager.IsEndlessUnlocked;
            int bestEndless = TDProgressManager.GetEndlessBestWave();
            string endlessSub = endlessOpen
                ? (bestEndless > 0 ? TDLoc.T($"Kỷ lục: Đợt {bestEndless} • 3 Lane", $"Best: Wave {bestEndless} • 3 Lanes") : TDLoc.T("3 Lane • Buff mỗi 5 Đợt", "3 Lanes • 5-Wave Buffs"))
                : TDLoc.T("Mở sau khi qua Ải 15", "Clear Stage 15 to unlock");
            GUI.enabled = endlessOpen;
            if (DrawHubIconButton(new Rect(sw * 0.42f, sh * 0.63f, 168f, 128f), TDUiTheme.IconSwords, TDLoc.T("VÔ TẬN (ENDLESS)", "ENDLESS MODE"), endlessSub))
            {
                TDGameManager.SandboxTestMode = false;
                SceneManager.LoadScene(TDProgressManager.EndlessSceneName);
                return;
            }
            GUI.enabled = true;

            var eq = TDProgressManager.GetEquippedSupports();
            if (DrawHubIconButton(new Rect(sw * 0.74f, sh * 0.63f, 168f, 128f), TDUiTheme.IconShield, TDLoc.T("NPC HỖ TRỢ", "SUPPORT NPCs"), TDLoc.T($"{eq.Count}/3 Đang mang", $"{eq.Count}/3 Equipped")))
                currentScreen = MenuScreen.NpcLoadout;
        }

        private bool DrawHubIconButton(Rect rect, Texture2D icon, string title, string subtitle)
        {
            bool clicked = GUI.Button(rect, "", TDUiTheme.Button);
            if (icon != null)
            {
                float iconSize = 58f;
                GUI.DrawTexture(new Rect(rect.x + (rect.width - iconSize) * 0.5f, rect.y + 10f, iconSize, iconSize), icon, ScaleMode.ScaleToFit);
            }
            GUI.Label(new Rect(rect.x + 6, rect.y + 72f, rect.width - 12, 24f), title, TDUiTheme.CenterLabel);
            GUIStyle sub = new GUIStyle(TDUiTheme.CenterLabel) { fontSize = 12, fontStyle = FontStyle.Normal };
            sub.normal.textColor = new Color(1f, 0.88f, 0.45f, 1f);
            GUI.Label(new Rect(rect.x + 6, rect.y + 96f, rect.width - 12, 20f), subtitle, sub);
            return clicked;
        }

        private void DrawStageSelect()
        {
            float w = Mathf.Min(820f, uiW - 40f);
            float h = Mathf.Min(560f, uiH - 40f);
            float x = (uiW - w) * 0.5f;
            float y = (uiH - h) * 0.5f;

            GUI.Box(new Rect(x, y, w, h), "", TDUiTheme.PanelBox);

            GUIStyle chapStyle = TDUiTheme.Label;
            GUIStyle btnStyle = TDUiTheme.Button;

            GUI.Box(new Rect(x + 20, y + 12, 360, 38), TDLoc.T($"CHỌN ẢI  •  Tổng Sao: {TDProgressManager.TotalEarnedStars} ★", $"STAGE SELECT  •  Stars: {TDProgressManager.TotalEarnedStars} ★"), TDUiTheme.RibbonBanner);

#if !UNITY_WEBGL
            if (GUI.Button(new Rect(x + w - 310, y + 16, 190, 34), TDLoc.T("Mở test 30 Ải + Endless", "Unlock All 30 + Endless"), TDUiTheme.SmallButton))
                TDProgressManager.UnlockChapter1ForTesting();
#endif
            if (GUI.Button(new Rect(x + w - 110, y + 16, 90, 34), TDLoc.T("Quay lại", "Back"), btnStyle))
                currentScreen = MenuScreen.SlotHub;

            // Page switcher: Chapters 1-5 vs Chapters 6-10
            float tabW = (w - 56f) * 0.5f;
            Color prevBg = GUI.backgroundColor;
            GUI.backgroundColor = stagePage == 0 ? new Color(1f, 0.88f, 0.48f, 1f) : Color.white;
            if (GUI.Button(new Rect(x + 22, y + 58, tabW, 30), TDLoc.T("Chương 1–5 (Ải 1–15)", "Chapters 1–5 (Stages 1–15)"), TDUiTheme.SmallButton))
                stagePage = 0;
            GUI.backgroundColor = stagePage == 1 ? new Color(1f, 0.88f, 0.48f, 1f) : Color.white;
            if (GUI.Button(new Rect(x + 34 + tabW, y + 58, tabW, 30), TDLoc.T("Chương 6–10 (Ải 16–30 • Khó & Rộng)", "Chapters 6–10 (Stages 16–30 • Wide & Hard)"), TDUiTheme.SmallButton))
                stagePage = 1;
            GUI.backgroundColor = prevBg;

            int unlocked = TDProgressManager.HighestUnlockedStage;
            float rowY = y + 96f;
            float rowH = (h - 110f) / 5f;
            string[] chTitles = TDLoc.IsEnglish ? chapterTitlesEn : chapterTitlesVi;
            int startCh = stagePage * 5;

            for (int ch = startCh; ch < startCh + 5; ch++)
            {
                GUI.Label(new Rect(x + 22, rowY, w - 44, 24), chTitles[ch], chapStyle);
                float cardW = (w - 64f) / 3f;
                for (int s = 0; s < 3; s++)
                {
                    int stageNum = ch * 3 + s + 1;
                    bool implemented = stageNum <= TDProgressManager.ImplementedStages;
                    bool isUnlocked = implemented && stageNum <= unlocked;

                    GUI.enabled = isUnlocked;
                    string stWord = TDLoc.T("Ải", "Stage");
                    Rect btnRect = new Rect(x + 22 + s * (cardW + 10f), rowY + 26f, cardW, rowH - 36f);
                    string label = implemented && isUnlocked
                        ? $"{stWord} {stageNum}        "
                        : $"{stWord} {stageNum} ({TDLoc.T("Khóa", "Locked")})";

                    if (GUI.Button(btnRect, label, btnStyle))
                    {
                        TDGameManager.SandboxTestMode = false;
                        SceneManager.LoadScene(TDProgressManager.GetSceneNameForStage(stageNum));
                    }

                    if (implemented && isUnlocked)
                    {
                        int earned = TDProgressManager.GetStageStars(stageNum);
                        float ss = 16f;
                        float sx = btnRect.xMax - 64f;
                        float sy = btnRect.y + (btnRect.height - ss) * 0.5f;
                        for (int k = 0; k < 3; k++)
                        {
                            Texture2D st = k < earned ? TDUiTheme.IconStarGold : TDUiTheme.IconStarEmpty;
                            if (st != null) GUI.DrawTexture(new Rect(sx + k * (ss + 3f), sy, ss, ss), st, ScaleMode.ScaleToFit);
                        }
                    }
                }
                GUI.enabled = true;
                rowY += rowH;
            }
        }

        // 7-Branch Vertical Skill Tree (3 Nodes Bottom -> Top per branch; ~10% per level!)
        private void DrawStarUpgrades()
        {
            float w = Mathf.Min(980f, uiW - 20f);
            float h = Mathf.Min(548f, uiH - 28f);
            float x = (uiW - w) * 0.5f;
            float y = (uiH - h) * 0.5f;

            GUI.Box(new Rect(x, y, w, h), "", TDUiTheme.PanelBox);

            GUI.Box(new Rect(x + 20, y + 14, 340, 38), TDLoc.T($"CÂY NÂNG CẤP SAO  •  {TDProgressManager.AvailableStars} ★", $"STAR UPGRADE TREE  •  {TDProgressManager.AvailableStars} ★"), TDUiTheme.RibbonBanner);
            if (GUI.Button(new Rect(x + w - 354, y + 16, 134, 34), TDLoc.T("Hoàn lại Sao", "Reset Stars"), TDUiTheme.SmallButton)) TDProgressManager.ResetUpgrades();
#if !UNITY_WEBGL
            if (GUI.Button(new Rect(x + w - 212, y + 16, 98, 34), "+3 ★ Test", TDUiTheme.SmallButton)) TDProgressManager.AddTestStars(3);
#endif
            if (GUI.Button(new Rect(x + w - 106, y + 16, 88, 34), TDLoc.T("Quay lại", "Back"), TDUiTheme.Button)) currentScreen = MenuScreen.SlotHub;

            var branches = new[]
            {
                (StarUpgradeType.StartGold,      TDLoc.T("Vàng Đầu",   "Start Gold"),   new[] { "+20g", "+40g", "+60g" }),
                (StarUpgradeType.KillGold,       TDLoc.T("Vàng Quái",  "Kill Gold"),    new[] { "+10%", "+20%", "+30%" }),
                (StarUpgradeType.DefenderDamage, TDLoc.T("Sát Thương", "Damage"),       new[] { "+10%", "+20%", "+30%" }),
                (StarUpgradeType.AttackSpeed,    TDLoc.T("Tốc Đánh",   "Atk Speed"),    new[] { "+10%", "+20%", "+30%" }),
                (StarUpgradeType.AttackRange,    TDLoc.T("Tầm Bắn",    "Range"),        new[] { "+10%", "+20%", "+30%" }),
                (StarUpgradeType.BaseHealth,     TDLoc.T("Máu Làng",   "Base HP"),      new[] { "+3HP", "+6HP", "+9HP" }),
                (StarUpgradeType.SellRefund,     TDLoc.T("Hoàn Bán",   "Sell Refund"),  new[] { "80%",  "90%",  "100%" })
            };

            float colGap = 10f;
            float colW = (w - 32f - colGap * (branches.Length - 1)) / branches.Length;
            float nodeW = Mathf.Min(126f, colW - 2f);
            float nodeH = 78f;
            float bottomNodeY = y + h - 134f;
            float stepY = 118f;

            GUIStyle branchTitleStyle = new GUIStyle(TDUiTheme.CenterLabel) { fontSize = 13, fontStyle = FontStyle.Bold };

            for (int b = 0; b < branches.Length; b++)
            {
                var br = branches[b];
                int curLv = TDProgressManager.GetUpgradeLevel(br.Item1);
                float colX = x + 16f + b * (colW + colGap);
                float nodeX = colX + (colW - nodeW) * 0.5f;
                float centerX = colX + colW * 0.5f;

                GUI.Label(new Rect(colX - 4f, bottomNodeY + nodeH + 10f, colW + 8f, 28f), br.Item2, branchTitleStyle);

                for (int link = 1; link <= 2; link++)
                {
                    float yLow = bottomNodeY - (link - 1) * stepY;
                    float yHigh = bottomNodeY - link * stepY + nodeH;
                    bool lit = curLv > link;
                    GUI.DrawTexture(new Rect(centerX - 3f, yHigh, 6f, yLow - yHigh), lit ? TDUiTheme.LineGlowTex : TDUiTheme.LineDarkTex);
                }

                for (int tier = 1; tier <= 3; tier++)
                {
                    float ny = bottomNodeY - (tier - 1) * stepY;
                    Rect nodeRect = new Rect(nodeX, ny, nodeW, nodeH);

                    bool isUnlocked = curLv >= tier;
                    bool isNext = curLv == tier - 1;
                    int cost = tier;

                    GUIStyle st = new GUIStyle(isUnlocked ? TDUiTheme.NodeUnlocked : (isNext ? TDUiTheme.NodeAvailable : TDUiTheme.NodeLocked));
                    st.fontSize = 12;
                    st.padding = new RectOffset(38, 4, 4, 4);

                    string lvW = TDLoc.T("Cấp", "Lv");
                    string label = isUnlocked
                        ? $"[OK] {lvW}{tier}\n{br.Item3[tier - 1]}"
                        : (isNext ? $"{lvW}{tier} ({cost}*)\n{br.Item3[tier - 1]}" : $"[Lock] {lvW}{tier}\n{br.Item3[tier - 1]}");

                    bool clickable = isNext && TDProgressManager.AvailableStars >= cost;
                    GUI.enabled = isUnlocked || clickable;
                    if (GUI.Button(nodeRect, label, st) && clickable)
                    {
                        TDProgressManager.TryBuyUpgrade(br.Item1);
                    }
                    GUI.enabled = true;

                    Texture2D nodeIcon = TDUiTheme.GetStarNodeIcon(br.Item1, tier);
                    if (nodeIcon != null)
                    {
                        Color prev = GUI.color;
                        GUI.color = isUnlocked ? Color.white : (isNext ? new Color(0.88f, 0.85f, 0.80f, 0.95f) : new Color(0.35f, 0.35f, 0.38f, 0.85f));
                        GUI.DrawTexture(new Rect(nodeRect.x + 8f, nodeRect.y + (nodeRect.height - 28f) * 0.5f, 28f, 28f), nodeIcon, ScaleMode.ScaleToFit);
                        GUI.color = prev;
                    }
                }
            }
        }

        private void DrawHeroLoadout()
        {
            float w = Mathf.Min(820f, uiW - 40f);
            float h = Mathf.Min(560f, uiH - 40f);
            float x = (uiW - w) * 0.5f;
            float y = (uiH - h) * 0.5f;

            GUI.Box(new Rect(x, y, w, h), "", TDUiTheme.PanelBox);

            GUIStyle nameStyle = new GUIStyle(GUI.skin.label) { fontSize = 15, fontStyle = FontStyle.Bold };
            GUIStyle descStyle = new GUIStyle(GUI.skin.label) { fontSize = 12, wordWrap = true };
            GUIStyle btnStyle = new GUIStyle(GUI.skin.button) { fontSize = 14, fontStyle = FontStyle.Bold };

            List<string> equipped = TDProgressManager.GetEquippedHeroes();
            GUI.Box(new Rect(x + 20, y + 12, 370, 38), TDLoc.T($"ĐỘI HÌNH TƯỚNG ({equipped.Count}/4)", $"HERO SQUAD ({equipped.Count}/4 EQUIPPED)"), TDUiTheme.RibbonBanner);

            if (GUI.Button(new Rect(x + w - 110, y + 14, 90, 34), TDLoc.T("Quay lại", "Back"), TDUiTheme.Button))
                currentScreen = MenuScreen.SlotHub;

            GUI.Label(new Rect(x + 20, y + 54, w - 40, 22),
                TDLoc.T("Chọn tối đa 4 anh hùng để mang vào trận đấu (bạn có 7 anh hùng với kỹ năng riêng biệt).",
                        "Pick up to 4 heroes for your battle squad (7 unique heroes available, all evolve at Lv4 and Lv7)."), descStyle);

            float rowH = 78f;
            Rect view = new Rect(x + 20, y + 80, w - 40, h - 96);
            Rect content = new Rect(0, 0, view.width - 20, defenderEntries.Length * (rowH + 6f));

            heroScroll = GUI.BeginScrollView(view, heroScroll, content);
            for (int i = 0; i < defenderEntries.Length; i++)
            {
                var info = defenderEntries[i];
                float iy = i * (rowH + 6f);
                bool isEq = equipped.Contains(info.id);

                GUI.Box(new Rect(0, iy, content.width, rowH), "");
                DrawPortrait(new Rect(10, iy + 9, 60, 60), info.id);
                GUI.Label(new Rect(80, iy + 8, content.width - 230, 24), TDLoc.IsEnglish ? info.nameEn : info.name, nameStyle);
                GUI.Label(new Rect(80, iy + 32, content.width - 230, 38), TDLoc.IsEnglish ? info.statsEn : info.stats, descStyle);

                bool heroUnlocked = TDProgressManager.IsHeroUnlocked(info.id);
                GUI.backgroundColor = isEq ? new Color(0.35f, 0.85f, 0.45f) : Color.white;
                int reqStage = TDProgressManager.GetHeroUnlockStage(info.id);
                string btnLbl = !heroUnlocked
                    ? TDLoc.T($"Mở ở Ải {reqStage}", $"Stage {reqStage}")
                    : (isEq ? TDLoc.T("Đang mang", "Equipped") : TDLoc.T("Chọn vào đội", "Equip"));
                bool canClick = heroUnlocked && (isEq ? (equipped.Count > 1) : (equipped.Count < 4));
                GUI.enabled = canClick;
                if (GUI.Button(new Rect(content.width - 135, iy + 20, 122, 38), btnLbl, btnStyle))
                {
                    if (isEq) equipped.Remove(info.id);
                    else equipped.Add(info.id);
                    TDProgressManager.SetEquippedHeroes(equipped);
                }
                GUI.enabled = true;
                GUI.backgroundColor = Color.white;
            }
            GUI.EndScrollView();
        }

        private void DrawNpcLoadout()
        {
            float w = Mathf.Min(820f, uiW - 40f);
            float h = Mathf.Min(560f, uiH - 40f);
            float x = (uiW - w) * 0.5f;
            float y = (uiH - h) * 0.5f;

            GUI.Box(new Rect(x, y, w, h), "");

            GUIStyle header = new GUIStyle(GUI.skin.label) { fontSize = 21, fontStyle = FontStyle.Bold };
            GUIStyle nameStyle = new GUIStyle(GUI.skin.label) { fontSize = 15, fontStyle = FontStyle.Bold };
            GUIStyle descStyle = new GUIStyle(GUI.skin.label) { fontSize = 13 };
            GUIStyle btnStyle = new GUIStyle(GUI.skin.button) { fontSize = 14, fontStyle = FontStyle.Bold };

            List<string> equipped = TDProgressManager.GetEquippedSupports();
            GUI.Box(new Rect(x + 20, y + 12, 370, 38), TDLoc.T($"CHỌN NPC HỖ TRỢ ({equipped.Count}/3 ĐÃ CHỌN)", $"SUPPORT NPCs ({equipped.Count}/3 EQUIPPED)"), TDUiTheme.RibbonBanner);

#if !UNITY_WEBGL
            bool testCh1 = TDProgressManager.TestSupportInChapter1;
            if (GUI.Button(new Rect(x + w - 315, y + 14, 196, 34), testCh1 ? TDLoc.T("Test ở Ch1: BẬT", "Ch1 Test: ON") : TDLoc.T("Test ở Ch1: TẮT", "Ch1 Test: OFF"), TDUiTheme.SmallButton))
                TDProgressManager.TestSupportInChapter1 = !testCh1;
#endif

            if (GUI.Button(new Rect(x + w - 110, y + 14, 90, 34), TDLoc.T("Quay lại", "Back"), TDUiTheme.Button))
                currentScreen = MenuScreen.SlotHub;

            GUI.Label(new Rect(x + 20, y + 52, w - 40, 22),
#if UNITY_WEBGL
                TDLoc.T(
                    "Quy tắc: Ải 7–9 mang 1 NPC • Ải 10–12 mang 2 NPC • Ải 13–15 mang 3 NPC.",
                    "Support Slots: Stages 7–9 = 1 NPC • Stages 10–12 = 2 NPCs • Stages 13–15 = 3 NPCs."),
#else
                TDLoc.T(
                    "Quy tắc gốc: Ải 7–9 mang 1 NPC • Ải 10–12 mang 2 NPC • Ải 13–15 mang 3 NPC (Bật 'Test ở Ch1' để thử cả 3 ngay!).",
                    "Default slots: Stages 7–9 = 1 NPC • Stages 10–12 = 2 NPCs • Stages 13–15 = 3 NPCs (Toggle 'Ch1 Test' to try all 3 early!)."),
#endif
                descStyle);

            float rowH = 74f;
            Rect view = new Rect(x + 20, y + 76, w - 40, h - 92);
            Rect content = new Rect(0, 0, view.width - 20, TDSupportManager.AllSkills.Length * (rowH + 6f));

            npcScroll = GUI.BeginScrollView(view, npcScroll, content);
            for (int i = 0; i < TDSupportManager.AllSkills.Length; i++)
            {
                var sk = TDSupportManager.AllSkills[i];
                bool isEq = equipped.Contains(sk.id);
                float iy = i * (rowH + 6f);

                GUI.Box(new Rect(0, iy, content.width, rowH), "");
                DrawPortrait(new Rect(10, iy + 9, 56, 56), sk.id);
                GUI.Label(new Rect(76, iy + 10, content.width - 220, 24),
                    $"{TDSupportManager.GetSkillName(sk.id, sk.name)}  ({TDLoc.T("Hồi", "CD")}: {sk.cooldown:0}s)", nameStyle);
                GUI.Label(new Rect(76, iy + 36, content.width - 220, 24), TDSupportManager.GetSkillDesc(sk.id, sk.shortDesc), descStyle);

                GUI.enabled = isEq || equipped.Count < 3;
                if (GUI.Button(new Rect(content.width - 126, iy + 17, 114, 40), isEq ? TDLoc.T("✓ Đang mang", "✓ Equipped") : TDLoc.T("Chọn mang", "Equip"), btnStyle))
                {
                    if (isEq) equipped.Remove(sk.id);
                    else if (equipped.Count < 3) equipped.Add(sk.id);
                    TDProgressManager.SetEquippedSupports(equipped);
                }
                GUI.enabled = true;
            }
            GUI.EndScrollView();
        }

        private void DrawCodex()
        {
            float w = Mathf.Min(820f, uiW - 40f);
            float h = Mathf.Min(560f, uiH - 40f);
            float x = (uiW - w) * 0.5f;
            float y = (uiH - h) * 0.5f;

            GUI.Box(new Rect(x, y, w, h), "");

            GUIStyle header = new GUIStyle(GUI.skin.label) { fontSize = 22, fontStyle = FontStyle.Bold };
            GUIStyle nameStyle = new GUIStyle(GUI.skin.label) { fontSize = 15, fontStyle = FontStyle.Bold };
            GUIStyle statStyle = new GUIStyle(GUI.skin.label) { fontSize = 12, fontStyle = FontStyle.Bold };
            GUIStyle storyStyle = new GUIStyle(GUI.skin.label) { fontSize = 13, wordWrap = true };
            GUIStyle btnStyle = new GUIStyle(GUI.skin.button) { fontSize = 14, fontStyle = FontStyle.Bold };

            GUI.Box(new Rect(x + 20, y + 12, 340, 38), TDLoc.T("TỪ ĐIỂN NHÂN VẬT & QUÁI", "HERO & BESTIARY CODEX"), TDUiTheme.RibbonBanner);
#if !UNITY_WEBGL
            if (GUI.Button(new Rect(x + w - 318, y + 14, 198, 34), TDLoc.T("Mở khóa hết Từ Điển", "Unlock All Entries"), TDUiTheme.SmallButton)) TDProgressManager.UnlockAllBestiary();
#endif
            if (GUI.Button(new Rect(x + w - 110, y + 14, 90, 34), TDLoc.T("Quay lại", "Back"), TDUiTheme.Button)) currentScreen = MenuScreen.SlotHub;

            GUI.enabled = codexTab != 0;
            if (GUI.Button(new Rect(x + 20, y + 58, 224, 34), TDLoc.T($"Nhân Vật Phòng Thủ ({defenderEntries.Length})", $"Defenders ({defenderEntries.Length})"), TDUiTheme.SmallButton)) { codexTab = 0; codexScroll = Vector2.zero; }
            GUI.enabled = codexTab != 1;
            if (GUI.Button(new Rect(x + 254, y + 58, 176, 34), TDLoc.T($"Quái Vật ({enemyEntries.Length})", $"Enemies ({enemyEntries.Length})"), TDUiTheme.SmallButton)) { codexTab = 1; codexScroll = Vector2.zero; }
            GUI.enabled = true;

            CodexInfo[] list = codexTab == 0 ? defenderEntries : enemyEntries;
            float itemH = 100f;
            Rect viewRect = new Rect(x + 20, y + 100, w - 40, h - 116);
            Rect contentRect = new Rect(0, 0, viewRect.width - 20, list.Length * (itemH + 8f));

            codexScroll = GUI.BeginScrollView(viewRect, codexScroll, contentRect);
            for (int i = 0; i < list.Length; i++)
            {
                CodexInfo info = list[i];
                bool unlocked = !info.isEnemy || TDProgressManager.IsEnemyUnlocked(info.id);
                float iy = i * (itemH + 8f);

                GUI.Box(new Rect(0, iy, contentRect.width, itemH), "");
                if (unlocked) DrawPortrait(new Rect(14, iy + 14, 70, 70), info.id);
                else GUI.Box(new Rect(14, iy + 14, 70, 70), "?");

                if (unlocked)
                {
                    GUI.Label(new Rect(98, iy + 8, contentRect.width - 110, 22), TDLoc.IsEnglish ? info.nameEn : info.name, nameStyle);
                    GUI.Label(new Rect(98, iy + 30, contentRect.width - 110, 20), TDLoc.IsEnglish ? info.statsEn : info.stats, statStyle);
                    GUI.Label(new Rect(98, iy + 50, contentRect.width - 110, 44), TDLoc.IsEnglish ? info.storyEn : info.story, storyStyle);
                }
                else
                {
                    GUI.Label(new Rect(98, iy + 26, contentRect.width - 110, 24), TDLoc.T("??? (Chưa chạm trán)", "??? (Undiscovered)"), nameStyle);
                    GUI.Label(new Rect(98, iy + 52, contentRect.width - 110, 24), TDLoc.T("Gặp quái vật này trong trận đấu để mở khóa!", "Encounter this enemy in battle to unlock!"), storyStyle);
                }
            }
            GUI.EndScrollView();
        }

        private void DrawCredits()
        {
            float w = 580f;
            float h = 380f;
            float x = (uiW - w) * 0.5f;
            float y = (uiH - h) * 0.5f;

            GUI.Box(new Rect(x, y, w, h), "", TDUiTheme.PanelBox);

            GUIStyle body = new GUIStyle(GUI.skin.label) { fontSize = 14, wordWrap = true };

            GUI.Box(new Rect(x + 120, y + 14, w - 240, 38), TDLoc.T("CREDITS & BẢN QUYỀN", "CREDITS & LICENSES"), TDUiTheme.RibbonBanner);
            GUI.Label(new Rect(x + 24, y + 66, w - 48, 240),
                TDLoc.T(
                    "• Tilesets 32x32: Pipoya RPG, Cainos Top-Down, Christmas Village, Basic Caves & Dungeons\n\n" +
                    "• Nhân vật phòng thủ & 9 NPC Hỗ Trợ: PixelLab (pixellab.ai)\n\n" +
                    "• Quái vật (Goblin, Skeleton, Zombie, Orc, Lizard Demon):\n  Universal LPC Spritesheet Generator — CC-BY-SA 3.0 / OGA-BY 3.0\n\n" +
                    "• Quái bay (MiniBat, Bat, Mosquito, Eyeball): Flying Enemies Pack\n\n" +
                    "• Hiệu ứng VFX & UI: BDragon1727 & pixelfx (MIT License)\n\n" +
                    "• Nhạc nền 5 Chương: Ninja Adventure Asset Pack (Pixel-boy — CC0)",
                    "- 32x32 Tilesets: Tiny Swords, Cainos Top-Down, Christmas Village, Basic Caves & Dungeons\n\n" +
                    "- Defenders & 9 Support NPCs: PixelLab (pixellab.ai)\n\n" +
                    "- Ground Enemies (Goblin, Skeleton, Zombie, Orc, Lizard Demon):\n  Universal LPC Spritesheet Generator - CC-BY-SA 3.0 / OGA-BY 3.0\n\n" +
                    "- Flying Enemies (MiniBat, Bat, Mosquito, Eyeball): Flying Enemies Pack\n\n" +
                    "- Combat VFX & Fantasy UI: BDragon1727 & pixelfx (MIT License)\n\n" +
                    "- 5-Chapter Soundtrack: Ninja Adventure Asset Pack (Pixel-boy - CC0)"), body);

            if (GUI.Button(new Rect(x + (w - 140f) * 0.5f, y + h - 54, 140, 38), TDLoc.T("Quay lại", "Back"), TDUiTheme.Button))
                currentScreen = MenuScreen.Home;
        }
    }
}

