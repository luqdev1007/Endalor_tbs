using System;
using Endalor.Core.Map;
using UnityEngine;

namespace _Project.Develop.Runtime.App.WorldMap
{
    /// <summary>
    /// Настройки вида стратегической карты: откуда читать карту, материалы, цвета и высоты боксов.
    /// Только вид: игровые числа (стоимости, очки хода) живут в данных Core.
    /// </summary>
    [CreateAssetMenu(fileName = "WorldMapViewConfig", menuName = "Configs/WorldMapViewConfig")]
    public sealed class WorldMapViewConfig : ScriptableObject
    {
        [Header("Данные")]
        [Tooltip("Путь к TextAsset карты внутри Resources, без расширения")]
        [SerializeField] private string _mapResourcePath = "Data/Maps/test_map_72";

        [Header("Местность")]
        [Tooltip("Материал URP/Lit; цвет каждого типа задаётся через MaterialPropertyBlock")]
        [SerializeField] private Material _tileMaterial;
        [SerializeField] private float _tileBottom = -0.4f;
        [SerializeField] private TerrainLook[] _terrain =
        {
            new TerrainLook(TerrainType.Grass, new Color(0.56f, 0.58f, 0.55f), 0f),
            new TerrainLook(TerrainType.Road, new Color(0.80f, 0.78f, 0.72f), 0.03f),
            new TerrainLook(TerrainType.Rough, new Color(0.42f, 0.45f, 0.38f), -0.03f),
            new TerrainLook(TerrainType.Forest, new Color(0.26f, 0.32f, 0.26f), 0.9f),
            new TerrainLook(TerrainType.Water, new Color(0.28f, 0.38f, 0.58f), -0.2f),
            new TerrainLook(TerrainType.Rock, new Color(0.36f, 0.36f, 0.38f), 1.4f),
        };

        public string MapResourcePath => _mapResourcePath;

        public Material TileMaterial => _tileMaterial;

        public float TileBottom => _tileBottom;

        public TerrainLook GetLook(TerrainType terrain)
        {
            foreach (TerrainLook look in _terrain)
                if (look.Terrain == terrain)
                    return look;

            throw new InvalidOperationException($"{name}: нет настроек вида для местности {terrain}.");
        }
    }

    [Serializable]
    public struct TerrainLook
    {
        public TerrainType Terrain;
        public Color Color;
        [Tooltip("Высота верхней грани бокса")]
        public float Height;

        public TerrainLook(TerrainType terrain, Color color, float height)
        {
            Terrain = terrain;
            Color = color;
            Height = height;
        }
    }
}
