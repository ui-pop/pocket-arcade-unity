using UnityEngine;

namespace PocketArcade.Games.Suika
{
    public struct FruitTierDef
    {
        public string Name;
        public float Radius;
        public Color Color;
        public Color AccentColor;
        public int MergeScore;
        public float Mass;

        public FruitTierDef(string name, float radius, Color color, Color accentColor, int mergeScore, float mass)
        {
            Name = name;
            Radius = radius;
            Color = color;
            AccentColor = accentColor;
            MergeScore = mergeScore;
            Mass = mass;
        }
    }

    public static class SuikaConfig
    {
        public static readonly FruitTierDef[] Tiers =
        {
            new FruitTierDef("さくらんぼ", 0.30f, new Color(0.90f, 0.14f, 0.22f), new Color(0.25f, 0.65f, 0.20f), 2, 0.6f),
            new FruitTierDef("いちご",     0.40f, new Color(0.98f, 0.30f, 0.38f), new Color(0.22f, 0.72f, 0.28f), 4, 0.8f),
            new FruitTierDef("ぶどう",     0.52f, new Color(0.56f, 0.24f, 0.82f), new Color(0.32f, 0.62f, 0.24f), 8, 1.0f),
            new FruitTierDef("デコポン",   0.64f, new Color(1.00f, 0.66f, 0.12f), new Color(0.26f, 0.64f, 0.18f), 16, 1.3f),
            new FruitTierDef("かき",       0.78f, new Color(0.96f, 0.44f, 0.12f), new Color(0.36f, 0.52f, 0.16f), 32, 1.7f),
            new FruitTierDef("りんご",     0.92f, new Color(0.84f, 0.14f, 0.16f), new Color(0.42f, 0.26f, 0.12f), 64, 2.2f),
            new FruitTierDef("なし",       1.06f, new Color(0.92f, 0.88f, 0.36f), new Color(0.46f, 0.32f, 0.16f), 128, 2.8f),
            new FruitTierDef("もも",       1.22f, new Color(1.00f, 0.68f, 0.76f), new Color(0.30f, 0.70f, 0.26f), 256, 3.5f),
            new FruitTierDef("パイン",     1.38f, new Color(0.98f, 0.82f, 0.14f), new Color(0.20f, 0.66f, 0.22f), 512, 4.4f),
            new FruitTierDef("メロン",     1.56f, new Color(0.56f, 0.88f, 0.36f), new Color(0.32f, 0.56f, 0.20f), 1024, 5.5f),
            new FruitTierDef("スイカ",     1.78f, new Color(0.14f, 0.56f, 0.22f), new Color(0.08f, 0.32f, 0.12f), 2048, 7.0f)
        };

        public const int MaxDroppableTier = 4; // Cherry through Persimmon
    }
}
