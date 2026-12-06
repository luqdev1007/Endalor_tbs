using UnityEngine;

namespace _Project.Develop.Runtime.App.WorldMap
{
    /// <summary>Окраска рендереров общего материала карты через MaterialPropertyBlock (без копий материала).</summary>
    public static class ViewMaterials
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        public static MaterialPropertyBlock ColorBlock(Color color)
        {
            var block = new MaterialPropertyBlock();
            block.SetColor(BaseColorId, color);
            return block;
        }

        public static void Paint(Renderer renderer, Material material, MaterialPropertyBlock block)
        {
            renderer.sharedMaterial = material;
            renderer.SetPropertyBlock(block);
        }
    }
}
