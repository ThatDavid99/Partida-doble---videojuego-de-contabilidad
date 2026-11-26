using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PartidaDoble
{
    /// <summary>
    /// Topos: las respuestas asoman por unos instantes en distintas madrigueras.
    /// El usuario hace clic en la respuesta correcta mientras está afuera.
    /// </summary>
    public class TopoDynamic : ScreenDynamic
    {
        [SerializeField] private Button[] moles = new Button[6];
        [SerializeField] private TextMeshProUGUI[] labels = new TextMeshProUGUI[6];
        [SerializeField] private float hiddenOffset = -190f;
        [SerializeField] private float riseTime = 0.18f;
        [SerializeField] private float visibleStart = 2.2f;
        [SerializeField] private float visibleMin = 1.4f;
        [SerializeField] private float gap = 0.45f;

        private readonly List<int> bag = new List<int>();
        private int[] moleOption;
        private int lastHole = -1;

        public override string Id => "topos";

        public override string Instructions(ChallengeData reto) =>
            "Las respuestas se asomarán por unos segundos en las madrigueras. " +
            "Haz clic en la respuesta correcta mientras esté afuera. Si se esconde, espera a que vuelva a salir.";

        protected override void Setup()
        {
            moleOption = new int[moles.Length];
            bag.Clear();
            lastHole = -1;
            for (int i = 0; i < moles.Length; i++)
            {
                int hole = i;
                moleOption[i] = -1;
                moles[i].onClick.RemoveAllListeners();
                moles[i].onClick.AddListener(() => Hit(hole));
                SetMole(i, 0f);
                moles[i].interactable = false;
            }
            SetStatus("Atento: haz clic en la respuesta correcta");
            StartCoroutine(Loop());
        }

        protected override void Cleanup()
        {
            for (int i = 0; i < moles.Length; i++) SetMole(i, 0f);
        }

        private void Hit(int hole)
        {
            if (moleOption == null || moleOption[hole] < 0) return;
            Choose(moleOption[hole]);
        }

        private IEnumerator Loop()
        {
            yield return Wait(0.6f);
            int shown = 0;
            while (IsRunning)
            {
                if (bag.Count == 0)
                {
                    for (int i = 0; i < Ctx.options.Length; i++) bag.Add(i);
                    for (int i = bag.Count - 1; i > 0; i--)
                    {
                        int j = Random.Range(0, i + 1);
                        (bag[i], bag[j]) = (bag[j], bag[i]);
                    }
                }
                int option = bag[0];
                bag.RemoveAt(0);

                int hole;
                do hole = Random.Range(0, moles.Length); while (hole == lastHole && moles.Length > 1);
                lastHole = hole;

                moleOption[hole] = option;
                labels[hole].text = Ctx.options[option];
                moles[hole].image.color = OptionColors[option % OptionColors.Length];
                moles[hole].interactable = true;

                yield return Animate(hole, 0f, 1f);
                float visible = Mathf.Max(visibleMin, visibleStart - shown * 0.08f);
                yield return Wait(visible);
                moles[hole].interactable = false;
                yield return Animate(hole, 1f, 0f);
                moleOption[hole] = -1;
                shown++;
                yield return Wait(gap);
            }
        }

        /// <summary>Espera que se detiene durante la pausa.</summary>
        private IEnumerator Wait(float seconds)
        {
            float t = 0f;
            while (t < seconds)
            {
                if (Active) t += Time.deltaTime;
                yield return null;
            }
        }

        private IEnumerator Animate(int hole, float from, float to)
        {
            float t = 0f;
            while (t < riseTime)
            {
                if (Active) t += Time.deltaTime;
                SetMole(hole, Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t / riseTime)));
                yield return null;
            }
            SetMole(hole, to);
        }

        private void SetMole(int hole, float visible01)
        {
            var rt = (RectTransform)moles[hole].transform;
            rt.anchoredPosition = new Vector2(0f, Mathf.Lerp(hiddenOffset, 0f, visible01));
        }
    }
}
