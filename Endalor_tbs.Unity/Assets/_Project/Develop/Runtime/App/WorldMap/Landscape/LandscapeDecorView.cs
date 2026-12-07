using System;
using System.Collections.Generic;
using _Project.Develop.Runtime.App.Common;
using Endalor.Core.Map;
using Endalor.Core.Map.Events;
using Endalor.Core.Rng;
using UnityEngine;
using Object = UnityEngine.Object;

namespace _Project.Develop.Runtime.App.WorldMap.Landscape
{
    /// <summary>
    /// Декор по типам клеток: ели в лесу, валуны на скалах и пересечённой местности, настил моста на дороге через воду.
    /// Только в исследованных клетках. Меши — чанками 8×8 клеток, пересобираются только затронутые чанки.
    /// Расстановка детерминирована (PCG32 от индекса клетки) — карта выглядит одинаково при каждом запуске.
    /// </summary>
    public sealed class LandscapeDecorView : IDisposable
    {
        private const int ChunkSize = 8;
        private const int Wood = 0;
        private const int Foliage = 1;
        private const int Stone = 2;

        private readonly MapSession _session;
        private readonly MapGridLayout _layout;
        private readonly MapHeightField _heights;
        private readonly SceneViewRoot _viewRoot;
        private readonly UnityEventBus _eventBus;
        private readonly LandscapeSettings _settings;
        private readonly LowPolyBuilder _builder = new LowPolyBuilder(3);
        private readonly Vector3[] _jitter = new Vector3[6];

        private Mesh[] _chunks;
        private int _chunkColumns;
        private int _chunkRows;
        private IDisposable _subscription;

        public LandscapeDecorView(MapSession session, MapGridLayout layout, MapHeightField heights, SceneViewRoot viewRoot,
            UnityEventBus eventBus, WorldMapViewConfig config)
        {
            _session = session;
            _layout = layout;
            _heights = heights;
            _viewRoot = viewRoot;
            _eventBus = eventBus;
            _settings = config.Landscape;
        }

        private MapDefinition Map => _session.Map;

        public void Build()
        {
            Transform root = _viewRoot.CreateChild("Decor");
            _chunkColumns = (Map.Width + ChunkSize - 1) / ChunkSize;
            _chunkRows = (Map.Height + ChunkSize - 1) / ChunkSize;
            _chunks = new Mesh[_chunkColumns * _chunkRows];

            Material material = _settings.DecorMaterial;
            var materials = new[] { material, material, material };
            MaterialPropertyBlock wood = ViewMaterials.ColorBlock(_settings.TrunkColor);
            MaterialPropertyBlock foliage = ViewMaterials.ColorBlock(_settings.FoliageColor);
            MaterialPropertyBlock stone = ViewMaterials.ColorBlock(_settings.RockColor);

            for (int i = 0; i < _chunks.Length; i++)
            {
                _chunks[i] = new Mesh { name = $"Decor_{i}" };
                var go = new GameObject($"Decor_{i}", typeof(MeshFilter), typeof(MeshRenderer));
                go.transform.SetParent(root, false);
                go.GetComponent<MeshFilter>().sharedMesh = _chunks[i];

                var meshRenderer = go.GetComponent<MeshRenderer>();
                meshRenderer.sharedMaterials = materials;
                meshRenderer.SetPropertyBlock(wood, Wood);
                meshRenderer.SetPropertyBlock(foliage, Foliage);
                meshRenderer.SetPropertyBlock(stone, Stone);

                RebuildChunk(i);
            }

            _subscription = _eventBus.Subscribe<CellsRevealed>(OnCellsRevealed);
        }

        public void Dispose()
        {
            _subscription?.Dispose();

            if (_chunks == null)
                return;

            foreach (Mesh mesh in _chunks)
                Object.Destroy(mesh);
        }

        private void OnCellsRevealed(CellsRevealed revealed)
        {
            var touched = new List<int>();

            foreach (GridPos cell in revealed.Cells)
            {
                int chunk = (cell.Y / ChunkSize) * _chunkColumns + cell.X / ChunkSize;

                if (!touched.Contains(chunk))
                    touched.Add(chunk);
            }

            foreach (int chunk in touched)
                RebuildChunk(chunk);
        }

        private void RebuildChunk(int chunk)
        {
            _builder.Clear();
            int startX = (chunk % _chunkColumns) * ChunkSize;
            int startY = (chunk / _chunkColumns) * ChunkSize;

            for (int y = startY; y < Mathf.Min(startY + ChunkSize, Map.Height); y++)
            {
                for (int x = startX; x < Mathf.Min(startX + ChunkSize, Map.Width); x++)
                {
                    var cell = new GridPos(x, y);

                    if (_session.IsExplored(cell))
                        AddDecor(cell);
                }
            }

            _builder.Build(_chunks[chunk]);
        }

