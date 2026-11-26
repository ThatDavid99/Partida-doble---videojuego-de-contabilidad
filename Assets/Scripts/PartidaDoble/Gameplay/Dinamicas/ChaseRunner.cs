using UnityEngine;

namespace PartidaDoble
{
    /// <summary>Pollo de la dinámica de persecución: deambula y huye del personaje cuando se acerca.</summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class ChaseRunner : MonoBehaviour
    {
        private const float WanderSpeed = 1.4f;
        private const float FleeSpeed = 3.6f;   // el personaje camina a 5: se le puede alcanzar
        private const float FleeDistance = 2.6f;

        private static readonly int IsRunning = Animator.StringToHash("IsRunning");
        private static readonly int IsRunningRight = Animator.StringToHash("IsRunningRight");

        public int Index { get; private set; }

        /// <summary>Mientras es true, el pollo lo mueve una animación (p. ej. la salida del cofre) y no su propia lógica.</summary>
        public bool Scripted { get; set; }

        private Rigidbody2D rb;
        private Animator anim;
        private Transform player;
        private Vector2 home;
        private float radius;
        private Vector2 target;
        private float retargetTimer;
        private float stuckTimer;
        private float scaredTimer;
        private bool hold;

        public void Setup(int index, Vector2 home, float radius, Transform player)
        {
            Index = index;
            this.home = home;
            this.radius = radius;
            this.player = player;
            rb = GetComponent<Rigidbody2D>();
            anim = GetComponent<Animator>();
            NewTarget();
        }

        public void Hold(bool value)
        {
            hold = value;
            if (hold && rb != null) rb.linearVelocity = Vector2.zero;
        }

        /// <summary>Tras dejarlo ir, huye un momento a toda velocidad.</summary>
        public void Scare() => scaredTimer = 1.2f;

        private void NewTarget()
        {
            for (int i = 0; i < 15; i++)
            {
                Vector2 p = home + Random.insideUnitCircle * radius;
                if (WorldSpawner.IsFree(p, 0.3f)) { target = p; break; }
            }
            retargetTimer = Random.Range(1.5f, 3.5f);
        }

        private void FixedUpdate()
        {
            if (rb == null || Scripted) return;
            var gm = GameManager.Instance;
            bool active = !hold && gm != null && gm.Current is DynamicState;

            if (!active)
            {
                rb.linearVelocity = Vector2.zero;
                Animate(Vector2.zero);
                return;
            }

            Vector2 pos = rb.position;
            Vector2 velocity;
            scaredTimer -= Time.fixedDeltaTime;

            bool flee = player != null && (Vector2.Distance(pos, player.position) < FleeDistance || scaredTimer > 0f);
            if (flee && player != null)
            {
                Vector2 away = (pos - (Vector2)player.position).normalized;
                // Si se aleja demasiado de su zona, huye en diagonal hacia ella.
                if (Vector2.Distance(pos, home) > radius) away = (away + (home - pos).normalized).normalized;
                velocity = FreeDirection(pos, away) * FleeSpeed;
            }
            else
            {
                retargetTimer -= Time.fixedDeltaTime;
                if (retargetTimer <= 0f || Vector2.Distance(pos, target) < 0.3f) NewTarget();
                Vector2 dir = (target - pos);
                velocity = dir.sqrMagnitude > 0.01f ? dir.normalized * WanderSpeed : Vector2.zero;
            }

            rb.linearVelocity = velocity;

            // Si choca contra algo y no avanza, busca otro destino.
            if (velocity.sqrMagnitude > 0.1f && rb.linearVelocity.magnitude < 0.2f) stuckTimer += Time.fixedDeltaTime;
            else stuckTimer = 0f;
            if (stuckTimer > 0.5f) { NewTarget(); stuckTimer = 0f; }

            Animate(velocity);
        }

        /// <summary>Dirección libre más parecida a la deseada (evita meterse al agua o contra obstáculos).</summary>
        private static Vector2 FreeDirection(Vector2 pos, Vector2 desired)
        {
            float[] angles = { 0f, 35f, -35f, 70f, -70f, 110f, -110f };
            foreach (var a in angles)
            {
                Vector2 d = Quaternion.Euler(0, 0, a) * desired;
                if (WorldSpawner.IsFree(pos + d * 0.8f, 0.25f)) return d;
            }
            return Vector2.zero;
        }

        public void Animate(Vector2 v)
        {
            if (anim == null || anim.runtimeAnimatorController == null) return;
            bool running = v.sqrMagnitude > 0.05f;
            anim.SetBool(IsRunning, running);
            if (running) anim.SetBool(IsRunningRight, v.x > 0f);
        }
    }
}
