using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace PartidaDoble
{
    /// <summary>
    /// Empujar la caja: el usuario empuja un cofre con su personaje hasta la alfombra de color
    /// de la respuesta correcta. Si el cofre se atasca, puede devolverlo a su lugar con E.
    /// </summary>
    public class EmpujarDynamic : WorldDynamic
    {
        [SerializeField] private DynamicLegendView legend;
        [SerializeField] private Sprite crateSprite;
        [SerializeField] private Sprite zoneSprite;
        [SerializeField] private TMP_FontAsset font;
        [SerializeField] private float crateMin = 2f;
        [SerializeField] private float crateMax = 3.5f;
        [SerializeField] private float zoneMin = 4.5f;
        [SerializeField] private float zoneMax = 8f;
        [SerializeField] private float zoneRadius = 0.85f;
        [SerializeField] private float resetDistance = 1.4f;

        private readonly List<GameObject> zones = new List<GameObject>();
        private GameObject crate;
        private Rigidbody2D crateBody;
        private Vector2 crateStart;
        private bool asking;

        public override string Id => "empujar";

        public override string Instructions(ChallengeData reto) =>
            "Hay un cofre cerca y cuatro alfombras de colores; cada color corresponde a una respuesta (mira la lista de la izquierda). " +
            "Camina contra el cofre para empujarlo hasta la alfombra de la respuesta correcta. Si se atasca, pulsa E junto a él para devolverlo a su lugar.";

        public override string Hint(ChallengeData reto) => "Empuja el cofre hasta la alfombra correcta (E junto al cofre: reiniciar)";

        protected override void Spawn()
        {
            asking = false;
            int n = Mathf.Min(Ctx.options.Length, 4);
            var used = new List<Vector2> { Center };
            if (player != null) used.Add(player.position);

            WorldSpawner.TryFindPoint(Center, crateMin, crateMax, used, 1.5f, out crateStart);
            used.Add(crateStart);
            CreateCrate(crateStart);

            for (int i = 0; i < n; i++)
            {
                Vector2 p = FindZonePoint(used);
                used.Add(p);
                zones.Add(CreateZone(i, p));
            }

            if (legend != null)
            {
                var sprites = new Sprite[n];
                var colors = new Color[n];
                for (int i = 0; i < n; i++) { sprites[i] = zoneSprite; colors[i] = ScreenDynamic.OptionColors[i]; }
                legend.ShowLegend("Alfombras y respuestas", Ctx.options, sprites, colors);
                for (int i = 0; i < n; i++) legend.SetCounter(i, Letter(i));
            }
        }

        private Vector2 FindZonePoint(List<Vector2> used)
        {
            // La alfombra necesita espacio libre alrededor para que el cofre pueda entrar.
            for (int attempt = 0; attempt < 60; attempt++)
            {
                if (!WorldSpawner.TryFindPoint(crateStart, zoneMin, zoneMax, used, 3.2f, out var p)) break;
                if (WorldSpawner.IsFree(p, 0.9f)) return p;
            }
            WorldSpawner.TryFindPoint(crateStart, zoneMin, zoneMax + 3f, used, 2.5f, out var fallback);
            return fallback;
        }

        private void CreateCrate(Vector2 p)
        {
            crate = new GameObject("Cofre");
            crate.transform.position = p;
            crate.transform.localScale = Vector3.one * 1.3f;
            var sr = crate.AddComponent<SpriteRenderer>();
            sr.sprite = crateSprite;
            sr.sortingLayerName = "Player";
            crate.AddComponent<YSorting>();

            crateBody = crate.AddComponent<Rigidbody2D>();
            crateBody.gravityScale = 0f;
            crateBody.freezeRotation = true;
            crateBody.mass = 1.5f;
            crateBody.linearDamping = 9f;
            crateBody.interpolation = RigidbodyInterpolation2D.Interpolate;
            crateBody.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            var col = crate.AddComponent<BoxCollider2D>();
            col.size = new Vector2(0.8f, 0.45f);
            col.offset = new Vector2(0f, -0.15f);
        }

        private GameObject CreateZone(int index, Vector2 p)
        {
            var go = new GameObject($"Alfombra {Letter(index)}");
            go.transform.position = p;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = zoneSprite;
            sr.color = ScreenDynamic.OptionColors[index % ScreenDynamic.OptionColors.Length];
            // En la capa del personaje pero por debajo de todo lo que está en ella (es una alfombra en el suelo).
            sr.sortingLayerName = "Player";
            sr.sortingOrder = -30000;

            if (font != null)
            {
                var label = new GameObject("Letra");
                label.transform.SetParent(go.transform, false);
                var tmp = label.AddComponent<TextMeshPro>();
                tmp.font = font;
                tmp.text = Letter(index);
                tmp.fontSize = 6f;
                tmp.alignment = TextAlignmentOptions.Center;
                tmp.color = new Color(0.42f, 0.26f, 0.2f);
                tmp.rectTransform.sizeDelta = new Vector2(2f, 1.2f);
                var mr = label.GetComponent<MeshRenderer>();
                mr.sortingLayerName = "Player";
                mr.sortingOrder = -29999;
            }
            return go;
        }

        protected override void Despawn()
        {
            foreach (var z in zones) if (z != null) Destroy(z);
            zones.Clear();
            if (crate != null) Destroy(crate);
            crate = null;
            crateBody = null;
            if (legend != null) legend.Hide();
            asking = false;
        }

        private void Update()
        {
            if (!IsRunning || player == null || crate == null) return;
            if (!Playing || asking)
            {
                if (crateBody != null && !Playing) crateBody.linearVelocity = Vector2.zero;
                return;
            }

            Vector2 c = crateBody.position;

            // ¿El cofre llegó a una alfombra?
            for (int i = 0; i < zones.Count; i++)
            {
                if (zones[i] == null) continue;
                if (Vector2.Distance(c, zones[i].transform.position) > zoneRadius) continue;
                Ask(i);
                return;
            }

            // Reiniciar el cofre si se atascó.
            bool near = Vector2.Distance(player.position, c) < resetDistance;
            ShowIndicator(near ? crate.transform : null);
            if (near && InteractPressed)
            {
                asking = true;
                OpenPrompt("Cofre", "¿Quieres devolver el cofre a su lugar inicial?", "Devolver", "Cancelar",
                    () => { ResetCrate(crateStart); asking = false; GameManager.Instance.EnterDynamic(); },
                    () => asking = false);
            }
        }

        private void Ask(int zone)
        {
            asking = true;
            crateBody.linearVelocity = Vector2.zero;
            OpenPrompt($"Alfombra {Letter(zone)}",
                $"¿Entregar el cofre en la alfombra {ScreenDynamic.OptionColorNames[zone]}?\n\n{Ctx.options[zone]}",
                "Entregar", "Todavía no",
                () => Pick(zone),
                () =>
                {
                    asking = false;
                    if (!IsRunning || crate == null) return;
                    // Saca el cofre de la alfombra, hacia su posición inicial.
                    Vector2 z = zones[zone].transform.position;
                    Vector2 dir = (crateStart - z).sqrMagnitude > 0.01f ? (crateStart - z).normalized : Vector2.down;
                    Vector2 p = z + dir * (zoneRadius + 0.8f);
                    ResetCrate(WorldSpawner.IsFree(p, 0.35f) ? p : crateStart);
                });
        }

        private void ResetCrate(Vector2 p)
        {
            if (crateBody == null) return;
            crateBody.linearVelocity = Vector2.zero;
            crateBody.position = p;
            crate.transform.position = p;
        }
    }
}
