using UnityEngine;

namespace MetalSlugX.Weapons
{
    public static class SpreadPattern
    {
        /// <summary>Fills results with `count` directions; returns the number written.</summary>
        public static int Fill(Vector2 baseDir, int count, float spreadDeg, SpreadMode mode, System.Random rng, Vector2[] results)
        {
            int n = Mathf.Min(count, results.Length);
            for (int i = 0; i < n; i++)
            {
                float angle = 0f;
                switch (mode)
                {
                    case SpreadMode.Fan:
                        angle = n <= 1 ? 0f : -spreadDeg + i * (2f * spreadDeg / (n - 1));
                        break;
                    case SpreadMode.Random:
                        angle = (float)(rng.NextDouble() * 2.0 - 1.0) * spreadDeg;
                        break;
                }
                results[i] = Rotate(baseDir, angle);
            }
            return n;
        }

        private static Vector2 Rotate(Vector2 v, float degrees)
        {
            if (degrees == 0f) return v;
            float r = degrees * Mathf.Deg2Rad;
            float c = Mathf.Cos(r), s = Mathf.Sin(r);
            return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c);
        }
    }
}
