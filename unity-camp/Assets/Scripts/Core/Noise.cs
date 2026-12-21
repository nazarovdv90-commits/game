using UnityEngine;

namespace DalnyRubezh
{
    public static class Noise
    {
        static float Hash(int x, int y, int s)
        {
            unchecked
            {
                int h = x * 374761393 + y * 668265263 + s * 362437;
                h = (h ^ (h >> 13)) * 1274126177;
                h ^= h >> 16;
                return (h & 0x7fffffff) / (float)0x7fffffff;
            }
        }

        static float Smooth(float t) { return t * t * (3f - 2f * t); }

        public static float Value(float x, float y, int s)
        {
            int xi = Mathf.FloorToInt(x), yi = Mathf.FloorToInt(y);
            float tx = Smooth(x - xi), ty = Smooth(y - yi);
            float a = Hash(xi, yi, s), b = Hash(xi + 1, yi, s), c = Hash(xi, yi + 1, s), d = Hash(xi + 1, yi + 1, s);
            return Mathf.Lerp(Mathf.Lerp(a, b, tx), Mathf.Lerp(c, d, tx), ty);
        }

        public static float Fbm(float x, float y, int s, int octaves)
        {
            float amp = 1f, freq = 1f, sum = 0f, norm = 0f;
            for (int i = 0; i < octaves; i++)
            {
                sum += Value(x * freq, y * freq, s + i * 101) * amp;
                norm += amp; amp *= 0.5f; freq *= 2f;
            }
            return sum / norm;
        }
    }
}
