using System;
using System.Collections.Generic;
using TowerDefense.VerticalSlice;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TowerDefense.Gameplay
{
    [Serializable]
    public class NpcSupportAsset
    {
        public string id;
        public Sprite portrait;
    }

    public class TDNpcPopinVfx : MonoBehaviour
    {
        private SpriteRenderer sr;
        private Vector3 basePos;
        private float elapsed;
        private const float TotalDuration = 1.15f;

        public static void Spawn(Sprite npcSprite, Vector3 pos, string shout = "")
        {
            if (npcSprite == null) return;
            GameObject go = new GameObject("VFX_NpcPopin");
            go.transform.position = pos;
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = npcSprite;
            sr.sortingOrder = 28;

            TDNpcPopinVfx pop = go.AddComponent<TDNpcPopinVfx>();
            pop.sr = sr;
            pop.basePos = pos;

            if (!string.IsNullOrEmpty(shout))
            {
                TDFloatingText.Spawn(pos + new Vector3(0f, 1.05f, 0f), shout, new Color(1f, 0.94f, 0.48f, 1f), 14, 1.15f);
            }
        }

        private void Update()
        {
            elapsed += Time.deltaTime;
            if (elapsed >= TotalDuration)
            {
                Destroy(gameObject);
                return;
            }

            float t = elapsed / TotalDuration;
            float scale = t < 0.2f
                ? Mathf.Lerp(0.2f, 1.32f, Mathf.Sin((t / 0.2f) * Mathf.PI * 0.5f))
                : (t < 0.35f ? Mathf.Lerp(1.32f, 1.05f, (t - 0.2f) / 0.15f) : 1.05f);

            float hop = Mathf.Abs(Mathf.Sin(t * Mathf.PI * 2.5f)) * 0.35f * (1f - t * 0.5f);
            float tilt = Mathf.Sin(t * Mathf.PI * 6f) * 10f * (1f - t);
            transform.position = basePos + new Vector3(0f, hop, 0f);
            transform.localScale = new Vector3(scale, scale, 1f);
            transform.rotation = Quaternion.Euler(0f, 0f, tilt);

            if (t > 0.72f && sr != null)
            {
                float alpha = 1f - (t - 0.72f) / 0.28f;
                sr.color = new Color(1f, 1f, 1f, Mathf.Clamp01(alpha));
            }
        }
    }

    public class TDGuardBlocker : MonoBehaviour
    {
        public int maxHp = 120;
        public float lifetime = 15f;
        public float blockRadius = 1.15f;
        public int counterDamage = 4;
        public Sprite[] slashVfxFrames;

        private int currentHp;
        private float attackTimer;
        private float lungeTimer;
        private SpriteRenderer sr;
        private Transform hpFill;
        private static Sprite whitePix;

        public void Initialize(Sprite guardSprite, Sprite shadowSprite, Sprite[] slashFrames)
        {
            currentHp = maxHp;
            slashVfxFrames = slashFrames;

            sr = gameObject.AddComponent<SpriteRenderer>();
            sr.sprite = guardSprite;
            sr.sortingOrder = 14;

            if (shadowSprite != null)
            {
                GameObject sh = new GameObject("Shadow");
                sh.transform.SetParent(transform, false);
                sh.transform.localPosition = new Vector3(0f, -0.05f, 0f);
                SpriteRenderer shSr = sh.AddComponent<SpriteRenderer>();
                shSr.sprite = shadowSprite;
                shSr.sortingOrder = 9;
            }

            BuildHpBar();
        }

        private void Update()
        {
            lifetime -= Time.deltaTime;
            if (lifetime <= 0f || currentHp <= 0)
            {
                ReleaseBlockedEnemies();
                Destroy(gameObject);
                return;
            }

            attackTimer -= Time.deltaTime;
            TDEnemy[] enemies = FindObjectsByType<TDEnemy>();
            float rSq = blockRadius * blockRadius;
            TDEnemy engaged = null;

            foreach (TDEnemy e in enemies)
            {
                if (e == null || !e.IsAlive || e.isFlying) continue;
                if ((e.transform.position - transform.position).sqrMagnitude <= rSq)
                {
                    e.SetBlocked(this);
                    if (engaged == null) engaged = e;
                }
            }

            if (lungeTimer > 0f)
            {
                lungeTimer -= Time.deltaTime;
                float s = 1f + Mathf.Sin(Mathf.Clamp01(lungeTimer / 0.18f) * Mathf.PI) * 0.18f;
                transform.localScale = new Vector3(s, s, 1f);
            }
            else
            {
                transform.localScale = Vector3.one;
            }

            if (engaged != null && attackTimer <= 0f)
            {
                attackTimer = 0.75f;
                lungeTimer = 0.18f;
                engaged.TakeDamage(counterDamage);
                VfxPlayerDemo.Spawn("VFX_GuardSlash", engaged.transform.position + new Vector3(0f, 0.4f, 0f), slashVfxFrames, 22f, false, 26, 0.7f);
                if (TDAudioManager.Instance != null) TDAudioManager.Instance.PlaySfx(TDAudioManager.Instance.sfxSlash, 0.55f);
                TakeHit(10);
            }
        }

        public void TakeHit(int dmg)
        {
            currentHp = Mathf.Max(0, currentHp - dmg);
            if (hpFill != null)
            {
                float ratio = Mathf.Clamp01((float)currentHp / Mathf.Max(1, maxHp));
                hpFill.localScale = new Vector3(0.9f * ratio, 0.1f, 1f);
                hpFill.localPosition = new Vector3(-(0.9f - 0.9f * ratio) * 0.5f, 0f, 0f);
            }
        }

        private void ReleaseBlockedEnemies()
        {
            foreach (TDEnemy e in FindObjectsByType<TDEnemy>())
            {
                if (e != null) e.ClearBlockedBy(this);
            }
        }

        private void BuildHpBar()
        {
            if (whitePix == null)
            {
                Texture2D t = new Texture2D(1, 1, TextureFormat.RGBA32, false);
                t.filterMode = FilterMode.Point;
                t.SetPixel(0, 0, Color.white);
                t.Apply();
                whitePix = Sprite.Create(t, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
            }

            GameObject root = new GameObject("GuardHP");
            root.transform.SetParent(transform, false);
            root.transform.localPosition = new Vector3(0f, 1.35f, 0f);

            GameObject bg = new GameObject("BG");
            bg.transform.SetParent(root.transform, false);
            bg.transform.localScale = new Vector3(0.98f, 0.15f, 1f);
            SpriteRenderer bgSr = bg.AddComponent<SpriteRenderer>();
            bgSr.sprite = whitePix;
            bgSr.color = new Color(0.1f, 0.1f, 0.12f, 0.85f);
            bgSr.sortingOrder = 30;

            GameObject fill = new GameObject("Fill");
            fill.transform.SetParent(root.transform, false);
            fill.transform.localScale = new Vector3(0.9f, 0.1f, 1f);
            SpriteRenderer fSr = fill.AddComponent<SpriteRenderer>();
            fSr.sprite = whitePix;
            fSr.color = new Color(0.25f, 0.78f, 1f, 1f);
            fSr.sortingOrder = 31;
            hpFill = fill.transform;
        }
    }

    public class TDPoisonZone : MonoBehaviour
    {
        public float radius = 2.4f;
        public float duration = 5f;
        public int tickDamage = 4;
        private float tickTimer;
        private static Sprite circleSprite;

        public static void Spawn(Vector3 pos, float radius = 2.4f, float duration = 5f, int tickDamage = 4)
        {
            if (circleSprite == null)
            {
                const int sz = 48;
                Texture2D tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
                tex.filterMode = FilterMode.Point;
                for (int y = 0; y < sz; y++)
                    for (int x = 0; x < sz; x++)
                    {
                        float dx = (x - sz * 0.5f) / (sz * 0.48f);
                        float dy = (y - sz * 0.5f) / (sz * 0.48f);
                        float d2 = dx * dx + dy * dy;
                        Color c = d2 <= 1f ? new Color(0.32f, 0.88f, 0.22f, d2 > 0.78f ? 0.65f : 0.35f) : Color.clear;
                        tex.SetPixel(x, y, c);
                    }
                tex.Apply();
                circleSprite = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), 24f);
            }

            GameObject go = new GameObject("VFX_PoisonZone");
            go.transform.position = pos;
            go.transform.localScale = new Vector3(radius, radius, 1f);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = circleSprite;
            sr.sortingOrder = 6;

            TDPoisonZone zone = go.AddComponent<TDPoisonZone>();
            zone.radius = radius;
            zone.duration = duration;
            zone.tickDamage = tickDamage;
        }

        private void Update()
        {
            duration -= Time.deltaTime;
            if (duration <= 0f)
            {
                Destroy(gameObject);
                return;
            }

            tickTimer -= Time.deltaTime;
            if (tickTimer <= 0f)
            {
                tickTimer = 0.5f;
                float rSq = radius * radius;
                foreach (TDEnemy e in FindObjectsByType<TDEnemy>())
                {
                    if (e != null && e.IsAlive && (e.transform.position - transform.position).sqrMagnitude <= rSq)
                    {
                        e.TakeDamage(tickDamage);
                    }
                }
            }
        }
    }

}
