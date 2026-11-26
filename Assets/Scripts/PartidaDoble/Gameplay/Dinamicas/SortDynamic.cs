using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace PartidaDoble
{
    /// <summary>
    /// Clasificación («archivar el expediente»): el usuario arrastra el expediente del caso hasta
    /// el cajón del archivador que tenga la respuesta correcta y confirma antes de archivarlo.
    /// Para que no sea monótono: una breve presentación (narración, papeles volando, el expediente
    /// cae sobre el escritorio), cajones que cambian de lugar cada pocos segundos y un sello de
    /// «ARCHIVADO» al terminar. Los adornos se crean en tiempo de ejecución sobre la interfaz existente.
    /// </summary>
    public class SortDynamic : ChallengeDynamic
    {
        [SerializeField] private GameObject root;
        [SerializeField] private TextMeshProUGUI situationText;
        [SerializeField] private TextMeshProUGUI questionText;
        [SerializeField] private GameObject timerRoot;
        [SerializeField] private TextMeshProUGUI timerText;
        [SerializeField] private SortCard card;
        [SerializeField] private TextMeshProUGUI cardText;
        [SerializeField] private SortBin[] bins = new SortBin[4];

        [Header("Ritmo")]
        [SerializeField] private float firstShuffleDelay = 6f;
        [SerializeField] private float shuffleInterval = 7f;

        private static readonly Color Paper = new Color(1f, 0.97f, 0.88f);
        private static readonly Color Manila = new Color(1f, 0.89f, 0.64f);
        private static readonly Color Ink = new Color(0.36f, 0.2f, 0.15f);
        private static readonly Color StampRed = new Color(0.78f, 0.18f, 0.18f);

        private const string DefaultHint = "Arrastra el expediente hasta el cajón correcto";

        // Referencias creadas en tiempo de ejecución
        private bool decorated;
        private RectTransform panel;
        private RectTransform row;
        private TextMeshProUGUI hintText;
        private RectTransform shadow;
        private Image shadowImg;
        private Sprite panelSprite;
        private Sprite buttonSprite;
        private TMP_FontAsset font;

        private GameObject promptRoot;
        private TextMeshProUGUI promptText;
        private Button promptAccept;
        private Button promptCancel;

        private GameObject bubbleRoot;
        private Image bubblePortrait;
        private TextMeshProUGUI bubbleName;
        private TextMeshProUGUI bubbleText;
        private bool advanceRequested;

        private Vector2[] slots;
        private int[] slotOfBin;
        private readonly List<GameObject> temps = new List<GameObject>();

        // Estado
        private bool introPlaying;
        private bool confirming;
        private bool archiving;
        private bool shuffling;
        private float shuffleTimer;
        private string lastIntroReto;

        public override string Id => "clasificacion";

        public override string Instructions(ChallengeData reto) =>
            "Arrastra con el ratón el expediente del caso hasta el cajón del archivador que tenga la respuesta correcta y confirma para archivarlo. " +
            "¡Atento: los cajones cambian de lugar cada pocos segundos!";

        public override bool HoldsTimer => introPlaying || archiving;

        private static bool Paused => GameManager.Instance != null && GameManager.Instance.IsPaused;

        private void Awake()
        {
            if (root != null) root.SetActive(false);
        }

        // ------------------------------------------------------------------ Inicio / fin

        protected override void OnBegin()
        {
            root.SetActive(true);
            if (situationText != null) situationText.text = Ctx.reto.situacion;
            questionText.text = Ctx.reto.pregunta;
            string who = string.IsNullOrEmpty(Ctx.reto.personaje) ? "el habitante" : Ctx.reto.personaje;
            cardText.text = $"Caso de\n{who}";

            for (int i = 0; i < bins.Length; i++)
            {
                bool has = i < Ctx.options.Length;
                bins[i].gameObject.SetActive(has);
                if (has) bins[i].Setup(i, Ctx.options[i], this);
            }

            Decorate();
            card.ResetPosition();
            card.Interactable = false;
            ResetBins();
            HidePrompt();
            HideBubble();
            confirming = archiving = shuffling = false;
            shuffleTimer = firstShuffleDelay;
            card.DragStateChanged -= OnCardDrag;
            card.DragStateChanged += OnCardDrag;

            StartCoroutine(Intro());
        }

        protected override void OnEnd()
        {
            StopAllCoroutines();
            card.DragStateChanged -= OnCardDrag;
            foreach (var t in temps) if (t != null) Destroy(t);
            temps.Clear();
            HidePrompt();
            HideBubble();
            card.ResetPosition();
            card.Interactable = true;
            ResetBins();
            introPlaying = confirming = archiving = shuffling = false;
            root.SetActive(false);
        }

        public override void SetTimer(bool visible, float seconds)
        {
            if (timerRoot != null) timerRoot.SetActive(visible);
            if (!visible || timerText == null) return;
            int s = Mathf.CeilToInt(seconds);
            timerText.text = $"Tiempo: {s / 60:00}:{s % 60:00}";
        }

        private void SetHint(string text)
        {
            if (hintText != null) hintText.text = text;
        }

        private void OnCardDrag(bool dragging)
        {
            if (!dragging) foreach (var b in bins) if (b != null) b.ClearHover();
        }

        // ------------------------------------------------------------------ Soltar y confirmar

        /// <summary>Lo llama el cajón al soltar la ficha encima.</summary>
        public void Drop(int binIndex)
        {
            if (!IsRunning || Paused || confirming || archiving || introPlaying) return;
            if (binIndex < 0 || binIndex >= bins.Length) return;
            confirming = true;
            card.Claim();
            card.Interactable = false;
            foreach (var b in bins) b.ClearHover();
            AudioManager.Instance.Play(Sfx.Click);

            var bin = bins[binIndex];
            bin.Bump(0.06f);
            Vector2 above = CardAnchoredOf(bin.Rect.TransformPoint(new Vector3(0f, bin.Rect.rect.yMax + 70f, 0f)));
            card.Play(card.AnimateTo(above, 0.25f, 0.85f, 0f, 1f));
            ShowPrompt(binIndex);
        }

        private void ShowPrompt(int binIndex)
        {
            promptRoot.SetActive(true);
            promptRoot.transform.SetAsLastSibling();
            promptText.text = $"¿Archivar el expediente en este cajón?\n\n<b>{Ctx.options[binIndex]}</b>";
            promptAccept.onClick.RemoveAllListeners();
            promptCancel.onClick.RemoveAllListeners();
            promptAccept.onClick.AddListener(() =>
            {
                if (!IsRunning || !confirming) return;
                HidePrompt();
                StartCoroutine(Archive(binIndex));
            });
            promptCancel.onClick.AddListener(() =>
            {
                if (!IsRunning || !confirming) return;
                HidePrompt();
                confirming = false;
                card.Interactable = true;
                card.ReturnHome();
                SetHint(DefaultHint);
            });
            StartCoroutine(PopIn(promptRoot.transform, 0.18f));
        }

        private void HidePrompt()
        {
            if (promptRoot != null) promptRoot.SetActive(false);
        }

        private IEnumerator Archive(int binIndex)
        {
            archiving = true;
            confirming = false;
            var bin = bins[binIndex];

            // El expediente entra en el cajón
            Vector2 inside = CardAnchoredOf(bin.Rect.TransformPoint(new Vector3(0f, bin.Rect.rect.center.y + 40f, 0f)));
            card.Play(card.AnimateTo(inside, 0.3f, 0.2f, 0f, 0f));
            while (card.Animating) yield return null;

            bin.Bump(0.16f);
            AudioManager.Instance.Play(Sfx.Click);
            Papers(CenterAnchoredOf(bin.Rect.TransformPoint(new Vector3(0f, bin.Rect.rect.yMax, 0f))), 8, 0.6f);

            // Sello de «ARCHIVADO» sobre el cajón
            var stamp = MakeImage("Sello", panel, panelSprite, new Color(1f, 0.9f, 0.88f, 0.92f));
            temps.Add(stamp.gameObject);
            var srt = stamp.rectTransform;
            srt.anchorMin = srt.anchorMax = new Vector2(0.5f, 0.5f);
            srt.sizeDelta = new Vector2(330f, 92f);
            srt.anchoredPosition = CenterAnchoredOf(bin.Rect.TransformPoint(bin.Rect.rect.center));
            var stampText = MakeText("Texto", srt, "ARCHIVADO", 44, StampRed, TextAlignmentOptions.Center);
            Stretch(stampText.rectTransform, 8, 4, 8, 4);
            stampText.fontStyle = FontStyles.Bold;
            yield return Tween(0.18f, k =>
            {
                float s = Mathf.Lerp(2.4f, 1f, k * k);
                srt.localScale = new Vector3(s, s, 1f);
                srt.localRotation = Quaternion.Euler(0, 0, Mathf.Lerp(-30f, -12f, k));
            });
            bin.Bump(0.1f);
            AudioManager.Instance.Play(Sfx.Click);
            yield return Wait(0.8f);

            archiving = false;
            Pick(binIndex);
        }

        // ------------------------------------------------------------------ Presentación

        private IEnumerator Intro()
        {
            introPlaying = true;
            bool repeat = lastIntroReto == Ctx.reto.id;
            lastIntroReto = Ctx.reto.id;
            SetHint("");

            // Todo empieza escondido
            card.Group.alpha = 0f;
            for (int i = 0; i < bins.Length; i++)
            {
                if (!bins[i].gameObject.activeSelf) continue;
                bins[i].Rect.anchoredPosition = slots[i] + Vector2.down * 460f;
                Group(bins[i]).alpha = 0f;
            }

            if (!repeat) yield return Narrate();

            // ¡Los papeles salen volando!
            Papers(new Vector2(0f, 120f), repeat ? 8 : 14, 1f);
            yield return Wait(0.2f);

            // El expediente cae sobre el escritorio
            card.Rect.anchoredPosition = card.StartPos + Vector2.up * 520f;
            card.Rect.localRotation = Quaternion.Euler(0, 0, 18f);
            card.Group.alpha = 1f;
            card.Play(card.AnimateTo(card.StartPos, 0.5f, 1f, 0f, 1f, true));
            while (card.Animating) yield return null;
            Papers(CenterAnchoredOf(card.Rect.TransformPoint(new Vector3(0f, card.Rect.rect.yMin, 0f))), 5, 0.35f);

            // Los cajones suben uno por uno
            int arrived = 0, total = 0;
            for (int i = 0; i < bins.Length; i++)
            {
                if (!bins[i].gameObject.activeSelf) continue;
                total++;
                StartCoroutine(SlideBin(i, () => arrived++));
                yield return Wait(0.09f);
            }
            while (arrived < total) yield return null;

            card.ReturnHome();
            card.Interactable = true;
            SetHint(DefaultHint);
            introPlaying = false;
        }

        private IEnumerator SlideBin(int i, System.Action done)
        {
            var b = bins[i];
            var g = Group(b);
            Vector2 from = b.Rect.anchoredPosition;
            Vector2 to = slots[slotOfBin[i]];
            yield return Tween(0.42f, k =>
            {
                b.Rect.anchoredPosition = Vector2.LerpUnclamped(from, to, EaseOutBack(k));
                g.alpha = Mathf.Clamp01(k * 2.5f);
            });
            b.Bump(0.06f);
            done();
        }

        /// <summary>
        /// Narración breve dentro del panel: StreamingAssets/Contenido/Dialogos/&lt;reto&gt;_dinamica_antes.txt.
        /// Si el archivo no existe, se omite.
        /// </summary>
        private IEnumerator Narrate()
        {
            string file = $"{Ctx.reto.id.ToLowerInvariant()}_dinamica_antes.txt";
            if (!System.IO.File.Exists(System.IO.Path.Combine(ContentRepository.DialoguesRoot, file))) yield break;
            var lines = ContentRepository.LoadDialogue(file);
            if (lines == null || lines.Count == 0) yield break;

            bubbleRoot.SetActive(true);
            bubbleRoot.transform.SetAsLastSibling();
            yield return PopIn(bubbleRoot.transform, 0.2f);

            foreach (var line in lines)
            {
                string who = string.IsNullOrEmpty(line.personaje) ? Ctx.reto.personaje : line.personaje;
                bubbleName.text = who;
                var portrait = PartidaDobleConfig.Instance != null ? PartidaDobleConfig.Instance.GetPortrait(who) : null;
                bubblePortrait.sprite = portrait;
                bubblePortrait.enabled = portrait != null;
                bubbleText.text = line.texto;
                bubbleText.maxVisibleCharacters = 0;
                bubbleText.ForceMeshUpdate();
                int total = bubbleText.textInfo.characterCount;
                advanceRequested = false;

                float shown = 0f;
                while (shown < total)
                {
                    if (!Paused) shown += Time.deltaTime * 45f;
                    if (AdvancePressed()) shown = total;
                    bubbleText.maxVisibleCharacters = Mathf.Min(total, Mathf.FloorToInt(shown));
                    yield return null;
                }
                bubbleText.maxVisibleCharacters = total;
                yield return null;

                float wait = 0f;
                advanceRequested = false;
                while (wait < 4.5f && !AdvancePressed())
                {
                    if (!Paused) wait += Time.deltaTime;
                    yield return null;
                }
                yield return null;
            }
            HideBubble();
        }

        private bool AdvancePressed()
        {
            if (Paused) return false;
            if (advanceRequested) { advanceRequested = false; return true; }
            var kb = Keyboard.current;
            return kb != null && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame);
        }

        private void HideBubble()
        {
            if (bubbleRoot != null) bubbleRoot.SetActive(false);
        }

        // ------------------------------------------------------------------ Cajones que se mueven

        private void Update()
        {
            if (!IsRunning || Paused || !decorated) return;
            if (introPlaying || confirming || archiving || shuffling || card.Dragging) return;
            shuffleTimer -= Time.deltaTime;
            if (shuffleTimer <= 0f) StartCoroutine(Shuffle());
        }

        private IEnumerator Shuffle()
        {
            shuffling = true;
            var active = new List<int>();
            for (int i = 0; i < bins.Length; i++) if (bins[i].gameObject.activeSelf) active.Add(i);
            if (active.Count < 2) { shuffling = false; shuffleTimer = shuffleInterval; yield break; }

            SetHint("¡Atención! Los cajones van a cambiar de lugar…");
            // Aviso: los cajones tiemblan
            yield return Tween(0.5f, k =>
            {
                foreach (int i in active)
                    bins[i].Rect.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(k * Mathf.PI * 8f + i) * 4f * (1f - k));
            });
            foreach (int i in active) bins[i].Rect.localRotation = Quaternion.identity;

            // Nuevo orden (distinto del actual)
            var newSlots = new int[bins.Length];
            for (int i = 0; i < bins.Length; i++) newSlots[i] = slotOfBin[i];
            var taken = new List<int>();
            foreach (int i in active) taken.Add(slotOfBin[i]);
            for (int attempt = 0; attempt < 20; attempt++)
            {
                var pool = new List<int>(taken);
                for (int k = pool.Count - 1; k > 0; k--)
                {
                    int j = Random.Range(0, k + 1);
                    (pool[k], pool[j]) = (pool[j], pool[k]);
                }
                int moved = 0;
                for (int k = 0; k < active.Count; k++)
                {
                    newSlots[active[k]] = pool[k];
                    if (pool[k] != slotOfBin[active[k]]) moved++;
                }
                if (moved >= 2) break;
            }

            AudioManager.Instance.Play(Sfx.Click);
            var from = new Dictionary<int, Vector2>();
            foreach (int i in active) from[i] = bins[i].Rect.anchoredPosition;
            yield return Tween(0.6f, k =>
            {
                float e = Mathf.SmoothStep(0f, 1f, k);
                foreach (int i in active)
                {
                    Vector2 to = slots[newSlots[i]];
                    float dir = to.x >= from[i].x ? 1f : -1f;
                    bins[i].Rect.anchoredPosition = Vector2.Lerp(from[i], to, e) + Vector2.up * Mathf.Sin(k * Mathf.PI) * 70f * dir;
                }
            });
            foreach (int i in active)
            {
                slotOfBin[i] = newSlots[i];
                bins[i].Rect.anchoredPosition = slots[slotOfBin[i]];
                bins[i].Bump(0.05f);
            }

            if (!confirming && !archiving) SetHint(DefaultHint);
            shuffleTimer = shuffleInterval;
            shuffling = false;
        }

        private void ResetBins()
        {
            if (slots == null) return;
            for (int i = 0; i < bins.Length; i++)
            {
                slotOfBin[i] = i;
                bins[i].Rect.anchoredPosition = slots[i];
                bins[i].Rect.localRotation = Quaternion.identity;
                Group(bins[i]).alpha = 1f;
                bins[i].ClearHover();
            }
        }

        private static CanvasGroup Group(SortBin b)
        {
            if (!b.TryGetComponent<CanvasGroup>(out var g)) g = b.gameObject.AddComponent<CanvasGroup>();
            return g;
        }

        // ------------------------------------------------------------------ Sombra de la ficha

        private void LateUpdate()
        {
            if (!decorated || shadow == null) return;
            bool visible = IsRunning && card.gameObject.activeInHierarchy && card.Group.alpha > 0.05f;
            if (shadow.gameObject.activeSelf != visible) shadow.gameObject.SetActive(visible);
            if (!visible) return;

            int ci = card.transform.GetSiblingIndex();
            int si = shadow.GetSiblingIndex();
            if (si != ci - 1) shadow.SetSiblingIndex(si < ci ? ci - 1 : ci);

            var crt = card.Rect;
            float lift = card.Dragging ? 1.8f : (crt.localScale.x > 1.01f ? 1.3f : 1f);
            shadow.anchoredPosition = crt.anchoredPosition + new Vector2(10f, -14f) * lift;
            shadow.localScale = crt.localScale;
            shadow.localRotation = crt.localRotation;
            var c = shadowImg.color;
            c.a = 0.22f * card.Group.alpha / lift;
            shadowImg.color = c;
        }

        // ------------------------------------------------------------------ Papeles al vuelo

        private void Papers(Vector2 at, int count, float strength)
        {
            for (int i = 0; i < count; i++)
            {
                var img = MakeImage("Papel", panel, null, Paper);
                temps.Add(img.gameObject);
                var rt = img.rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = new Vector2(Random.Range(26f, 40f), Random.Range(34f, 50f));
                rt.anchoredPosition = at;
                // Algunas hojas con «renglones»
                if (i % 2 == 0)
                {
                    var lines = MakeImage("Renglones", rt, null, new Color(0.55f, 0.6f, 0.75f, 0.6f));
                    lines.rectTransform.anchorMin = new Vector2(0.2f, 0.45f);
                    lines.rectTransform.anchorMax = new Vector2(0.8f, 0.55f);
                    lines.rectTransform.offsetMin = lines.rectTransform.offsetMax = Vector2.zero;
                }
                Vector2 v = new Vector2(Random.Range(-520f, 520f), Random.Range(280f, 720f)) * strength;
                StartCoroutine(PaperRoutine(img, v, Random.Range(-420f, 420f), Random.Range(0.9f, 1.3f)));
            }
        }

        private IEnumerator PaperRoutine(Image img, Vector2 velocity, float spin, float life)
        {
            var rt = img.rectTransform;
            float t = 0f;
            while (t < life && img != null)
            {
                float dt = Paused ? 0f : Time.deltaTime;
                t += dt;
                velocity += Vector2.down * 1500f * dt;
                velocity.x *= 1f - dt * 1.2f;
                rt.anchoredPosition += velocity * dt + Vector2.right * Mathf.Sin(t * 9f) * 40f * dt;
                rt.localRotation = Quaternion.Euler(0, 0, rt.localEulerAngles.z + spin * dt);
                var c = img.color;
                c.a = Mathf.Clamp01((life - t) / 0.4f);
                img.color = c;
                yield return null;
            }
            if (img != null)
            {
                temps.Remove(img.gameObject);
                Destroy(img.gameObject);
            }
        }

        // ------------------------------------------------------------------ Decoración (una vez)

        private void Decorate()
        {
            if (decorated) return;
            decorated = true;

            panel = (RectTransform)card.transform.parent;
            row = (RectTransform)bins[0].transform.parent;
            font = cardText.font;
            buttonSprite = card.TryGetComponent<Image>(out var cardImg) ? cardImg.sprite : null;
            panelSprite = bins[0].TryGetComponent<Image>(out var binImg) ? binImg.sprite : buttonSprite;
            var hint = panel.Find("Indicacion");
            if (hint != null) hintText = hint.GetComponent<TextMeshProUGUI>();

            // Posiciones de los cajones: se toman del diseño y luego se mueven libremente.
            Canvas.ForceUpdateCanvases();
            var layout = row.GetComponent<HorizontalLayoutGroup>();
            if (layout != null)
            {
                layout.enabled = true;
                LayoutRebuilder.ForceRebuildLayoutImmediate(row);
                layout.enabled = false;
            }
            slots = new Vector2[bins.Length];
            slotOfBin = new int[bins.Length];
            for (int i = 0; i < bins.Length; i++)
            {
                slots[i] = bins[i].Rect.anchoredPosition;
                slotOfBin[i] = i;
                Group(bins[i]);
            }

            // Escritorio de madera detrás de la ficha y los cajones
            var desk = MakeImage("Escritorio", panel, WoodSprite(), Color.white);
            var drt = desk.rectTransform;
            drt.anchorMin = drt.anchorMax = new Vector2(0.5f, 0f);
            drt.pivot = new Vector2(0.5f, 0f);
            drt.anchoredPosition = new Vector2(0f, 22f);
            drt.sizeDelta = new Vector2(1500f, 662f);
            var outline = desk.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0.42f, 0.26f, 0.18f);
            outline.effectDistance = new Vector2(5f, -5f);
            int deskIndex = Mathf.Min(card.transform.GetSiblingIndex(), row.GetSiblingIndex());
            if (hint != null) deskIndex = Mathf.Min(deskIndex, hint.GetSiblingIndex());
            desk.transform.SetSiblingIndex(deskIndex);
            if (hintText != null) hintText.color = new Color(1f, 0.95f, 0.85f);

            // Expediente: color manila, clip y rótulo
            if (cardImg != null) cardImg.color = Manila;
            var clip = MakeImage("Clip", card.transform, null, new Color(0.62f, 0.64f, 0.7f));
            var clrt = clip.rectTransform;
            clrt.anchorMin = clrt.anchorMax = new Vector2(0f, 1f);
            clrt.anchoredPosition = new Vector2(40f, -2f);
            clrt.sizeDelta = new Vector2(22f, 52f);
            clrt.localRotation = Quaternion.Euler(0, 0, 10f);
            var tagText = MakeText("Rotulo", card.transform, "EXPEDIENTE", 18, new Color(0.62f, 0.35f, 0.25f), TextAlignmentOptions.Center);
            var trt = tagText.rectTransform;
            trt.anchorMin = trt.anchorMax = new Vector2(0.5f, 1f);
            trt.anchoredPosition = new Vector2(0f, -16f);
            trt.sizeDelta = new Vector2(300f, 24f);
            tagText.fontStyle = FontStyles.Bold;

            // Sombra de la ficha
            shadowImg = MakeImage("SombraFicha", panel, buttonSprite, new Color(0.25f, 0.13f, 0.06f, 0.22f));
            if (cardImg != null) shadowImg.type = cardImg.type;
            shadow = shadowImg.rectTransform;
            var crt = card.Rect;
            shadow.anchorMin = crt.anchorMin;
            shadow.anchorMax = crt.anchorMax;
            shadow.pivot = crt.pivot;
            shadow.sizeDelta = crt.sizeDelta;
            shadow.SetSiblingIndex(card.transform.GetSiblingIndex());

            BuildPrompt();
            BuildBubble();
        }

        private void BuildPrompt()
        {
            var bg = MakeImage("Confirmar", panel, panelSprite, Paper);
            bg.raycastTarget = true;
            var rt = bg.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(0f, 70f);
            rt.sizeDelta = new Vector2(820f, 250f);
            promptRoot = bg.gameObject;
            promptText = MakeText("Texto", rt, "", 28, Ink, TextAlignmentOptions.Center);
            var prt = promptText.rectTransform;
            prt.anchorMin = new Vector2(0f, 0.36f);
            prt.anchorMax = Vector2.one;
            prt.offsetMin = new Vector2(30f, 0f);
            prt.offsetMax = new Vector2(-30f, -20f);
            promptText.enableAutoSizing = true;
            promptText.fontSizeMin = 18;
            promptText.fontSizeMax = 28;
            promptCancel = MakeButton("Cancelar", rt, "Cancelar", new Vector2(-180f, 52f));
            promptAccept = MakeButton("Archivar", rt, "Archivar", new Vector2(180f, 52f));
            promptRoot.SetActive(false);
        }

        private void BuildBubble()
        {
            var bg = MakeImage("Narracion", panel, panelSprite, Paper);
            bg.raycastTarget = true;
            var rt = bg.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(0f, -150f);
            rt.sizeDelta = new Vector2(1240f, 230f);
            bubbleRoot = bg.gameObject;
            var btn = bubbleRoot.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;
            btn.onClick.AddListener(() => advanceRequested = true);

            var frame = MakeImage("Marco", rt, panelSprite, new Color(0.86f, 0.64f, 0.44f));
            var frt = frame.rectTransform;
            frt.anchorMin = frt.anchorMax = new Vector2(0f, 0.5f);
            frt.anchoredPosition = new Vector2(110f, 0f);
            frt.sizeDelta = new Vector2(170f, 170f);
            bubblePortrait = MakeImage("Retrato", frt, null, Color.white);
            bubblePortrait.preserveAspect = true;
            Stretch(bubblePortrait.rectTransform, 16, 16, 16, 16);

            bubbleName = MakeText("Nombre", rt, "", 30, Ink, TextAlignmentOptions.MidlineLeft);
            var nrt = bubbleName.rectTransform;
            nrt.anchorMin = new Vector2(0f, 1f);
            nrt.anchorMax = new Vector2(1f, 1f);
            nrt.pivot = new Vector2(0.5f, 1f);
            nrt.offsetMin = new Vector2(220f, -64f);
            nrt.offsetMax = new Vector2(-30f, -18f);
            bubbleName.fontStyle = FontStyles.Bold;

            bubbleText = MakeText("Texto", rt, "", 28, Ink, TextAlignmentOptions.TopLeft);
            var brt = bubbleText.rectTransform;
            brt.anchorMin = Vector2.zero;
            brt.anchorMax = Vector2.one;
            brt.offsetMin = new Vector2(220f, 46f);
            brt.offsetMax = new Vector2(-30f, -70f);
            bubbleText.enableAutoSizing = true;
            bubbleText.fontSizeMin = 18;
            bubbleText.fontSizeMax = 28;

            var hint = MakeText("Continuar", rt, "Clic o Espacio para continuar", 20, new Color(0.55f, 0.36f, 0.27f), TextAlignmentOptions.BottomRight);
            var hrt = hint.rectTransform;
            hrt.anchorMin = Vector2.zero;
            hrt.anchorMax = new Vector2(1f, 0f);
            hrt.pivot = new Vector2(0.5f, 0f);
            hrt.offsetMin = new Vector2(220f, 12f);
            hrt.offsetMax = new Vector2(-30f, 42f);
            bubbleRoot.SetActive(false);
        }

        // ------------------------------------------------------------------ Utilidades

        private Image MakeImage(string name, Transform parent, Sprite sprite, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.sprite = sprite;
            if (sprite != null && sprite.border != Vector4.zero) img.type = Image.Type.Sliced;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        private TextMeshProUGUI MakeText(string name, Transform parent, string text, float size, Color color, TextAlignmentOptions align)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var t = go.GetComponent<TextMeshProUGUI>();
            if (font != null) t.font = font;
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.raycastTarget = false;
            return t;
        }

        private Button MakeButton(string name, Transform parent, string label, Vector2 pos)
        {
            var img = MakeImage(name, parent, buttonSprite, Color.white);
            img.raycastTarget = true;
            var rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(300f, 70f);
            var b = img.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            var t = MakeText("Texto", rt, label, 28, Ink, TextAlignmentOptions.Center);
            Stretch(t.rectTransform, 10, 4, 10, 4);
            return b;
        }

        private static void Stretch(RectTransform rt, float left, float bottom, float right, float top)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
        }

        /// <summary>Posición (anclaje centrado) en el panel de un punto del mundo.</summary>
        private Vector2 CenterAnchoredOf(Vector3 world)
        {
            Vector2 local = panel.InverseTransformPoint(world);
            return local - panel.rect.center;
        }

        /// <summary>Posición anclada de la ficha (anclada arriba al centro del panel) para un punto del mundo.</summary>
        private Vector2 CardAnchoredOf(Vector3 world)
        {
            Vector2 local = panel.InverseTransformPoint(world);
            var crt = card.Rect;
            Vector2 a = (crt.anchorMin + crt.anchorMax) * 0.5f;
            Rect r = panel.rect;
            Vector2 anchorRef = new Vector2(Mathf.Lerp(r.xMin, r.xMax, a.x), Mathf.Lerp(r.yMin, r.yMax, a.y));
            return local - anchorRef;
        }

        private IEnumerator PopIn(Transform t, float duration)
        {
            yield return Tween(duration, k =>
            {
                float s = Mathf.LerpUnclamped(0.6f, 1f, EaseOutBack(k));
                t.localScale = new Vector3(s, s, 1f);
            });
        }

        private IEnumerator Tween(float duration, System.Action<float> step)
        {
            float t = 0f;
            while (t < duration)
            {
                if (!Paused) t += Time.deltaTime;
                step(Mathf.Clamp01(t / duration));
                yield return null;
            }
            step(1f);
        }

        private IEnumerator Wait(float seconds)
        {
            float t = 0f;
            while (t < seconds)
            {
                if (!Paused) t += Time.deltaTime;
                yield return null;
            }
        }

        private static float EaseOutBack(float k)
        {
            const float c1 = 1.70158f, c3 = c1 + 1f;
            float x = k - 1f;
            return 1f + c3 * x * x * x + c1 * x * x;
        }

        private static Sprite woodSprite;

        /// <summary>Textura de tablones de madera generada en tiempo de ejecución (estilo pixel).</summary>
        private static Sprite WoodSprite()
        {
            if (woodSprite != null) return woodSprite;
            const int w = 120, h = 54;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            var dark = new Color(0.6f, 0.41f, 0.27f);
            var light = new Color(0.73f, 0.52f, 0.34f);
            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
            {
                int plank = y / 9;
                float seed = plank * 13.7f;
                for (int x = 0; x < w; x++)
                {
                    float grain = Mathf.PerlinNoise(x * 0.06f + seed, y * 0.45f + seed);
                    var c = Color.Lerp(dark, light, grain);
                    if (y % 9 == 0) c *= 0.78f;                               // junta entre tablones
                    if ((x + plank * 37) % 60 == 0) c *= 0.85f;              // extremos de tablón
                    c.a = 1f;
                    px[y * w + x] = c;
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            woodSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
            return woodSprite;
        }
    }
}
