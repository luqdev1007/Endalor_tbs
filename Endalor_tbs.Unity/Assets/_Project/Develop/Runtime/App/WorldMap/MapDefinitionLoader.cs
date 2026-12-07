using System;
using Endalor.Core.Map;
using UnityEngine;

namespace _Project.Develop.Runtime.App.WorldMap
{
    /// <summary>Читает TextAsset карты из Resources и отдаёт строку парсеру Core.</summary>
    public static class MapDefinitionLoader
    {
        public static MapDefinition Load(string resourcePath)
        {
            var asset = Resources.Load<TextAsset>(resourcePath);

            if (asset == null)
                throw new InvalidOperationException($"Карта не найдена: Resources/{resourcePath}.txt");

            try
            {
                return MapParser.Parse(asset.text);
            }
            catch (MapFormatException exception)
            {
                throw new InvalidOperationException($"Resources/{resourcePath}.txt — {exception.Message}", exception);
            }
        }
    }
}
