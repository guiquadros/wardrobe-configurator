using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using WardrobeConfigurator.DTO;
using WardrobeConfigurator.Wardrobe;

namespace WardrobeConfigurator.Tests.EditMode
{
    /// <summary>Checks the shared recipe itself and the layout derived from it.</summary>
    public sealed class WardrobeSpecificationTests
    {
        private const float Tolerance = 1e-4f;

        private WardrobeSpecification _specification;

        [OneTimeSetUp]
        public void LoadSpecification()
        {
            _specification = SpecificationLoader.LoadFromResources();
            Assert.That(_specification, Is.Not.Null, "The recipe should load from Resources/" +
                                                     SpecificationLoader.ResourcePath + ".");
        }

        [Test]
        public void Defaults_AreWithinTheRecipeLimitsAndOptions()
        {
            var defaults = _specification.Defaults;
            var dimensions = _specification.Dimensions;

            Assert.That(defaults.Width, Is.InRange(dimensions.Width.Min, dimensions.Width.Max));
            Assert.That(defaults.Height, Is.InRange(dimensions.Height.Min, dimensions.Height.Max));
            Assert.That(defaults.Depth, Is.InRange(dimensions.Depth.Min, dimensions.Depth.Max));
            Assert.That(defaults.DrawerCount, Is.InRange(0, _specification.Limits.MaxDrawerCount));
            Assert.That(defaults.Name.Length, Is.InRange(1, _specification.Limits.NameMaxLength));
            Assert.That(FindFinishIds(), Does.Contain(defaults.Finish));
        }

        [Test]
        public void Finishes_HaveValidWoodParameters()
        {
            foreach (var finish in _specification.Finishes)
            {
                Assert.That(ColorUtility.TryParseHtmlString(finish.LightWood, out _), Is.True, finish.Id);
                Assert.That(ColorUtility.TryParseHtmlString(finish.DarkWood, out _), Is.True, finish.Id);
                Assert.That(finish.GrainScale, Is.GreaterThan(0f), finish.Id);
            }
        }

        [Test]
        public void AccentColors_AreValidHtmlColors()
        {
            foreach (var color in _specification.AccentColors)
            {
                Assert.That(ColorUtility.TryParseHtmlString(color.Value, out _), Is.True, color.Name);
            }
        }

        [Test]
        public void Layout_DerivesMetersFromCentimeters()
        {
            var configuration = CreateConfiguration(180f, 220f, 60f);
            var layout = new WardrobeLayout(configuration, _specification.Geometry);
            var thickness = _specification.Geometry.PanelThicknessCm / 100f;

            Assert.That(layout.Width, Is.EqualTo(1.8f).Within(Tolerance));
            Assert.That(layout.Height, Is.EqualTo(2.2f).Within(Tolerance));
            Assert.That(layout.Depth, Is.EqualTo(0.6f).Within(Tolerance));
            Assert.That(layout.InnerWidth, Is.EqualTo(1.8f - thickness * 2f).Within(Tolerance));
            Assert.That(layout.BodyHeight, Is.EqualTo(2.2f - thickness).Within(Tolerance));
            Assert.That(layout.DoorHeight, Is.EqualTo(2.2f - thickness * 2f).Within(Tolerance));
            Assert.That(layout.SlidingDoorWidth, Is.EqualTo(layout.InnerWidth / 2f).Within(Tolerance));
            Assert.That(layout.HingedDoorWidth, Is.LessThan(layout.SlidingDoorWidth));
        }

