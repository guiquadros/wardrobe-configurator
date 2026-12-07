using System;
using UnityEngine;
using WardrobeConfigurator.DTO;

namespace WardrobeConfigurator.Wardrobe
{
    /// <summary>Creates runtime materials from the shared recipe values. Callers own and destroy the results.</summary>
    public static class MaterialFactory
    {
        private const string WoodShaderName = "Formify/Procedural Wood";

        private static readonly int LightWood = Shader.PropertyToID("_LightWood");
        private static readonly int DarkWood = Shader.PropertyToID("_DarkWood");
        private static readonly int GrainScale = Shader.PropertyToID("_GrainScale");
        private static readonly int Metallic = Shader.PropertyToID("_Metallic");
        private static readonly int Glossiness = Shader.PropertyToID("_Glossiness");

        public static Material CreateWood(FinishSpecification finish)
        {
            var shader = Shader.Find(WoodShaderName);
            if (!shader)
            {
                throw new InvalidOperationException("Shader '" + WoodShaderName + "' was not found.");
            }

            var material = new Material(shader)
            {
                name = finish.Label + " procedural material"
            };
            material.SetColor(LightWood, ParseColor(finish.LightWood));
            material.SetColor(DarkWood, ParseColor(finish.DarkWood));
            material.SetFloat(GrainScale, finish.GrainScale);
            return material;
        }

        /// <summary>
        /// Maps the recipe's web-style PBR values to the Built-in <c>Standard</c> shader. Three.js uses
        /// roughness while Unity's Standard shader uses smoothness (glossiness), so the value is inverted.
        /// </summary>
        public static Material CreateStandard(MaterialSpecification source, string colorOverride = null)
        {
            var material = new Material(Shader.Find("Standard"))
            {
                color = ParseColor(colorOverride ?? source.Color)
            };
            material.SetFloat(Metallic, source.Metalness);
            material.SetFloat(Glossiness, 1f - source.Roughness);
            return material;
        }

        public static Color ParseColor(string htmlColor)
        {
            return ColorUtility.TryParseHtmlString(htmlColor, out var color) ? color : Color.magenta;
        }
    }
}
