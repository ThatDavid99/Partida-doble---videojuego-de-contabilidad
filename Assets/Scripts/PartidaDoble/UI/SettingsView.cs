using UnityEngine;
using UnityEngine.UI;

namespace PartidaDoble
{
    /// <summary>Configuración del volumen de audio (RF-15).</summary>
    public class SettingsView : UIPanel
    {
        [SerializeField] private Slider musicSlider;
        [SerializeField] private Slider sfxSlider;
        [SerializeField] private Button closeButton;

        private void Awake()
        {
            musicSlider.onValueChanged.AddListener(v => AudioManager.Instance.SetMusicVolume(v));
            sfxSlider.onValueChanged.AddListener(v => AudioManager.Instance.SetSfxVolume(v));
            closeButton.onClick.AddListener(() =>
            {
                AudioManager.Instance.Play(Sfx.Click);
                Hide();
            });
        }

        protected override void OnShown()
        {
            musicSlider.SetValueWithoutNotify(AudioManager.Instance.MusicVolume);
            sfxSlider.SetValueWithoutNotify(AudioManager.Instance.SfxVolume);
        }
    }
}