        [Test]
        public void BoxParts_FitInsideTheCarcass_ForEveryLayoutAndDimensionExtreme()
        {
            var dimensions = _specification.Dimensions;
            var widths = new[] { dimensions.Width.Min, dimensions.Width.Max };
            var heights = new[] { dimensions.Height.Min, dimensions.Height.Max };
            var depths = new[] { dimensions.Depth.Min, dimensions.Depth.Max };
            var layouts = new[] { "hanging", "mixed", "shelves" };

            foreach (var width in widths)
            foreach (var height in heights)
            foreach (var depth in depths)
            foreach (var interiorLayout in layouts)
            {
                var configuration = CreateConfiguration(width, height, depth);
                configuration.InteriorLayout = interiorLayout;
                var layout = new WardrobeLayout(configuration, _specification.Geometry);
                var bounds = new Bounds(new Vector3(0f, layout.Height / 2f, 0f),
                    new Vector3(layout.Width, layout.Height, layout.Depth) + Vector3.one * Tolerance);

                foreach (var part in _specification.BoxParts)
                {
                    if (!RecipeExpression.PartSupportsLayout(part, interiorLayout))
                    {
                        continue;
                    }

                    var position = RecipeExpression.EvaluateVector(part.Position, layout.Variables);
                    var size = RecipeExpression.EvaluateVector(part.Size, layout.Variables);
                    var context = part.Id + " at " + width + "×" + height + "×" + depth + " (" + interiorLayout + ")";

                    Assert.That(size.x > 0f && size.y > 0f && size.z > 0f, Is.True, context + " has a positive size");
                    Assert.That(bounds.Contains(position - size / 2f) && bounds.Contains(position + size / 2f), Is.True,
                        context + " stays inside the carcass");
                }
            }
        }

        [Test]
        public void DrawerBlock_FitsInsideTheCarcass_ForEveryPositionCountAndHeightExtreme()
        {
            var dimensions = _specification.Dimensions;
            foreach (var height in new[] { dimensions.Height.Min, dimensions.Height.Max })
            foreach (var position in new[] { "bottom", "middle" })
            {
                for (var count = 1; count <= _specification.Limits.MaxDrawerCount; count++)
                {
                    var configuration = CreateConfiguration(_specification.Defaults.Width, height,
                        _specification.Defaults.Depth);
                    var layout = new WardrobeLayout(configuration, _specification.Geometry);
                    var block = layout.GetDrawerBlock(count, position, _specification.Geometry.Drawer);
                    var context = count + " " + position + " drawers at height " + height;

                    Assert.That(block.StartY, Is.GreaterThanOrEqualTo(layout.Thickness), context);
                    Assert.That(block.EndY, Is.LessThanOrEqualTo(layout.BodyHeight - layout.Thickness), context);
                    Assert.That(block.EndY - block.StartY,
                        Is.EqualTo(block.DrawerHeight * count).Within(Tolerance), context);
                }
            }
        }

        [Test]
        public void DrawerBlock_FourMiddleDrawers_OccupyTheMiddleShelfCompartment()
        {
            var configuration = CreateConfiguration(180f, 220f, 60f);
            var layout = new WardrobeLayout(configuration, _specification.Geometry);
            var block = layout.GetDrawerBlock(4, "middle", _specification.Geometry.Drawer);

            Assert.That(layout.GetDrawerBlock(0, "middle", _specification.Geometry.Drawer), Is.Null);
            Assert.That(block.Contains(layout.Variables["shelfMiddleY"]), Is.True);
            Assert.That(block.Contains(layout.Variables["shelfLowY"]), Is.False, "The drawers rest on the low shelf.");
            Assert.That(block.Contains(layout.Variables["shelfHighY"]), Is.False);
        }

        [Test]
        public void Parse_ReturnsNull_ForInvalidOrIncompleteJson()
        {
            Assert.That(SpecificationLoader.Parse("not json"), Is.Null);
            Assert.That(SpecificationLoader.Parse("{}"), Is.Null);
            Assert.That(SpecificationLoader.Parse("{\"schemaVersion\": 1}"), Is.Null);
        }

        private WardrobeConfiguration CreateConfiguration(float width, float height, float depth)
        {
            return new WardrobeConfiguration(_specification.Defaults)
            {
                Width = width,
                Height = height,
                Depth = depth
            };
        }

        private List<string> FindFinishIds()
        {
            var ids = new List<string>();
            foreach (var finish in _specification.Finishes)
            {
                ids.Add(finish.Id);
            }

            return ids;
        }
    }
}
