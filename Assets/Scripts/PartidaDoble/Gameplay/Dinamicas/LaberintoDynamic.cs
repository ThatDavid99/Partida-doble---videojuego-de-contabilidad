using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace PartidaDoble
{
    /// <summary>
    /// Laberinto: la ficha empieza en el centro y cada esquina es una salida con una respuesta.
    /// El usuario la lleva (flechas/WASD o clic) hasta la salida de la respuesta correcta.
    /// El laberinto cambia en cada intento.
    /// </summary>
    public class LaberintoDynamic : ScreenDynamic
    {
        [SerializeField] private RectTransform board;
        [SerializeField] private MazeBoard boardInput;
        [SerializeField] private Image wallTemplate;
        [SerializeField] private RectTransform token;
        [SerializeField] private Image[] exitMarkers = new Image[4];
        [SerializeField] private Image[] exitPanels = new Image[4];
        [SerializeField] private TextMeshProUGUI[] exitLabels = new TextMeshProUGUI[4];
        [SerializeField] private int cols = 13;
        [SerializeField] private int rows = 7;
        [SerializeField] private float wallThickness = 8f;
        [SerializeField] private float stepTime = 0.13f;

        private const int N = 0, E = 1, S = 2, W = 3;
        private static readonly Vector2Int[] Dir = { new Vector2Int(0, -1), new Vector2Int(1, 0), new Vector2Int(0, 1), new Vector2Int(-1, 0) };

        private bool[,,] walls;
        private Vector2Int pos;
        private Vector2Int[] exits;
        private readonly List<GameObject> wallObjects = new List<GameObject>();
        private readonly Queue<Vector2Int> path = new Queue<Vector2Int>();
        private float cell;
        private float moveTimer;
        private bool finished;

        public override string Id => "laberinto";

        public override string Instructions(ChallengeData reto) =>
            "Cada esquina del laberinto es una salida con una respuesta. Lleva la ficha desde el centro hasta la salida " +
            "de la respuesta correcta con las flechas o WASD, o haz clic en una casilla para ir hasta ella.";

        protected override void Setup()
        {
            finished = false;
            path.Clear();
            moveTimer = 0f;
            Rect r = board.rect;
            cell = Mathf.Min(r.width / cols, r.height / rows);
            exits = new[] { new Vector2Int(0, 0), new Vector2Int(cols - 1, 0), new Vector2Int(0, rows - 1), new Vector2Int(cols - 1, rows - 1) };

            Generate();
            DrawWalls();

            int n = Mathf.Min(Ctx.options.Length, exits.Length);
            for (int i = 0; i < exits.Length; i++)
            {
                bool has = i < n;
                Color c = ScreenDynamic.OptionColors[i % OptionColors.Length];
                exitMarkers[i].gameObject.SetActive(has);
                exitPanels[i].gameObject.SetActive(has);
                if (!has) continue;
                exitMarkers[i].color = c;
                exitMarkers[i].rectTransform.anchoredPosition = CellCenter(exits[i]);
                exitMarkers[i].rectTransform.sizeDelta = Vector2.one * cell * 0.86f;
                exitPanels[i].color = c;
                exitLabels[i].text = Ctx.options[i];
            }

            pos = new Vector2Int(cols / 2, rows / 2);
            token.sizeDelta = Vector2.one * cell * 0.62f;
            token.anchoredPosition = CellCenter(pos);
            token.SetAsLastSibling();

            if (boardInput != null)
            {
                boardInput.Clicked -= OnBoardClicked;
                boardInput.Clicked += OnBoardClicked;
            }
            SetStatus("Flechas / WASD o clic en una casilla");
        }

        protected override void Cleanup()
        {
            foreach (var go in wallObjects) if (go != null) Destroy(go);
            wallObjects.Clear();
            path.Clear();
            if (boardInput != null) boardInput.Clicked -= OnBoardClicked;
        }

        // ------------------------------------------------------------ Generación

        private void Generate()
        {
            walls = new bool[cols, rows, 4];
            for (int x = 0; x < cols; x++)
                for (int y = 0; y < rows; y++)
                    for (int d = 0; d < 4; d++) walls[x, y, d] = true;

            var visited = new bool[cols, rows];
            var stack = new Stack<Vector2Int>();
            var start = new Vector2Int(cols / 2, rows / 2);
            visited[start.x, start.y] = true;
            stack.Push(start);
            var options = new List<int>(4);
            while (stack.Count > 0)
            {
                var c = stack.Peek();
                options.Clear();
                for (int d = 0; d < 4; d++)
                {
                    var nb = c + Dir[d];
                    if (Inside(nb) && !visited[nb.x, nb.y]) options.Add(d);
                }
                if (options.Count == 0) { stack.Pop(); continue; }
                int dir = options[Random.Range(0, options.Count)];
                var next = c + Dir[dir];
                walls[c.x, c.y, dir] = false;
                walls[next.x, next.y, (dir + 2) % 4] = false;
                visited[next.x, next.y] = true;
                stack.Push(next);
            }

            // Algunos atajos para que haya más de un camino y no sea tan largo.
            int extra = (cols * rows) / 10;
            for (int k = 0; k < extra; k++)
            {
                var c = new Vector2Int(Random.Range(0, cols), Random.Range(0, rows));
                int d = Random.Range(0, 4);
                var nb = c + Dir[d];
                if (!Inside(nb)) continue;
                walls[c.x, c.y, d] = false;
                walls[nb.x, nb.y, (d + 2) % 4] = false;
            }
        }

        private bool Inside(Vector2Int c) => c.x >= 0 && c.y >= 0 && c.x < cols && c.y < rows;

        private Vector2 CellCenter(Vector2Int c) =>
            new Vector2((c.x + 0.5f) * cell - cols * cell * 0.5f, rows * cell * 0.5f - (c.y + 0.5f) * cell);

        private void DrawWalls()
        {
            foreach (var go in wallObjects) if (go != null) Destroy(go);
            wallObjects.Clear();
            for (int x = 0; x < cols; x++)
                for (int y = 0; y < rows; y++)
                {
                    var c = new Vector2Int(x, y);
                    Vector2 p = CellCenter(c);
                    if (y == 0 && walls[x, y, N]) Wall(p + new Vector2(0, cell * 0.5f), true);
                    if (x == 0 && walls[x, y, W]) Wall(p - new Vector2(cell * 0.5f, 0), false);
                    if (walls[x, y, S]) Wall(p - new Vector2(0, cell * 0.5f), true);
                    if (walls[x, y, E]) Wall(p + new Vector2(cell * 0.5f, 0), false);
                }
        }

        private void Wall(Vector2 center, bool horizontal)
        {
            var img = Instantiate(wallTemplate, board);
            img.gameObject.SetActive(true);
            var rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = center;
            rt.sizeDelta = horizontal ? new Vector2(cell + wallThickness, wallThickness) : new Vector2(wallThickness, cell + wallThickness);
            wallObjects.Add(img.gameObject);
        }

        // ------------------------------------------------------------ Movimiento

        private void Update()
        {
            if (!Active || finished) return;
            moveTimer -= Time.deltaTime;

            int dir = KeyDirection(out bool justPressed);
            if (dir >= 0)
            {
                path.Clear();
                if (justPressed || moveTimer <= 0f)
                {
                    TryStep(dir);
                    moveTimer = justPressed ? stepTime * 1.8f : stepTime;
                }
                return;
            }

            if (path.Count > 0 && moveTimer <= 0f)
            {
                var next = path.Dequeue();
                MoveTo(next);
                moveTimer = stepTime * 0.6f;
            }
        }

        private static int KeyDirection(out bool justPressed)
        {
            justPressed = false;
            var kb = Keyboard.current;
            if (kb == null) return -1;
            if (kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame) { justPressed = true; return N; }
            if (kb.rightArrowKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame) { justPressed = true; return E; }
            if (kb.downArrowKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame) { justPressed = true; return S; }
            if (kb.leftArrowKey.wasPressedThisFrame || kb.aKey.wasPressedThisFrame) { justPressed = true; return W; }
            if (kb.upArrowKey.isPressed || kb.wKey.isPressed) return N;
            if (kb.rightArrowKey.isPressed || kb.dKey.isPressed) return E;
            if (kb.downArrowKey.isPressed || kb.sKey.isPressed) return S;
            if (kb.leftArrowKey.isPressed || kb.aKey.isPressed) return W;
            return -1;
        }

        /// <summary>Intenta avanzar una casilla en la dirección dada (N=0, E=1, S=2, W=3).</summary>
        public bool TryStep(int dir)
        {
            if (walls == null || walls[pos.x, pos.y, dir]) return false;
            var next = pos + Dir[dir];
            if (!Inside(next)) return false;
            MoveTo(next);
            return true;
        }

        private void MoveTo(Vector2Int next)
        {
            pos = next;
            token.anchoredPosition = CellCenter(pos);
            for (int i = 0; i < exits.Length; i++)
            {
                if (!exitMarkers[i].gameObject.activeSelf || pos != exits[i]) continue;
                finished = true;
                path.Clear();
                Choose(i);
                return;
            }
        }

        private void OnBoardClicked(Vector2 local)
        {
            if (!Active || finished) return;
            int x = Mathf.FloorToInt((local.x + cols * cell * 0.5f) / cell);
            int y = Mathf.FloorToInt((rows * cell * 0.5f - local.y) / cell);
            var target = new Vector2Int(x, y);
            if (!Inside(target)) return;
            FindPath(pos, target);
        }

        /// <summary>Camino más corto (búsqueda en anchura) entre dos casillas.</summary>
        private void FindPath(Vector2Int from, Vector2Int to)
        {
            path.Clear();
            var prev = new Dictionary<Vector2Int, Vector2Int>();
            var q = new Queue<Vector2Int>();
            q.Enqueue(from);
            prev[from] = from;
            while (q.Count > 0)
            {
                var c = q.Dequeue();
                if (c == to) break;
                for (int d = 0; d < 4; d++)
                {
                    if (walls[c.x, c.y, d]) continue;
                    var nb = c + Dir[d];
                    if (!Inside(nb) || prev.ContainsKey(nb)) continue;
                    if (nb != to && System.Array.IndexOf(exits, nb) >= 0) continue; // no cruzar otras salidas
                    prev[nb] = c;
                    q.Enqueue(nb);
                }
            }
            if (!prev.ContainsKey(to)) return;
            var steps = new List<Vector2Int>();
            for (var c = to; c != from; c = prev[c]) steps.Add(c);
            steps.Reverse();
            foreach (var s in steps) path.Enqueue(s);
            moveTimer = 0f;
        }
    }
}
