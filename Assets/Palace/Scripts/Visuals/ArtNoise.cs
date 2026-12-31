using UnityEngine;

namespace Palace
{
    // Speckle, grain and cloud for the pictures drawn in code. The same place always gives the same number, from 0 to 1.
    public static class ArtNoise
    {
        public static float Hash(int x, int y)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263);
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                return (h & 0xFFFFFF) / 16777216f;
            }
        }

        public static float Noise(Vector2 p)
        {
            int ix = Mathf.FloorToInt(p.x), iy = Mathf.FloorToInt(p.y);
            float fx = p.x - ix, fy = p.y - iy;
            fx = fx * fx * (3f - 2f * fx);
            fy = fy * fy * (3f - 2f * fy);
            float a = Hash(ix, iy), b = Hash(ix + 1, iy), c = Hash(ix, iy + 1), d = Hash(ix + 1, iy + 1);
            return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
        }

        // Three sizes of noise laid over each other, for clouds.
        public static float Cloud(Vector2 p) => Noise(p) * 0.55f + Noise(p * 2.1f + new Vector2(3.1f, 7.7f)) * 0.3f + Noise(p * 4.3f + new Vector2(11.2f, 2.3f)) * 0.15f;
    }
}
