using System.Collections.Generic;
using NUnit.Framework;
using WardrobeConfigurator.DTO;
using WardrobeConfigurator.Wardrobe;

namespace WardrobeConfigurator.Tests.EditMode
{
    public sealed class RecipeExpressionTests
    {
        private static readonly Dictionary<string, float> Variables = new()
        {
            { "zero", 0f },
            { "height", 2.2f },
            { "halfWidth", 0.9f },
            { "halfThickness", 0.0175f }
        };

        [TestCase("zero", 0f)]
        [TestCase("height", 2.2f)]
        [TestCase("-halfWidth + halfThickness", -0.8825f)]
        [TestCase("halfWidth-halfThickness", 0.8825f)]
        [TestCase("height - 0.5", 1.7f)]
        [TestCase("+1.25", 1.25f)]
        public void Evaluate_SupportsNamesLiteralsAndSigns(string expression, float expected)
        {
            Assert.That(RecipeExpression.Evaluate(expression, Variables), Is.EqualTo(expected).Within(1e-5f));
        }

        [Test]
        public void Evaluate_UnknownName_Throws()
        {
            var exception = Assert.Throws<KeyNotFoundException>(
                () => RecipeExpression.Evaluate("halfWidth + typo", Variables));
            Assert.That(exception.Message, Does.Contain("typo"));
        }

        [Test]
        public void EvaluateVector_EvaluatesEachAxis()
        {
            var vector = RecipeExpression.EvaluateVector(
                new[] { "-halfWidth + halfThickness", "height", "zero" }, Variables);

            Assert.That(vector.x, Is.EqualTo(-0.8825f).Within(1e-5f));
            Assert.That(vector.y, Is.EqualTo(2.2f).Within(1e-5f));
            Assert.That(vector.z, Is.EqualTo(0f));
        }

        [Test]
        public void PartSupportsLayout_PartWithoutLayouts_IsAlwaysBuilt()
        {
            var part = new BoxPartSpecification();

            Assert.That(RecipeExpression.PartSupportsLayout(part, "hanging"), Is.True);
        }

        [Test]
        public void PartSupportsLayout_PartWithLayouts_IsBuiltOnlyForListedLayouts()
        {
            var part = new BoxPartSpecification { Layouts = new[] { "mixed", "shelves" } };

            Assert.That(RecipeExpression.PartSupportsLayout(part, "shelves"), Is.True);
            Assert.That(RecipeExpression.PartSupportsLayout(part, "hanging"), Is.False);
        }
    }
}
