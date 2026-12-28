using UnityEngine;
using static UnityEngine.Mathf;
using static SporeSlop.NetworkPlay.IslandBrook;

namespace SporeSlop.NetworkPlay
{
    // World sections of the approach. Bake the same profile into both ground
    // meshes and the thin clay skin. No runtime forces steer things to water.
    public static class ClearingSlope
    {
        public const float Start = 3.75f, Join = 8.5f, End = 9.75f;

        // West and east clay edges every half metre. Skirt the ringing plate,
        // flare out below it and narrow again at the head of the brook.
        static readonly Vector2[] Banks =
        {
            new(-3.23f,-2.62f), new(-4.09f,-3.16f), new(-4.85f,-3.91f),
            new(-5.32f,-4.29f), new(-5.68f,-4.23f), new(-5.62f,-3.89f),
            new(-5.68f,-3.27f), new(-5.61f,-3.32f), new(-5.76f,-3.55f),
            new(-5.85f,-3.79f), new(-5.69f,-3.98f), new(-5.62f,-4.24f),
            new(-5.48f,-4.90f)
        };

        public static Vector2 Section(float z)
        {
            float t = Clamp(z - Start, 0, End - Start) * 2f;
            int k = Min((int)t, Banks.Length - 2);
            return Vector2.Lerp(Banks[k], Banks[k + 1], t - k);
        }

        // A low crest and two rounded shoulders. Keep the centre at or
        // above the original sand seam, then cut through the old uphill lip.
        public static float Height(float x, float z) =>
            Height(x, z, z > 9.5f ? Bed(x, z) : 0f);

        public static float Height(float x, float z, float original)
        {
            if (z <= 4.25f || z >= 10.5f || x <= -7 || x >= -1.5f) return original;
            // A falling nut lands further up the west side than a thrown
            // cone. Raise that shoulder earlier, keeping the plate flat.
            float west = Blend(-3.97f, -4.92f, x);
            float rise = Lerp(Blend(5.85f, 6.95f, z), Blend(4.25f, 5.32f, z), west);
            float centre = Lerp(-4.63f, -5.17f, Blend(6.7f, 9.9f, z));
            float d = Abs(x - centre);
            // The western rock line is fixed. Taper once across its whole
            // shoulder so even the outside face stays below the walking limit.
            float across = x < centre ? Blend(-7f, -5.85f, x) : Blend(2.18f, 1.28f, d);
            float lip = .175f * Blend(.33f, 1.48f, d);
            float slope = .032f + .134f * (Join - z);
            float bed = Max(-.101f, slope) + lip;
            if (z > 9.5f) bed = Min(bed, original + lip);
            return Lerp(original, bed, across * rise * Blend(10.5f, 9.5f, z));
        }
    }
}
