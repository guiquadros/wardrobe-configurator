using System.Collections.Generic;
using UnityEngine;
using WardrobeConfigurator.DTO;

namespace WardrobeConfigurator.Wardrobe
{
    /// <summary>
    /// Measurements in meters (Unity units) derived from a configuration in centimeters, plus the named
    /// values the recipe's <c>boxParts</c> expressions may reference. Mirrors <c>deriveLayout</c> in
    /// <c>nextjs/lib/recipe.ts</c>.
    /// </summary>
    public sealed class WardrobeLayout
    {
        public WardrobeLayout(WardrobeConfiguration configuration, GeometrySpecification geometry)
        {
            Width = Centimeters(configuration.Width);
            Height = Centimeters(configuration.Height);
            Depth = Centimeters(configuration.Depth);
            Thickness = Centimeters(geometry.PanelThicknessCm);
            ShelfThickness = Centimeters(geometry.ShelfThicknessCm);
            DoorThickness = Centimeters(geometry.DoorThicknessCm);
            InnerWidth = Width - Thickness * 2f;
            BodyHeight = Height - Thickness;
            ShelfDepth = Depth - Thickness * 2f - 0.025f;
            SlidingDoorWidth = InnerWidth / 2f;
            HingedDoorWidth = (InnerWidth - Centimeters(geometry.Doors.HingedGapCm)) / 2f;
            DoorHeight = Height - Thickness * 2f;
            Variables = new Dictionary<string, float>
            {
                { "zero", 0f },
                { "width", Width },
                { "height", Height },
                { "depth", Depth },
                { "thickness", Thickness },
                { "halfWidth", Width / 2f },
                { "halfHeight", Height / 2f },
                { "halfDepth", Depth / 2f },
                { "halfThickness", Thickness / 2f },
                { "innerWidth", InnerWidth },
                { "bodyHeight", BodyHeight },
                { "shelfDepth", ShelfDepth },
                { "shelfThickness", ShelfThickness },
                { "shelfLowY", BodyHeight * geometry.ShelfLowRatio },
                { "shelfHighY", BodyHeight * geometry.ShelfHighRatio },
                { "shelfMiddleY", BodyHeight * geometry.ShelfMiddleRatio }
            };
        }

        public float Width { get; }

        public float Height { get; }

        public float Depth { get; }

        public float Thickness { get; }

        public float ShelfThickness { get; }

        public float DoorThickness { get; }

        public float InnerWidth { get; }

        public float BodyHeight { get; }

        public float ShelfDepth { get; }

        public float SlidingDoorWidth { get; }

        public float HingedDoorWidth { get; }

        public float DoorHeight { get; }

        public IReadOnlyDictionary<string, float> Variables { get; }

        /// <summary>
        /// Returns where the drawer stack sits, or <c>null</c> when there are no drawers. Mirrors
        /// <c>deriveDrawerBlock</c> in <c>nextjs/lib/recipe.ts</c>.
        /// </summary>
        public DrawerBlock GetDrawerBlock(int drawerCount, string drawerPosition, DrawerSpecification drawer)
        {
            if (drawerCount == 0)
            {
                return null;
            }

            var startRatio = drawerPosition == "middle" ? drawer.MiddleRatio : drawer.BottomRatio;
            var drawerHeight = Mathf.Min(Centimeters(drawer.MaxHeightCm), BodyHeight * drawer.HeightRatio);
            var startY = BodyHeight * startRatio;
            return new DrawerBlock(startY, startY + drawerHeight * drawerCount, drawerHeight);
        }

        public static float Centimeters(float value)
        {
            return value / 100f;
        }
    }
}
