using System;
using UnityEngine;
using WardrobeConfigurator.DTO;

namespace WardrobeConfigurator.Wardrobe
{
    /// <summary>Loads and validates the shared recipe (<c>shared/wardrobe-spec.json</c>).</summary>
    public static class SpecificationLoader
    {
        /// <summary>Path under <c>Assets/Resources</c>, without extension; the file is a symbolic link to the shared recipe.</summary>
        public const string ResourcePath = "Formify/wardrobe-spec";

        public static WardrobeSpecification LoadFromResources()
        {
            var asset = Resources.Load<TextAsset>(ResourcePath);
            if (!asset)
            {
                Debug.LogError("The shared wardrobe specification could not be loaded from Resources/" + ResourcePath +
                               ".");
                return null;
            }

            var specification = Parse(asset.text);
            if (specification == null)
            {
                Debug.LogError("The shared wardrobe specification is invalid.");
            }

            return specification;
        }

        /// <summary>Returns <c>null</c> when the text is not JSON or lacks a section the runtime needs.</summary>
        public static WardrobeSpecification Parse(string json)
        {
            WardrobeSpecification parsed;
            try
            {
                parsed = JsonUtility.FromJson<WardrobeSpecification>(json);
            }
            catch (ArgumentException)
            {
                return null;
            }

            var isValid = parsed != null && parsed.SchemaVersion >= 1 && parsed.Defaults != null &&
                          parsed.Dimensions != null && parsed.Geometry != null && parsed.Limits != null &&
                          parsed.Materials != null && parsed.BoxParts != null && parsed.Finishes is { Length: > 0 };
            return isValid ? parsed : null;
        }
    }
}
