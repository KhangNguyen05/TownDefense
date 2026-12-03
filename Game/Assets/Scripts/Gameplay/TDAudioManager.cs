using UnityEngine;

namespace TowerDefense.Gameplay
{
    public class TDAudioManager : MonoBehaviour
    {
        public static TDAudioManager Instance { get; private set; }

        [Header("Music & SFX")]
        public AudioClip bgmClip;
        public AudioClip sfxSlash;
        public AudioClip sfxFireball;
        public AudioClip sfxSlam;
        public AudioClip sfxClaw;
        public AudioClip sfxDeath;
        public AudioClip sfxBuild;
        public AudioClip sfxVictory;

        [Range(0f, 1f)] public float bgmVolume = 0.28f;
        [Range(0f, 1f)] public float sfxVolume = 0.55f;

        private AudioSource bgmSource;
        private AudioSource sfxSource;
        public bool IsMuted { get; private set; }

        private void Awake()
        {
            Instance = this;

            bgmSource = gameObject.AddComponent<AudioSource>();
            bgmSource.loop = true;
            bgmSource.volume = bgmVolume;

            sfxSource = gameObject.AddComponent<AudioSource>();
            sfxSource.loop = false;
            sfxSource.volume = sfxVolume;
        }

        private void Start()
        {
            if (bgmClip != null)
            {
                bgmSource.clip = bgmClip;
                bgmSource.Play();
            }
        }

        public void ToggleMute()
        {
            IsMuted = !IsMuted;
            if (bgmSource != null) bgmSource.mute = IsMuted;
            if (sfxSource != null) sfxSource.mute = IsMuted;
        }

        public void SetBgmVolume(float v)
        {
            bgmVolume = Mathf.Clamp01(v);
            if (bgmSource != null) bgmSource.volume = bgmVolume;
        }

        public void SetSfxVolume(float v)
        {
            sfxVolume = Mathf.Clamp01(v);
            if (sfxSource != null) sfxSource.volume = sfxVolume;
        }

        public void PlaySfx(AudioClip clip, float volumeScale = 1f)
        {
            if (IsMuted || clip == null || sfxSource == null) return;
            sfxSource.pitch = Random.Range(0.94f, 1.06f);
            sfxSource.PlayOneShot(clip, sfxVolume * volumeScale);
        }

        public void PlayAttackForUnit(string unitId)
        {
            switch (unitId)
            {
                case "Ren":  PlaySfx(sfxSlash, 0.85f); break;
                case "Mira": PlaySfx(sfxFireball, 0.9f); break;
                case "Bram": PlaySfx(sfxSlam, 1.0f); break;
                case "Oru":  PlaySfx(sfxClaw, 0.75f); break;
            }
        }
    }
}
