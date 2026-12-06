namespace Endalor.Core.Map
{
    /// <summary>Числовые параметры карты из заголовка файла.</summary>
    public sealed class MapSettings
    {
        public MapSettings(int heroMovePoints, int heroSightRadius, int goldPileAmount)
        {
            HeroMovePoints = heroMovePoints;
            HeroSightRadius = heroSightRadius;
            GoldPileAmount = goldPileAmount;
        }

        /// <summary>Запас очков хода героя на день.</summary>
        public int HeroMovePoints { get; }

        /// <summary>Радиус обзора героя в клетках (круг).</summary>
        public int HeroSightRadius { get; }

        /// <summary>Золото в одной кучке.</summary>
        public int GoldPileAmount { get; }
    }
}
