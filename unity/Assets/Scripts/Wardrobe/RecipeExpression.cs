using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using WardrobeConfigurator.DTO;

namespace WardrobeConfigurator.Wardrobe
{
    /// <summary>
    /// Evaluates the shared recipe's tiny <c>a + b - c</c> expression language. Terms are variable names or
    /// numeric literals joined by <c>+</c> or <c>-</c>. The rules match <c>nextjs/lib/recipe.ts</c>.
    /// </summary>
    public static class RecipeExpression
    {
        public static Vector3 EvaluateVector(string[] expressions, IReadOnlyDictionary<string, float> variables)
        {
            return new Vector3(
                Evaluate(expressions[0], variables),
                Evaluate(expressions[1], variables),
                Evaluate(expressions[2], variables));
        }

        public static float Evaluate(string expression, IReadOnlyDictionary<string, float> variables)
        {
            var compact = expression.Replace(" ", string.Empty);
            var total = 0f;
            var index = 0;
            while (index < compact.Length)
            {
                var sign = 1f;
                if (compact[index] == '+' || compact[index] == '-')
                {
                    sign = compact[index] == '-' ? -1f : 1f;
                    index++;
                }

                var start = index;
                while (index < compact.Length && compact[index] != '+' && compact[index] != '-')
                {
                    index++;
                }

                var token = compact.Substring(start, index - start);
                if (!float.TryParse(token, NumberStyles.Float, CultureInfo.InvariantCulture, out var value) &&
                    !variables.TryGetValue(token, out value))
                {
                    throw new KeyNotFoundException("Unknown wardrobe recipe value: " + token);
                }

                total += sign * value;
            }

            return total;
        }

        /// <summary>A part without <c>layouts</c> is always built; otherwise only for the listed interior layouts.</summary>
        public static bool PartSupportsLayout(BoxPartSpecification part, string layout)
        {
            if (part.Layouts == null || part.Layouts.Length == 0)
            {
                return true;
            }

            foreach (var supportedLayout in part.Layouts)
            {
                if (supportedLayout == layout)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
