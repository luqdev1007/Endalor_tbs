using System;
using Endalor.Core.Map;
using UnityEngine;

namespace _Project.Develop.Runtime.App.WorldMap.Landscape
{
    /// <summary>
    /// Высоты рельефа, выведенные из сетки карты: базовая высота типа клетки, сглаженная гауссом между клетками,
    /// плюс шум на скалах. Считается один раз (4 отсчёта на клетку), дальше — билинейная выборка.
    /// Только вид: правила проходимости по-прежнему в Core.
    /// </summary>
    public sealed class MapHeightField
    {
        public const int SamplesPerCell = 4;
        private const int KernelRadius = 2;

        private readonly MapDefinition _map;
        private readonly LandscapeSettings _settings;
        private readonly int _columns;
        private readonly int _rows;
        private readonly float[] _heights;

        public MapHeightField(MapDefinition map, WorldMapViewConfig config)
        {
            _map = map;
            _settings = config.Landscape;
            _columns = map.Width * SamplesPerCell + 1;
            _rows = map.Height * SamplesPerCell + 1;
            _heights = new float[_columns * _rows];

            for (int row = 0; row < _rows; row++)
                for (int column = 0; column < _columns; column++)
                    _heights[row * _columns + column] = Compute((float)column / SamplesPerCell, (float)row / SamplesPerCell);
        }

        public float WaterLevel => _settings.WaterLevel;

        /// <summary>Высота рельефа в мировой точке (x, z).</summary>
        public float Sample(float worldX, float worldZ)
        {
            float u = Mathf.Clamp(worldX * SamplesPerCell, 0f, _columns - 1.001f);
            float v = Mathf.Clamp(worldZ * SamplesPerCell, 0f, _rows - 1.001f);
            int c = (int)u, r = (int)v;
            float fu = u - c, fv = v - r;
            int i = r * _columns + c;

            float bottom = Mathf.Lerp(_heights[i], _heights[i + 1], fu);
            float top = Mathf.Lerp(_heights[i + _columns], _heights[i + _columns + 1], fu);
            return Mathf.Lerp(bottom, top, fv);
        }

        /// <summary>Где стоит герой/объект: рельеф, но не ниже поверхности воды (брод, мост).</summary>
        public float StandHeight(Vector3 cellCenter) =>
            Mathf.Max(Sample(cellCenter.x, cellCenter.z), _settings.WaterLevel + 0.06f);

        /// <summary>Веса типов местности в точке (для текстур). weights — по индексу TerrainType, сумма 1.</summary>
        public void SampleTerrainWeights(float worldX, float worldZ, float[] weights)
        {
            Array.Clear(weights, 0, weights.Length);
            float sigma = Mathf.Max(0.05f, _settings.TextureSmoothing);
            float total = 0f;

            ForEachNearbyCell(worldX, worldZ, sigma, (terrain, weight) =>
            {
                weights[(int)terrain] += weight;
                total += weight;
            });

            for (int i = 0; i < weights.Length; i++)
                weights[i] /= total;
        }

        private float Compute(float worldX, float worldZ)
        {
            float sigma = Mathf.Max(0.05f, _settings.HeightSmoothing);
            float sum = 0f, total = 0f, rock = 0f;

            ForEachNearbyCell(worldX, worldZ, sigma, (terrain, weight) =>
            {
                sum += weight * _settings.GetLayer(terrain).Height;
                total += weight;

                if (terrain == TerrainType.Rock)
                    rock += weight;
            });

            float height = sum / total;
            float rockShare = rock / total;
            float relief = Mathf.PerlinNoise(worldX * 0.23f + 11.3f, worldZ * 0.23f + 5.7f)
                           + 0.4f * Mathf.PerlinNoise(worldX * 0.8f + 3.1f, worldZ * 0.8f + 9.2f);
            float ground = Mathf.PerlinNoise(worldX * 0.5f + 21.7f, worldZ * 0.5f + 1.9f) - 0.5f;

            return height + rockShare * rockShare * _settings.RockRelief * relief + ground * _settings.GroundNoise;
        }

        // Клетки в радиусе ядра вокруг точки; за краем карты — ближайшая крайняя клетка.
        private void ForEachNearbyCell(float worldX, float worldZ, float sigma, Action<TerrainType, float> visit)
        {
            int centerColumn = Mathf.FloorToInt(worldX);
            int centerWorldRow = Mathf.FloorToInt(worldZ);
            float twoSigmaSquared = 2f * sigma * sigma;

            for (int dz = -KernelRadius; dz <= KernelRadius; dz++)
            {
                for (int dx = -KernelRadius; dx <= KernelRadius; dx++)
                {
                    int column = centerColumn + dx;
                    int worldRow = centerWorldRow + dz;
                    float cx = column + 0.5f - worldX;
                    float cz = worldRow + 0.5f - worldZ;
                    float weight = Mathf.Exp(-(cx * cx + cz * cz) / twoSigmaSquared);

                    int x = Mathf.Clamp(column, 0, _map.Width - 1);
                    int y = Mathf.Clamp(_map.Height - 1 - worldRow, 0, _map.Height - 1);
                    visit(_map.GetTerrain(new GridPos(x, y)), weight);
                }
            }
        }
    }
}
