using UnityEngine;

namespace TowerWar
{
    /// <summary>
    /// Iki kule arasindaki tek yonlu hat. Ok deseni FlowLine shader'inda UV kaydirilarak akar;
    /// akis her zaman From -> To yonundedir.
    /// </summary>
    [RequireComponent(typeof(LineRenderer))]
    public class ConnectionLine : MonoBehaviour
    {
        private static readonly int RepeatId = Shader.PropertyToID("_Repeat");

        [SerializeField] private LineRenderer lineRenderer;
        [SerializeField, Tooltip("Dunya birimi basina ok sayisi")] private float arrowsPerUnit = 1.8f;

        private MaterialPropertyBlock block;
        private float createdAt;

        public Tower From { get; private set; }
        public Tower To { get; private set; }
        public Team Team { get { return From.Team; } }
        public float Age { get { return Time.time - createdAt; } }

        /// <summary>Ekranda cizilen parcanin uclari (kesme testi de bunu kullanir).</summary>
        public Vector2 Start { get; private set; }
        public Vector2 End { get; private set; }

        public void Initialize(Tower from, Tower to, Color color)
        {
            From = from;
            To = to;
            createdAt = Time.time;
            lineRenderer.positionCount = 2;
            lineRenderer.sortingOrder = SortingOrders.Line;
            lineRenderer.startColor = color;
            lineRenderer.endColor = color;
            SetContested(false);
        }

        /// <summary>Karsidan dusman hatti geliyorsa her taraf yalnizca kendi yarisini cizer.</summary>
        public void SetContested(bool contested)
        {
            Vector2 a = From.Position;
            Vector2 b = To.Position;
            Vector2 direction = (b - a).normalized;
            Start = a + direction * Tower.BaseRadius;
            End = contested ? (a + b) * 0.5f : b - direction * Tower.BaseRadius;
            Apply(lineRenderer, ref block, Start, End, arrowsPerUnit);
        }

        /// <summary>Onizleme cizgisi de ayni deseni kullansin diye ortak.</summary>
        public static void Apply(LineRenderer renderer, ref MaterialPropertyBlock block,
                                 Vector2 start, Vector2 end, float arrowsPerUnit)
        {
            renderer.SetPosition(0, new Vector3(start.x, start.y, 0f));
            renderer.SetPosition(1, new Vector3(end.x, end.y, 0f));
            if (block == null) block = new MaterialPropertyBlock();
            renderer.GetPropertyBlock(block);
            block.SetFloat(RepeatId, Mathf.Max(0.5f, Vector2.Distance(start, end) * arrowsPerUnit));
            renderer.SetPropertyBlock(block);
        }
    }
}