        private void AddDecor(GridPos cell)
        {
            var random = new Pcg32((ulong)Map.IndexOf(cell), 17UL);
            Vector3 center = _layout.CellToWorld(cell);

            switch (Map.GetTerrain(cell))
            {
                case TerrainType.Forest:
                    int trees = _settings.TreesPerForestCell + random.Next(2);
                    for (int i = 0; i < trees; i++)
                        AddTree(Scatter(center, random, 0.34f), random);
                    break;

                case TerrainType.Rock:
                    int boulders = 1 + random.Next(2);
                    for (int i = 0; i < boulders; i++)
                        AddBoulder(Scatter(center, random, 0.3f), random, 0.22f + Fraction(random) * 0.25f);
                    break;

                case TerrainType.Rough:
                    if (random.Next(100) < 45)
                        AddBoulder(Scatter(center, random, 0.35f), random, 0.08f + Fraction(random) * 0.08f);
                    break;

                case TerrainType.Road:
                    AddBridgeIfOverWater(cell, center);
                    break;
            }
        }

        private void AddTree(Vector3 position, Pcg32 random)
        {
            float scale = 0.75f + Fraction(random) * 0.45f;
            float twist = Fraction(random) * Mathf.PI;
            Vector3 ground = Ground(position);

            _builder.Cone(Wood, ground + Vector3.down * 0.05f, 0.3f * scale, 0.055f * scale, 5, twist, 0.04f * scale);
            _builder.Cone(Foliage, ground + Vector3.up * 0.18f * scale, 0.5f * scale, 0.34f * scale, 7, twist);
            _builder.Cone(Foliage, ground + Vector3.up * 0.42f * scale, 0.42f * scale, 0.26f * scale, 7, twist + 0.4f);
            _builder.Cone(Foliage, ground + Vector3.up * 0.64f * scale, 0.36f * scale, 0.17f * scale, 7, twist + 0.8f);
        }

        private void AddBoulder(Vector3 position, Pcg32 random, float size)
        {
            for (int i = 0; i < _jitter.Length; i++)
                _jitter[i] = new Vector3(Fraction(random) - 0.5f, Fraction(random) - 0.5f, Fraction(random) - 0.5f) * 0.45f;

            _builder.Boulder(Stone, Ground(position) + Vector3.up * size * 0.15f, size, _jitter);
        }

        // Настил моста: дорога, у которой вода с двух противоположных сторон.
        private void AddBridgeIfOverWater(GridPos cell, Vector3 center)
        {
            bool eastWest = IsWater(cell.X - 1, cell.Y) && IsWater(cell.X + 1, cell.Y);
            bool northSouth = IsWater(cell.X, cell.Y - 1) && IsWater(cell.X, cell.Y + 1);

            if (!eastWest && !northSouth)
                return;

            float deck = _settings.WaterLevel + 0.06f;
            // Настил вдоль дороги: если вода слева и справа, дорога идёт север—юг, и наоборот.
            Vector3 size = eastWest ? new Vector3(0.8f, 0.08f, 1.04f) : new Vector3(1.04f, 0.08f, 0.8f);
            _builder.Box(Wood, new Vector3(center.x, deck - 0.04f, center.z), size);

            Vector3 rail = eastWest ? new Vector3(0.05f, 0.12f, 1.04f) : new Vector3(1.04f, 0.12f, 0.05f);
            Vector3 offset = eastWest ? new Vector3(0.38f, 0f, 0f) : new Vector3(0f, 0f, 0.38f);
            _builder.Box(Wood, new Vector3(center.x, deck + 0.06f, center.z) + offset, rail);
            _builder.Box(Wood, new Vector3(center.x, deck + 0.06f, center.z) - offset, rail);
        }

        private bool IsWater(int x, int y)
        {
            var cell = new GridPos(x, y);
            return Map.InBounds(cell) && Map.GetTerrain(cell) == TerrainType.Water;
        }

        private Vector3 Ground(Vector3 position) =>
            new Vector3(position.x, _heights.Sample(position.x, position.z), position.z);

        private static Vector3 Scatter(Vector3 center, Pcg32 random, float spread) =>
            center + new Vector3((Fraction(random) * 2f - 1f) * spread, 0f, (Fraction(random) * 2f - 1f) * spread);

        private static float Fraction(Pcg32 random) => random.Next(10000) / 10000f;
    }
}
