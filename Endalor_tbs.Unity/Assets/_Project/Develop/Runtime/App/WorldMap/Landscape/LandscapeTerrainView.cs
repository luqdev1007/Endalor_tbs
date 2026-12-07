using System;
using _Project.Develop.Runtime.App.Common;
using Endalor.Core.Map;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace _Project.Develop.Runtime.App.WorldMap.Landscape
{
    /// <summary>
    /// Unity Terrain, сгенерированный из сетки при запуске сцены: высоты — из MapHeightField, текстуры — по типам клеток
    /// с мягкими переходами. Плюс плоскость воды. Террейн создаётся кодом — сетка остаётся единственным источником правды.
    /// </summary>
    public sealed class LandscapeTerrainView : IDisposable
    {
        private const int HeightmapResolution = 257;
        private const int AlphamapResolution = 512;

        private readonly MapDefinition _map;
        private readonly MapHeightField _heights;
        private readonly SceneViewRoot _viewRoot;
        private readonly LandscapeSettings _settings;

        private TerrainData _data;
        private TerrainLayer[] _layers;
        private Mesh _waterMesh;

        public LandscapeTerrainView(MapDefinition map, MapHeightField heights, SceneViewRoot viewRoot, WorldMapViewConfig config)
        {
            _map = map;
            _heights = heights;
            _viewRoot = viewRoot;
            _settings = config.Landscape;
        }

        public void Build()
        {
            Transform root = _viewRoot.CreateChild("Landscape");
            BuildTerrain(root);
            BuildWater(root);
        }

        public void Dispose()
        {
            if (_layers != null)
                foreach (TerrainLayer layer in _layers)
                    Object.Destroy(layer);

            if (_data != null)
                Object.Destroy(_data);

            if (_waterMesh != null)
                Object.Destroy(_waterMesh);
        }

        private void BuildTerrain(Transform root)
        {
            float min = _settings.MinHeight;
            float range = _settings.MaxHeight - _settings.MinHeight;

            _data = new TerrainData { name = "WorldMapTerrain", heightmapResolution = HeightmapResolution };
            _data.size = new Vector3(_map.Width, range, _map.Height);

            var heights = new float[HeightmapResolution, HeightmapResolution];

            for (int z = 0; z < HeightmapResolution; z++)
            {
                for (int x = 0; x < HeightmapResolution; x++)
                {
                    float worldX = x * (float)_map.Width / (HeightmapResolution - 1);
                    float worldZ = z * (float)_map.Height / (HeightmapResolution - 1);
                    heights[z, x] = Mathf.Clamp01((_heights.Sample(worldX, worldZ) - min) / range);
                }
            }

            _data.SetHeights(0, 0, heights);
            BuildTextures();

            GameObject go = UnityEngine.Terrain.CreateTerrainGameObject(_data);
            go.name = "Terrain";
            go.transform.SetParent(root, false);
            go.transform.localPosition = new Vector3(0f, min, 0f);
            Object.Destroy(go.GetComponent<TerrainCollider>());

            var terrain = go.GetComponent<UnityEngine.Terrain>();
            terrain.drawInstanced = true;
            terrain.heightmapPixelError = 1f;
            terrain.basemapDistance = 400f;

            if (_settings.TerrainMaterial != null)
                terrain.materialTemplate = _settings.TerrainMaterial;
        }

        private void BuildTextures()
        {
            var types = (TerrainType[])Enum.GetValues(typeof(TerrainType));
            _layers = new TerrainLayer[types.Length];

            for (int i = 0; i < types.Length; i++)
            {
                LandscapeLayer look = _settings.GetLayer(types[i]);
                var layer = new TerrainLayer();
                layer.name = $"Layer_{types[i]}";
                layer.diffuseTexture = look.Texture != null ? look.Texture : Texture2D.grayTexture;
                layer.tileSize = Vector2.one * Mathf.Max(0.5f, look.TileSize);
                layer.diffuseRemapMax = look.Tint;
                _layers[(int)types[i]] = layer;
            }

            _data.terrainLayers = _layers;
            _data.alphamapResolution = AlphamapResolution;

            var alphamaps = new float[AlphamapResolution, AlphamapResolution, _layers.Length];
            var weights = new float[_layers.Length];

            for (int z = 0; z < AlphamapResolution; z++)
            {
                for (int x = 0; x < AlphamapResolution; x++)
                {
                    float worldX = (x + 0.5f) * _map.Width / AlphamapResolution;
                    float worldZ = (z + 0.5f) * _map.Height / AlphamapResolution;
                    _heights.SampleTerrainWeights(worldX, worldZ, weights);

                    for (int layer = 0; layer < weights.Length; layer++)
                        alphamaps[z, x, layer] = weights[layer];
                }
            }

            _data.SetAlphamaps(0, 0, alphamaps);
        }

        private void BuildWater(Transform root)
        {
            const float margin = 0f;
            float y = _settings.WaterLevel;
            _waterMesh = new Mesh { name = "Water" };
            _waterMesh.SetVertices(new[]
            {
                new Vector3(-margin, y, -margin), new Vector3(-margin, y, _map.Height + margin),
                new Vector3(_map.Width + margin, y, _map.Height + margin), new Vector3(_map.Width + margin, y, -margin),
            });
            _waterMesh.SetNormals(new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up });
            _waterMesh.SetUVs(0, new[]
            {
                new Vector2(0f, 0f), new Vector2(0f, (_map.Height + 2 * margin) / 6f),
                new Vector2((_map.Width + 2 * margin) / 6f, (_map.Height + 2 * margin) / 6f),
                new Vector2((_map.Width + 2 * margin) / 6f, 0f),
            });
            _waterMesh.SetTriangles(new[] { 0, 1, 2, 0, 2, 3 }, 0);
            _waterMesh.RecalculateBounds();

            var go = new GameObject("Water", typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(root, false);
            go.GetComponent<MeshFilter>().sharedMesh = _waterMesh;
            var meshRenderer = go.GetComponent<MeshRenderer>();
            meshRenderer.sharedMaterial = _settings.WaterMaterial;
            meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
        }
    }
}
