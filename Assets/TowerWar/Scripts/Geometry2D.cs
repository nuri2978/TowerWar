using UnityEngine;

namespace TowerWar
{
    public static class Geometry2D
    {
        /// <summary>AB ve CD dogru parcalari kesisiyor mu?</summary>
        public static bool SegmentsIntersect(Vector2 a, Vector2 b, Vector2 c, Vector2 d)
        {
            Vector2 r = b - a;
            Vector2 s = d - c;
            float denominator = Cross(r, s);
            if (Mathf.Abs(denominator) < 1e-6f) return false; // paralel

            float t = Cross(c - a, s) / denominator;
            float u = Cross(c - a, r) / denominator;
            return t >= 0f && t <= 1f && u >= 0f && u <= 1f;
        }

        public static float DistanceToSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float lengthSq = ab.sqrMagnitude;
            float t = lengthSq < 1e-6f ? 0f : Mathf.Clamp01(Vector2.Dot(p - a, ab) / lengthSq);
            return Vector2.Distance(p, a + ab * t);
        }

        private static float Cross(Vector2 a, Vector2 b) { return a.x * b.y - a.y * b.x; }
    }
}
