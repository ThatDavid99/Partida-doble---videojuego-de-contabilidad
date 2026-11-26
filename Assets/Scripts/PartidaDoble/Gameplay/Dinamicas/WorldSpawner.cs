using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace PartidaDoble
{
    /// <summary>Busca puntos libres sobre tierra firme para colocar objetos de las dinámicas.</summary>
    public static class WorldSpawner
    {
        private static Tilemap ground;
        private static readonly Collider2D[] hits = new Collider2D[8];

        private static Tilemap Ground
        {
            get
            {
                if (ground == null)
                    ground = Object.FindObjectsByType<Tilemap>().FirstOrDefault(t => t.name == "Ground");
                return ground;
            }
        }

        public static bool IsFree(Vector2 p, float radius = 0.45f)
        {
            var g = Ground;
            if (g != null && !g.HasTile(g.WorldToCell(p))) return false;

            var filter = new ContactFilter2D { useTriggers = false };
            filter.NoFilter();
            filter.useTriggers = false;
            int n = Physics2D.OverlapCircle(p, radius, filter, hits);
            for (int i = 0; i < n; i++)
            {
                var c = hits[i];
                if (c == null || c.isTrigger) continue;
                if (c.CompareTag("Player")) continue;
                return false;
            }
            return true;
        }

        /// <summary>Punto libre entre minRadius y maxRadius del centro, lejos de los puntos indicados.</summary>
        public static bool TryFindPoint(Vector2 center, float minRadius, float maxRadius, IList<Vector2> avoid, float minSeparation, out Vector2 point)
        {
            for (int attempt = 0; attempt < 120; attempt++)
            {
                float r = Random.Range(minRadius, maxRadius);
                Vector2 p = center + Random.insideUnitCircle.normalized * r;
                if (!IsFree(p)) continue;
                if (avoid != null && avoid.Any(a => Vector2.Distance(a, p) < minSeparation)) continue;
                point = p;
                return true;
            }
            point = center;
            return false;
        }
    }
}
