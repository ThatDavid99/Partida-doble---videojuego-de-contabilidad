using UnityEngine;

namespace PartidaDoble
{
    public enum Sfx { Click, Correct, Incorrect, Unlock, Badge, Purchase, Save }

    /// <summary>
    /// Gestor de audio (Singleton). Los clips se asignan en Resources/PartidaDobleAudio.asset;
    /// si falta alguno, simplemente no suena. El volumen se conserva entre sesiones (RF-15).
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        private const string MusicKey = "pd_volumen_musica";
        private const string SfxKey = "pd_volumen_efectos";

        private static AudioManager instance;

        public static AudioManager Instance
        {
            get
            {
                if (instance == null)
                {
                    var go = new GameObject("[AudioManager]");
                    instance = go.AddComponent<AudioManager>();
                }
                return instance;
            }
        }

        private AudioSource musicSource;
        private AudioSource sfxSource;
        private AudioLibrary library;

        public float MusicVolume { get; private set; }
        public float SfxVolume { get; private set; }

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }
            instance = this;
            DontDestroyOnLoad(gameObject);

            library = Resources.Load<AudioLibrary>("PartidaDobleAudio");
            musicSource = gameObject.AddComponent<AudioSource>();
            musicSource.loop = true;
            musicSource.playOnAwake = false;
            sfxSource = gameObject.AddComponent<AudioSource>();
            sfxSource.playOnAwake = false;

            MusicVolume = PlayerPrefs.GetFloat(MusicKey, 0.6f);
            SfxVolume = PlayerPrefs.GetFloat(SfxKey, 0.8f);
            ApplyVolumes();
        }

        public void PlayMusic(bool gameplay)
        {
            if (library == null) return;
            var clip = gameplay ? library.musicaJuego : library.musicaMenu;
            if (clip == null || musicSource.clip == clip) return;
            musicSource.clip = clip;
            musicSource.Play();
        }

        public void Play(Sfx sfx)
        {
            if (library == null) return;
            AudioClip clip = sfx switch
            {
                Sfx.Click => library.clic,
                Sfx.Correct => library.correcto,
                Sfx.Incorrect => library.incorrecto,
                Sfx.Unlock => library.islaHabilitada,
                Sfx.Badge => library.insignia,
                Sfx.Purchase => library.compra,
                Sfx.Save => library.guardado,
                _ => null
            };
            if (clip != null) sfxSource.PlayOneShot(clip);
        }

        public void SetMusicVolume(float v)
        {
            MusicVolume = Mathf.Clamp01(v);
            PlayerPrefs.SetFloat(MusicKey, MusicVolume);
            PlayerPrefs.Save();
            ApplyVolumes();
        }

        public void SetSfxVolume(float v)
        {
            SfxVolume = Mathf.Clamp01(v);
            PlayerPrefs.SetFloat(SfxKey, SfxVolume);
            PlayerPrefs.Save();
            ApplyVolumes();
        }

        private void ApplyVolumes()
        {
            if (musicSource != null) musicSource.volume = MusicVolume;
            if (sfxSource != null) sfxSource.volume = SfxVolume;
        }
    }
}
