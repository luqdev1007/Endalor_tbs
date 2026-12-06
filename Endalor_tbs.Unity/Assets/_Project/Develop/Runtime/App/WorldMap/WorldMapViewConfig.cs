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

        [Header("Туман")]
        [SerializeField] private Color _fogColor = new Color(0.07f, 0.07f, 0.09f);
        [Tooltip("Высота верха тумана. Под туманом местность не рисуется, поэтому туман низкий и не заслоняет открытое")]
        [SerializeField] private float _fogHeight = 0.06f;

        [Header("Герой и маршрут")]
        [SerializeField] private Color _heroColor = new Color(0.85f, 0.22f, 0.16f);
        [Tooltip("Время анимации шага по прямой, с (по диагонали ×1.41)")]
        [SerializeField] private float _heroStepSeconds = 0.18f;
        [SerializeField] private Color _routeTodayColor = new Color(0.35f, 0.85f, 0.40f);
        [SerializeField] private Color _routeLaterColor = new Color(0.95f, 0.62f, 0.18f);

        [Header("Объекты")]
        [SerializeField] private Color _goldColor = new Color(0.96f, 0.80f, 0.22f);

        [Header("Камера и мышь")]
        [SerializeField] private StrategyCameraSettings _camera = new StrategyCameraSettings();

        public string MapResourcePath => _mapResourcePath;

        public StrategyCameraSettings Camera => _camera;

        public Color FogColor => _fogColor;

        public float FogHeight => _fogHeight;

        public Color HeroColor => _heroColor;

        public float HeroStepSeconds => _heroStepSeconds;

        public Color RouteTodayColor => _routeTodayColor;

        public Color RouteLaterColor => _routeLaterColor;

        public Color GoldColor => _goldColor;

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
    public sealed class StrategyCameraSettings
    {
        [Tooltip("Наклон камеры к горизонту при старте и после сброса, градусы")]
        public float Pitch = 50f;
        [Tooltip("Наименьший наклон (ближе к горизонту), градусы")]
        public float MinPitch = 30f;
        [Tooltip("Наибольший наклон (ближе к виду сверху), градусы")]
        public float MaxPitch = 75f;
        public float FieldOfView = 40f;
        public float StartDistance = 30f;
        public float MinDistance = 12f;
        public float MaxDistance = 60f;
        [Tooltip("Доля текущей дистанции на одно деление колеса")]
        public float ZoomStep = 0.12f;
        [Tooltip("Время сглаживания движения и зума, с")]
        public float SmoothTime = 0.12f;
        [Tooltip("Время сглаживания при следовании за героем, с")]
        public float FollowSmoothTime = 0.3f;
        [Tooltip("Время сглаживания поворота и наклона, с")]
        public float RotationSmoothTime = 0.08f;
        [Tooltip("Градусы поворота на пиксель при зажатой средней кнопке (по горизонтали)")]
        public float RotateDegreesPerPixel = 0.25f;
        [Tooltip("Градусы наклона на пиксель при зажатой средней кнопке (по вертикали)")]
        public float PitchDegreesPerPixel = 0.2f;
        [Tooltip("Выкл: мышь вверх — к горизонту. Вкл: мышь вверх — к виду сверху")]
        public bool InvertPitch;
        [Tooltip("Ширина зоны у края экрана для сдвига, пиксели")]
        public float EdgeZonePixels = 12f;
        [Tooltip("Скорость сдвига у края и с клавиатуры: доля дистанции в секунду")]
        public float PanSpeed = 1.1f;
        [Tooltip("Скорость поворота Q/E, градусы в секунду")]
        public float KeyboardRotateSpeed = 90f;
        [Tooltip("Скорость наклона R/F, градусы в секунду")]
        public float KeyboardPitchSpeed = 60f;
        [Tooltip("Смещение мыши с зажатой ЛКМ/СКМ, после которого это перетаскивание, а не клик")]
        public float DragThresholdPixels = 8f;
        [Tooltip("Сдвиг у края экрана (в редакторе удобно выключать)")]
        public bool EdgePanEnabled = true;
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
