using UnityEngine;

namespace RobotSurvivor.Prototype
{
    internal static class FinalArenaRelief
    {
        public const int Width = 120;
        private const float SummitHeight = 6.5f;

        public static Vector3 Summit(int quadrant) =>
            new Vector3((quadrant & 1) == 0 ? -27 : 27, SummitHeight, quadrant < 2 ? -27 : 27);

        public static Vector3 ScrapCenter(int side)
        {
            Vector3 axis = side < 2 ? Vector3.forward : Vector3.right;
            return axis * (side % 2 == 0 ? 48 : -48);
        }

        public static float Height(float x, float z)
        {
            float height = ScrapHeight(x, z);
            for (int quadrant = 0; quadrant < 4; quadrant++)
            {
                Vector3 center = Summit(quadrant);
                float distance = Vector2.Distance(new Vector2(x, z), new Vector2(center.x, center.z));
                float slope = Mathf.InverseLerp(11, 25, distance);
                height = Mathf.Max(height, SummitHeight * (1 - Mathf.SmoothStep(0, 1, slope)));
            }
            return height;
        }

        public static float ScrapHeight(float x, float z)
        {
            float height = 0;
            for (int side = 0; side < 4; side++)
            {
                Vector3 center = ScrapCenter(side);
                float across = side < 2 ? (z - center.z) / 13 : (x - center.x) / 13;
                float along = side < 2 ? x : z;
                float primary = ScrapLobe(across, (along + 4) / 18) * 5.8f;
                float shoulder = ScrapLobe(across + .13f, (along - 10) / 12) * 3.7f;
                height = Mathf.Max(height, Mathf.Max(primary, shoulder));
            }
            return height;
        }

        private static float ScrapLobe(float across, float along) =>
            1 - Mathf.SmoothStep(0, 1, Mathf.Clamp01(Mathf.Sqrt(across * across + along * along)));
    }
}
