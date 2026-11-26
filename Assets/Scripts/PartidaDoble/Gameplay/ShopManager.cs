using UnityEngine;

namespace PartidaDoble
{
    /// <summary>Tienda: canje de puntos por emoticonos especiales del personaje (RF-12).</summary>
    public class ShopManager : MonoBehaviour
    {
        public static ShopManager Instance { get; private set; }

        private SaveData D => SaveManager.Instance.Data;
        private PartidaDobleConfig Cfg => PartidaDobleConfig.Instance;

        public EmoteItem Equipped => Cfg.GetEmote(D.emoticonoEquipado);

        private void Awake() => Instance = this;

        public bool Owns(EmoteItem e) => e != null && D.emoticonos.Contains(e.id);
        public bool IsEquipped(EmoteItem e) => e != null && D.emoticonoEquipado == e.id;

        public bool Buy(EmoteItem e)
        {
            if (e == null || Owns(e)) return false;
            if (!ProgressManager.Instance.TrySpend(e.costo))
            {
                GameEvents.Notify("No tienes puntos suficientes para este emoticono.");
                AudioManager.Instance.Play(Sfx.Incorrect);
                return false;
            }

            D.emoticonos.Add(e.id);
            if (string.IsNullOrEmpty(D.emoticonoEquipado)) Equip(e);
            AudioManager.Instance.Play(Sfx.Purchase);
            GameEvents.RaiseEmotePurchased(e);
            GameEvents.Notify($"¡Compraste el emoticono \"{e.nombre}\"!");
            ProgressManager.Instance.SaveProgress(); // punto de guardado: compra en la tienda
            return true;
        }

        public void Equip(EmoteItem e)
        {
            if (!Owns(e)) return;
            D.emoticonoEquipado = e.id;
            GameEvents.RaiseEmoteEquipped(e);
        }
    }
}
