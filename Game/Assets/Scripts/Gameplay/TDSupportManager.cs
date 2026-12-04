using System;
using System.Collections.Generic;
using TowerDefense.VerticalSlice;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TowerDefense.Gameplay
{
    public class TDSupportManager : MonoBehaviour
    {
        public NpcSupportAsset[] npcAssets;
        public Sprite shadowSprite;
        public Sprite[] aoeVfxFrames;
        public Sprite[] sparkVfxFrames;
        public Sprite[] explosionVfxFrames;
        public Sprite[] frostNovaVfxFrames;
        public Sprite[] waterGeyserVfxFrames;
        public Sprite[] fireRingVfxFrames;
        public Sprite[] chargeUpVfxFrames;
        public Sprite[] slashVfxFrames;
        public Sprite[] meteorVfxFrames;
        public Sprite[] blizzardVfxFrames;
        public Sprite[] lightningVfxFrames;
        public Sprite[] fireTornadoVfxFrames;
        public Sprite[] holySmiteVfxFrames;
        public Sprite[] earthStompVfxFrames;
        public Sprite[] groundPoundVfxFrames;

        public struct NpcSkillDef
        {
            public string id;
            public string name;
            public string shortDesc;
            public float cooldown;
            public bool needsGroundClick;
        }

        public static readonly NpcSkillDef[] AllSkills =
        {
            new NpcSkillDef { id = "BaDonThoi",   name = "Bà Đồn Thổi",  shortDesc = "Làm chậm toàn bộ quái 50% (5s)", cooldown = 28f, needsGroundClick = false },
            new NpcSkillDef { id = "TiBanhMi",    name = "Tí Bánh Mì",   shortDesc = "Ném rổ bánh mì nổ AOE 20 DMG", cooldown = 25f, needsGroundClick = true },
            new NpcSkillDef { id = "CoLinhHoa",   name = "Cô Linh Hoa",  shortDesc = "Giải Choáng toàn đội + miễn nhiễm 5s", cooldown = 22f, needsGroundClick = false },
            new NpcSkillDef { id = "OngCanCau",   name = "Ông Cần Câu",  shortDesc = "35 DMG + đẩy lùi quái đầu đàn", cooldown = 24f, needsGroundClick = false },
            new NpcSkillDef { id = "LinhGacDung", name = "Lính Gác Dũng",shortDesc = "Triệu hồi vệ binh 120 HP chặn đường", cooldown = 35f, needsGroundClick = true },
            new NpcSkillDef { id = "DuocSuFenn",  name = "Dược Sư Fenn", shortDesc = "Quăng bình độc AOE (40 DMG / 5s)", cooldown = 30f, needsGroundClick = true },
            new NpcSkillDef { id = "ThoRenHana",  name = "Thợ Rèn Hana", shortDesc = "Nâng cấp miễn phí +1 Cấp cho 1 trụ", cooldown = 65f, needsGroundClick = false },
            new NpcSkillDef { id = "TruongLang",  name = "Trưởng Làng",  shortDesc = "Tăng +50% Sát thương cho 1 trụ (12s)", cooldown = 30f, needsGroundClick = false },
            new NpcSkillDef { id = "BaTamDen",    name = "Bà Tám Đèn",   shortDesc = "Tăng +1.8 Tầm + Đánh Không cho 1 trụ (12s)", cooldown = 30f, needsGroundClick = false }
        };

        private List<NpcSkillDef> activeSlots = new List<NpcSkillDef>();
        private float[] cooldownTimers;
        private int targetingSlotIndex = -1;
        private string toastMessage;
        private float toastTimer;

        private TDGameManager gm;
        public bool IsTargetingGround => targetingSlotIndex >= 0;

        private void Start()
        {
            gm = FindAnyObjectByType<TDGameManager>();
            int stageNum = gm != null ? gm.stageNumber : 1;
            int maxSlots = TDGameManager.SandboxTestMode ? 3 : TDProgressManager.GetAllowedSupportSlotsForStage(stageNum);

            var equipped = TDProgressManager.GetEquippedSupports();
            activeSlots.Clear();
            foreach (string id in equipped)
            {
                if (activeSlots.Count >= maxSlots) break;
                foreach (var def in AllSkills)
                {
                    if (def.id == id)
                    {
                        activeSlots.Add(def);
                        break;
                    }
                }
            }
            cooldownTimers = new float[activeSlots.Count];
        }

        private void Update()
        {
            if (cooldownTimers != null)
            {
                for (int i = 0; i < cooldownTimers.Length; i++)
                {
                    if (cooldownTimers[i] > 0f) cooldownTimers[i] = Mathf.Max(0f, cooldownTimers[i] - Time.deltaTime);
                }
            }

            if (toastTimer > 0f) toastTimer -= Time.deltaTime;

            if (targetingSlotIndex >= 0)
            {
                Camera cam = Camera.main;
                if (cam != null)
                {
                    bool tapped = false;
                    Vector2 sp = Vector2.zero;

                    Touchscreen touch = Touchscreen.current;
                    if (touch != null && touch.primaryTouch.press.wasPressedThisFrame)
                    {
                        tapped = true;
                        sp = touch.primaryTouch.position.ReadValue();
                    }
                    else if (Mouse.current != null)
                    {
                        Mouse m = Mouse.current;
                        if (m.rightButton.wasPressedThisFrame)
                        {
                            targetingSlotIndex = -1;
                            return;
                        }
                        if (m.leftButton.wasPressedThisFrame)
                        {
                            tapped = true;
                            sp = m.position.ReadValue();
                        }
                    }

                    if (tapped)
                    {
                        float scale = TDLoc.GetHudScale();
                        if (sp.y < Screen.height - 68f * scale && sp.y > 92f * scale)
                        {
                            if (TDArBridge.ScreenToWorld(cam, sp, out Vector3 wp)) // AR-aware
                            {
                                ExecuteSkill(targetingSlotIndex, wp);
                                targetingSlotIndex = -1;
                            }
                        }
                    }
                }
            }
        }

        private Sprite GetPortrait(string id)
        {
            if (npcAssets == null) return null;
            foreach (var a in npcAssets)
                if (a != null && a.id == id) return a.portrait;
            return null;
        }

        private void ShowToast(string msg)
        {
            toastMessage = msg;
            toastTimer = 2.4f;
        }

        private void ExecuteSkill(int slotIdx, Vector3 worldPos)
        {
            if (slotIdx < 0 || slotIdx >= activeSlots.Count) return;
            NpcSkillDef def = activeSlots[slotIdx];
            cooldownTimers[slotIdx] = TDGameManager.SandboxTestMode ? 3f : def.cooldown;

            if (TDAudioManager.Instance != null)
            {
                TDAudioManager.Instance.PlaySfx(TDAudioManager.Instance.sfxBuild, 0.9f);
            }

            Sprite npcPortrait = GetPortrait(def.id);

            switch (def.id)
            {
                case "BaDonThoi":
                {
                    Color iceBlue = new Color(0.45f, 0.90f, 1f, 1f);
                    TDNpcPopinVfx.Spawn(npcPortrait, new Vector3(0f, 0.6f, 0f), TDLoc.T("Nghe tin gì chưa?!", "Heard the news?!"));
                    VfxPlayerDemo.Spawn("VFX_BlizzardMain", Vector3.zero, blizzardVfxFrames, 20f, false, 26, 3.0f, iceBlue);
                    VfxPlayerDemo.Spawn("VFX_FrostNovaMain", Vector3.zero, frostNovaVfxFrames, 20f, false, 25, 2.5f, iceBlue);
                    TDPixelBurst.SpawnSatelliteRing(Vector3.zero, blizzardVfxFrames, 4, 3.6f, 1.85f, 22f, 24, iceBlue);
                    TDPixelBurst.Spawn(Vector3.zero, iceBlue, Color.white, 36, 5.8f, 1.7f, 0.65f, 1.2f);
                    foreach (var e in FindObjectsByType<TDEnemy>())
                        if (e != null && e.IsAlive)
                        {
                            e.ApplySlow(0.5f, 5f);
                            VfxPlayerDemo.Spawn("VFX_FrostHit", e.transform.position, frostNovaVfxFrames, 26f, false, 25, 0.85f, iceBlue);
                        }
                    ShowToast(TDLoc.T("Bà Đồn Thổi: Bão băng toàn bản đồ — Làm chậm 50% (5s)!", "Granny Gale: Map-wide Blizzard — Slowed all enemies 50% (5s)!"));
                    break;
                }

                case "TiBanhMi":
                {
                    Color fireRed = new Color(1f, 0.45f, 0.15f, 1f);
                    TDNpcPopinVfx.Spawn(npcPortrait, worldPos + new Vector3(-0.9f, 0.3f, 0f), TDLoc.T("Bánh mì nóng đây!", "Hot bread incoming!"));
                    float rSq = 2.6f * 2.6f;
                    foreach (var e in FindObjectsByType<TDEnemy>())
                        if (e != null && e.IsAlive && (e.transform.position - worldPos).sqrMagnitude <= rSq)
                            e.TakeDamage(20);
                    VfxPlayerDemo.Spawn("VFX_BreadMeteor", worldPos + new Vector3(0f, 0.5f, 0f), meteorVfxFrames, 22f, false, 28, 1.65f);
                    VfxPlayerDemo.Spawn("VFX_BreadExp", worldPos + new Vector3(0f, 0.2f, 0f), explosionVfxFrames, 22f, false, 27, 1.65f, fireRed);
                    VfxPlayerDemo.Spawn("VFX_BreadRing", worldPos + new Vector3(0f, 0.15f, 0f), fireRingVfxFrames, 20f, false, 25, 1.85f, fireRed);
                    TDPixelBurst.SpawnSatelliteRing(worldPos, explosionVfxFrames, 4, 1.45f, 1.05f, 24f, 26, fireRed);
                    TDPixelBurst.Spawn(worldPos + new Vector3(0f, 0.3f, 0f), fireRed, new Color(1f, 0.90f, 0.35f, 1f), 36, 5.4f, 1.65f, 0.58f, 3.0f);
                    ShowToast(TDLoc.T("Tí Bánh Mì: Rổ bánh mì thiên thạch nổ AOE 20 DMG!", "Baker Tim: Bread Meteor exploded for 20 AOE DMG!"));
                    break;
                }

                case "CoLinhHoa":
                {
                    Color holyWhite = new Color(1f, 0.96f, 0.86f, 1f);
                    Color sakuraPink = new Color(1f, 0.72f, 0.88f, 1f);
                    TDNpcPopinVfx.Spawn(npcPortrait, new Vector3(0f, 0.6f, 0f), TDLoc.T("Thanh tẩy!", "Purify!"));
                    foreach (var d in FindObjectsByType<TDDefender>())
                        if (d != null)
                        {
                            d.CleanseAndGrantImmunity(5f);
                            Vector3 dp = d.transform.position;
                            VfxPlayerDemo.Spawn("VFX_CleanseSmite", dp + new Vector3(0, 0.85f, 0), holySmiteVfxFrames, 22f, false, 27, 1.45f, holyWhite);
                            VfxPlayerDemo.Spawn("VFX_CleanseCharge", dp + new Vector3(0, 0.35f, 0), chargeUpVfxFrames, 22f, false, 26, 1.55f, sakuraPink);
                            TDPixelBurst.Spawn(dp + new Vector3(0, 0.5f, 0), holyWhite, sakuraPink, 20, 4.0f, 1.45f, 0.52f, 1.0f);
                        }
                    ShowToast(TDLoc.T("Cô Linh Hoa: Ánh sáng thanh tẩy — Giải Choáng & miễn nhiễm 5s!", "Priestess Linh: Purifying Light — Cleansed Stun & 5s immunity!"));
                    break;
                }

                case "OngCanCau":
                {
                    Color voltGold = new Color(1f, 0.92f, 0.30f, 1f);
                    Color seaCyan  = new Color(0.35f, 0.88f, 1f, 1f);
                    TDEnemy lead = null;
                    float bestScore = -1f;
                    foreach (var e in FindObjectsByType<TDEnemy>())
                    {
                        if (e != null && e.IsAlive && e.GetProgressScore() > bestScore)
                        {
                            bestScore = e.GetProgressScore();
                            lead = e;
                        }
                    }
                    if (lead != null)
                    {
                        Vector3 hitPos = lead.transform.position;
                        TDNpcPopinVfx.Spawn(npcPortrait, hitPos + new Vector3(-0.9f, 0.2f, 0f), TDLoc.T("Cắn câu rồi!", "Hooked one!"));
                        VfxPlayerDemo.Spawn("VFX_ThunderHook", hitPos + new Vector3(0, 1.05f, 0), lightningVfxFrames, 22f, false, 28, 1.65f, voltGold);
                        VfxPlayerDemo.Spawn("VFX_WaterSplash", hitPos + new Vector3(0, 0.55f, 0), waterGeyserVfxFrames, 22f, false, 26, 1.55f, seaCyan);
                        TDPixelBurst.SpawnSatelliteRing(hitPos + new Vector3(0, 0.65f, 0), lightningVfxFrames, 3, 1.15f, 1.05f, 24f, 27, voltGold);
                        TDPixelBurst.Spawn(hitPos + new Vector3(0, 0.5f, 0), voltGold, seaCyan, 32, 5.0f, 1.6f, 0.54f, 2.2f);
                        lead.TakeDamage(35, true, false);
                        lead.PushBack(3.0f);
                        ShowToast(TDLoc.T("Ông Cần Câu: Lôi thủy giật 35 DMG & đẩy lùi quái đầu đàn!", "Angler Oldman: Thunder Hook dealt 35 DMG & knocked back lead enemy!"));
                    }
                    else
                    {
                        cooldownTimers[slotIdx] = 2f;
                        ShowToast(TDLoc.T("Chưa có quái trên sân!", "No enemies on the field!"));
                    }
                    break;
                }

                case "LinhGacDung":
                {
                    Color earthBrown = new Color(0.86f, 0.58f, 0.28f, 1f);
                    Color steelBlue  = new Color(0.55f, 0.85f, 1f, 1f);
                    GameObject guardGo = new GameObject("Support_LinhGacDung");
                    guardGo.transform.position = worldPos;
                    TDGuardBlocker blocker = guardGo.AddComponent<TDGuardBlocker>();
                    blocker.Initialize(npcPortrait, shadowSprite, slashVfxFrames);
                    VfxPlayerDemo.Spawn("VFX_GuardPound", worldPos + new Vector3(0, 0.35f, 0), groundPoundVfxFrames, 22f, false, 26, 1.55f, earthBrown);
                    VfxPlayerDemo.Spawn("VFX_GuardStomp", worldPos + new Vector3(0, 0.2f, 0), earthStompVfxFrames, 22f, false, 25, 1.75f, earthBrown);
                    VfxPlayerDemo.Spawn("VFX_GuardSlash", worldPos + new Vector3(0, 0.45f, 0), slashVfxFrames, 18f, false, 27, 1.85f, steelBlue);
                    TDPixelBurst.Spawn(worldPos + new Vector3(0, 0.3f, 0), earthBrown, steelBlue, 28, 4.6f, 1.55f, 0.50f, 3.8f);
                    TDFloatingText.Spawn(worldPos + new Vector3(0f, 1.15f, 0f), TDLoc.T("Để ta chặn!", "I'll hold them!"), steelBlue, 15, 1.0f);
                    ShowToast(TDLoc.T("Lính Gác Dũng: 'Để ta chặn đường!' (120 HP)", "Guard Dung: 'I'll hold the line!' (120 HP)"));
                    break;
                }

                case "DuocSuFenn":
                {
                    Color toxicGreen = new Color(0.32f, 1.0f, 0.36f, 1f);
                    Color limeGlow   = new Color(0.75f, 1.0f, 0.28f, 1f);
                    TDNpcPopinVfx.Spawn(npcPortrait, worldPos + new Vector3(0.8f, 0.3f, 0f), TDLoc.T("Thuốc độc đây!", "Toxic brew!"));
                    TDPoisonZone.Spawn(worldPos, 2.5f, 5f, 4);
                    VfxPlayerDemo.Spawn("VFX_PoisonStomp", worldPos + new Vector3(0, 0.25f, 0), earthStompVfxFrames, 22f, false, 26, 1.65f, toxicGreen);
                    VfxPlayerDemo.Spawn("VFX_PoisonRing", worldPos + new Vector3(0, 0.2f, 0), fireRingVfxFrames, 20f, false, 27, 1.95f, toxicGreen);
                    TDPixelBurst.SpawnSatelliteRing(worldPos + new Vector3(0, 0.25f, 0), explosionVfxFrames, 4, 1.35f, 1.15f, 22f, 25, toxicGreen);
                    TDPixelBurst.Spawn(worldPos + new Vector3(0, 0.3f, 0), toxicGreen, limeGlow, 36, 4.8f, 1.65f, 0.60f, 2.0f);
                    ShowToast(TDLoc.T("Dược Sư Fenn: Rải vùng độc AOE trong 5s!", "Alchemist Fenn: Deployed Poison Zone AOE (5s)!"));
                    break;
                }

                case "ThoRenHana":
                {
                    Color forgeGold   = new Color(1f, 0.85f, 0.28f, 1f);
                    Color forgeOrange = new Color(1f, 0.48f, 0.14f, 1f);
                    TDDefender upTarget = PickTargetDefender(true);
                    if (upTarget != null)
                    {
                        Vector3 tp = upTarget.transform.position;
                        TDNpcPopinVfx.Spawn(npcPortrait, tp + new Vector3(0.8f, 0.2f, 0f), TDLoc.T("Rèn cấp tốc!", "Express forge!"));
                        upTarget.ApplyFreeUpgrade();
                        VfxPlayerDemo.Spawn("VFX_ForgeSmite", tp + new Vector3(0, 0.95f, 0), holySmiteVfxFrames, 22f, false, 28, 1.55f, forgeGold);
                        VfxPlayerDemo.Spawn("VFX_ForgeRing", tp + new Vector3(0, 0.2f, 0), fireRingVfxFrames, 20f, false, 26, 1.75f, forgeOrange);
                        VfxPlayerDemo.Spawn("VFX_ForgeCharge", tp + new Vector3(0, 0.4f, 0), chargeUpVfxFrames, 22f, false, 27, 1.65f, forgeGold);
                        TDPixelBurst.Spawn(tp + new Vector3(0, 0.5f, 0), forgeGold, forgeOrange, 32, 4.8f, 1.55f, 0.56f, 2.2f);
                        ShowToast(TDLoc.T($"Thợ Rèn Hana: Rèn nâng miễn phí {upTarget.CurrentTitle} lên Cấp {upTarget.level}!", $"Smith Hana: Free upgrade for {upTarget.CurrentTitle} to Lv {upTarget.level}!"));
                    }
                    else
                    {
                        cooldownTimers[slotIdx] = 2f;
                        ShowToast(TDLoc.T("Không có trụ nào có thể nâng cấp!", "No upgradeable defender found!"));
                    }
                    break;
                }

                case "TruongLang":
                {
                    Color warRed  = new Color(1f, 0.35f, 0.16f, 1f);
                    Color warGold = new Color(1f, 0.88f, 0.30f, 1f);
                    TDDefender dmgTarget = PickTargetDefender(false);
                    if (dmgTarget != null)
                    {
                        Vector3 tp = dmgTarget.transform.position;
                        TDNpcPopinVfx.Spawn(npcPortrait, tp + new Vector3(-0.8f, 0.2f, 0f), TDLoc.T("Cố lên nào!", "Charge ahead!"));
                        dmgTarget.ApplyDamageBuff(1.5f, 12f);
                        VfxPlayerDemo.Spawn("VFX_FireTornado", tp + new Vector3(0, 0.65f, 0), fireTornadoVfxFrames, 20f, false, 28, 1.85f, warRed);
                        VfxPlayerDemo.Spawn("VFX_WarRing", tp + new Vector3(0, 0.2f, 0), fireRingVfxFrames, 20f, false, 26, 1.85f, warRed);
                        VfxPlayerDemo.Spawn("VFX_WarCharge", tp + new Vector3(0, 0.45f, 0), chargeUpVfxFrames, 22f, false, 27, 1.65f, warGold);
                        TDPixelBurst.Spawn(tp + new Vector3(0, 0.55f, 0), warRed, warGold, 32, 4.8f, 1.55f, 0.56f, 1.8f);
                        ShowToast(TDLoc.T($"Trưởng Làng: {dmgTarget.CurrentTitle} +50% Sát thương (12s)!", $"Village Chief: {dmgTarget.CurrentTitle} +50% Damage (12s)!"));
                    }
                    else
                    {
                        cooldownTimers[slotIdx] = 2f;
                        ShowToast(TDLoc.T("Hãy đặt ít nhất 1 trụ trước khi dùng!", "Deploy at least 1 defender first!"));
                    }
                    break;
                }

                case "BaTamDen":
                {
                    Color lanternGold  = new Color(1f, 0.94f, 0.48f, 1f);
                    Color lanternWhite = new Color(1f, 0.99f, 0.88f, 1f);
                    TDDefender rngTarget = PickTargetDefender(false);
                    if (rngTarget != null)
                    {
                        Vector3 tp = rngTarget.transform.position;
                        TDNpcPopinVfx.Spawn(npcPortrait, tp + new Vector3(0.8f, 0.2f, 0f), TDLoc.T("Soi sáng!", "Light the way!"));
                        rngTarget.ApplyRangeAirBuff(1.8f, 12f);
                        VfxPlayerDemo.Spawn("VFX_LanternSmite", tp + new Vector3(0, 0.95f, 0), holySmiteVfxFrames, 20f, false, 28, 1.65f, lanternGold);
                        VfxPlayerDemo.Spawn("VFX_LanternCharge", tp + new Vector3(0, 0.4f, 0), chargeUpVfxFrames, 20f, false, 27, 1.75f, lanternWhite);
                        TDPixelBurst.SpawnSatelliteRing(tp + new Vector3(0, 0.55f, 0), chargeUpVfxFrames, 3, 1.05f, 1.1f, 22f, 26, lanternGold);
                        TDPixelBurst.Spawn(tp + new Vector3(0, 0.55f, 0), lanternGold, lanternWhite, 32, 4.6f, 1.55f, 0.56f, 1.2f);
                        ShowToast(TDLoc.T($"Bà Tám Đèn: {rngTarget.CurrentTitle} +1.8 Tầm & Đánh Không (12s)!", $"Lantern Lady: {rngTarget.CurrentTitle} +1.8 Range & Anti-Air (12s)!"));
                    }
                    else
                    {
                        cooldownTimers[slotIdx] = 2f;
                        ShowToast(TDLoc.T("Hãy đặt ít nhất 1 trụ trước khi dùng!", "Deploy at least 1 defender first!"));
                    }
                    break;
                }
            }
        }

        private TDDefender PickTargetDefender(bool mustBeUpgradeable)
        {
            if (gm != null && gm.SelectedDefender != null)
            {
                if (!mustBeUpgradeable || gm.SelectedDefender.CanUpgrade) return gm.SelectedDefender;
            }

            TDDefender best = null;
            foreach (var d in FindObjectsByType<TDDefender>())
            {
                if (d == null) continue;
                if (mustBeUpgradeable && !d.CanUpgrade) continue;
                if (best == null || d.level < best.level) best = d;
            }
            return best;
        }

        public static string GetSkillName(string id, string fallback)
        {
            if (!TDLoc.IsEnglish) return fallback;
            switch (id)
            {
                case "BaDonThoi":   return "Granny Gale";
                case "TiBanhMi":    return "Baker Tim";
                case "CoLinhHoa":   return "Priestess Linh";
                case "OngCanCau":   return "Angler Oldman";
                case "LinhGacDung": return "Guard Dung";
                case "DuocSuFenn":  return "Alchemist Fenn";
                case "ThoRenHana":  return "Smith Hana";
                case "TruongLang":  return "Village Chief";
                case "BaTamDen":    return "Lantern Lady";
                default:            return fallback;
            }
        }

        public static string GetSkillDesc(string id, string fallback)
        {
            if (!TDLoc.IsEnglish) return fallback;
            switch (id)
            {
                case "BaDonThoi":   return "Slow all enemies by 50% (5s)";
                case "TiBanhMi":    return "Throw explosive bread meteor (20 AOE DMG)";
                case "CoLinhHoa":   return "Cleanse Stun on all allies + 5s immunity";
                case "OngCanCau":   return "35 DMG + knockback lead enemy";
                case "LinhGacDung": return "Summon 120 HP Guard to block path";
                case "DuocSuFenn":  return "Drop poison zone AOE (40 DMG / 5s)";
                case "ThoRenHana":  return "Free +1 Level upgrade for 1 defender";
                case "TruongLang":  return "Buff +50% Damage for 1 defender (12s)";
                case "BaTamDen":    return "Buff +1.8 Range & Anti-Air (12s)";
                default:            return fallback;
            }
        }

        public int ActiveSlotCount => activeSlots.Count;

        const int RingSteps = 33;
        static Texture2D circleTex;
        static Texture2D[] ringTex;

        static void EnsureRoundTextures()
        {
            if (circleTex != null) return;
            const int n = 128;
            float c = (n - 1) * 0.5f, outer = n * 0.5f - 1f, inner = outer - 9f;
            circleTex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dist = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c));
                    px[y * n + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(outer - dist + 0.5f) * 255));
                }
            circleTex.SetPixels32(px); circleTex.Apply();

            ringTex = new Texture2D[RingSteps];
            for (int k = 0; k < RingSteps; k++)
            {
                float frac = k / (float)(RingSteps - 1);
                var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        float dx = x - c, dy = y - c, dist = Mathf.Sqrt(dx * dx + dy * dy);
                        float a = Mathf.Clamp01(outer - dist + 0.5f) * Mathf.Clamp01(dist - inner + 0.5f);
                        // Angle from 12 o'clock going clockwise (texture rows run bottom-up).
                        float ang = Mathf.Repeat(Mathf.Atan2(dx, dy) / (Mathf.PI * 2f), 1f);
                        if (ang > frac) a *= 0.18f;
                        px[y * n + x] = new Color32(255, 255, 255, (byte)(a * 255));
                    }
                t.SetPixels32(px); t.Apply();
                ringTex[k] = t;
            }
        }

        private void OnGUI()
        {
            if (activeSlots.Count == 0) return;
            TDUiTheme.EnsureInit();

            float scale = TDLoc.GetHudScale();
            float hudW = Screen.width / scale;
            float hudH = Screen.height / scale;
            Matrix4x4 prevMatrix = GUI.matrix;
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(scale, scale, 1f));

            GUIStyle toastStyle = new GUIStyle(TDUiTheme.PanelBox) { fontSize = 14, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };

            // Round NPC buttons (Kingdom Rush style) in the corner TDHudLayout found free of paths and build spots.
            EnsureRoundTextures();
            Rect group = TDHudLayout.Npc;
            float d = TDHudLayout.NpcSize, gap = TDHudLayout.NpcGap;
            GUIStyle cdStyle = new GUIStyle(TDUiTheme.CenterLabel) { fontSize = 20, fontStyle = FontStyle.Bold };
            GUIStyle tagStyle = new GUIStyle(TDUiTheme.CenterLabel) { fontSize = 11, fontStyle = FontStyle.Bold };

            for (int i = 0; i < activeSlots.Count; i++)
            {
                NpcSkillDef def = activeSlots[i];
                float cd = cooldownTimers[i];
                Rect r = TDHudLayout.NpcVertical
                    ? new Rect(group.x + 8f, group.y + 8f + i * (d + gap), d, d)
                    : new Rect(group.x + 8f + i * (d + gap), group.y + 8f, d, d);

                bool ready = cd <= 0f;
                bool targeting = targetingSlotIndex == i;

                GUI.color = new Color(0.12f, 0.1f, 0.09f, 0.92f);
                GUI.DrawTexture(r, circleTex);
                GUI.color = Color.white;

                Sprite sp = GetPortrait(def.id);
                if (sp != null && sp.texture != null)
                {
                    Texture2D tex = sp.texture;
                    Rect tr = sp.textureRect;
                    Rect uv = new Rect(tr.x / tex.width, tr.y / tex.height, tr.width / tex.width, tr.height / tex.height);
                    float pad = d * 0.18f;
                    GUI.color = ready ? Color.white : new Color(0.55f, 0.55f, 0.55f, 1f);
                    GUI.DrawTextureWithTexCoords(new Rect(r.x + pad, r.y + pad, d - pad * 2f, d - pad * 2f), tex, uv, true);
                    GUI.color = Color.white;
                }

                // Rim: gold when ready, filling clockwise while cooling down, bright when picking a spot.
                float frac = ready ? 1f : 1f - Mathf.Clamp01(cd / Mathf.Max(0.01f, def.cooldown));
                GUI.color = targeting ? new Color(1f, 0.95f, 0.4f, 1f) : (ready ? new Color(0.98f, 0.78f, 0.32f, 1f) : new Color(0.55f, 0.75f, 1f, 1f));
                GUI.DrawTexture(r, ringTex[Mathf.Clamp(Mathf.RoundToInt(frac * (RingSteps - 1)), 0, RingSteps - 1)]);
                GUI.color = Color.white;

                if (!ready) GUI.Label(r, Mathf.CeilToInt(cd).ToString(), cdStyle);
                if (targeting) GUI.Label(new Rect(r.x - 10f, r.yMax - 16f, d + 20f, 16f), TDLoc.T("Chọn chỗ", "Pick spot"), tagStyle);

                GUI.enabled = ready;
                if (GUI.Button(r, new GUIContent("", GetSkillName(def.id, def.name)), GUIStyle.none))
                {
                    if (def.needsGroundClick)
                    {
                        targetingSlotIndex = i;
                        string n = GetSkillName(def.id, def.name);
                        ShowToast(TDLoc.T($"Chạm lên bản đồ để thả {n} (chuột phải để hủy)", $"Tap the map to cast {n} (right-click to cancel)"));
                    }
                    else
                    {
                        ExecuteSkill(i, Vector3.zero);
                    }
                }
                GUI.enabled = true;
            }

            if (toastTimer > 0f && !string.IsNullOrEmpty(toastMessage))
            {
                float tw = Mathf.Min(580f, hudW - 40f);
                GUI.Box(new Rect((hudW - tw) * 0.5f, 70f, tw, 36f), toastMessage, toastStyle);
            }

            GUI.matrix = prevMatrix;
        }
    }
}
