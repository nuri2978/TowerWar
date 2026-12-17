using UnityEngine;

namespace TowerWar
{
    /// <summary>Hat boyunca yuruyen tek asker. Hareketi ve carpismayi UnitPool yurutur.</summary>
    [RequireComponent(typeof(SpriteRenderer), typeof(Animator))]
    public class Unit : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private Animator animator;

        private Vector2 origin;
        private Vector2 direction;
        private Vector2 sideOffset;

        public Team Team { get; private set; }
        public Tower Target { get; private set; }
        /// <summary>Kaynak kulenin merkezinden itibaren alinan yol.</summary>
        public float Distance { get; private set; }
        public float PathLength { get; private set; }
        public bool HasArrived { get { return Distance >= PathLength - Tower.BaseRadius; } }

        public void Launch(Team team, Tower source, Tower target, float lateralOffset)
        {
            Team = team;
            Target = target;
            origin = source.Position;
            Vector2 path = target.Position - origin;
            PathLength = path.magnitude;
            direction = path / PathLength;
            sideOffset = new Vector2(-direction.y, direction.x) * lateralOffset;
            Distance = Tower.BaseRadius;

            spriteRenderer.flipX = direction.x < 0f; // gorseller saga bakiyor
            animator.Play(0, 0, Random.value);       // herkes ayni adimi atmasin
            UpdatePosition();
        }

        public void Advance(float step)
        {
            Distance += step;
            UpdatePosition();
        }

        private void UpdatePosition()
        {
            Vector2 p = origin + direction * Distance + sideOffset;
            transform.position = new Vector3(p.x, p.y, 0f);
            spriteRenderer.sortingOrder = SortingOrders.FromY(p.y);
        }
    }
}
