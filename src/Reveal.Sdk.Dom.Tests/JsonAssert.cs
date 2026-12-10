using System;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Xunit;

namespace Reveal.Sdk.Dom.Tests
{
    /// <summary>
    /// Compares JSON by property names and values. Use it instead of Assert.Equal, which compares a JToken
    /// only as a tree of children, so it misses a wrong property name or a wrong value.
    /// </summary>
    public static class JsonAssert
    {
        public static void Equal(JToken expected, JToken actual)
        {
            var difference = FindDifference(expected, actual, "$");
            if (difference == null)
                return;

            Assert.Fail($"JSON differs: {difference}{Environment.NewLine}" +
                $"Expected:{Environment.NewLine}{expected}{Environment.NewLine}" +
                $"Actual:{Environment.NewLine}{actual}");
        }

        // Like JToken.DeepEquals, except that numbers are compared by value, so 1 equals 1.0.
        // Returns the first difference, or null when the tokens are equal.
        private static string FindDifference(JToken expected, JToken actual, string path)
        {
            if (expected is JObject expectedObject && actual is JObject actualObject)
            {
                var missing = expectedObject.Properties().FirstOrDefault(p => actualObject.Property(p.Name) == null);
                if (missing != null)
                    return $"{path}.{missing.Name} is missing";
                var unexpected = actualObject.Properties().FirstOrDefault(p => expectedObject.Property(p.Name) == null);
                if (unexpected != null)
                    return $"{path}.{unexpected.Name} is not expected";
                return expectedObject.Properties()
                    .Select(p => FindDifference(p.Value, actualObject[p.Name], $"{path}.{p.Name}"))
                    .FirstOrDefault(difference => difference != null);
            }

            if (expected is JArray expectedArray && actual is JArray actualArray && expectedArray.Count == actualArray.Count)
            {
                return expectedArray
                    .Select((item, index) => FindDifference(item, actualArray[index], $"{path}[{index}]"))
                    .FirstOrDefault(difference => difference != null);
            }

            var equal = IsNumber(expected) && IsNumber(actual)
                ? ((JValue)expected).CompareTo((JValue)actual) == 0
                : JToken.DeepEquals(expected, actual);
            return equal ? null : $"{path} is {Describe(actual)} instead of {Describe(expected)}";
        }

        private static bool IsNumber(JToken token) => token?.Type is JTokenType.Integer or JTokenType.Float;

        private static string Describe(JToken token) => token switch
        {
            null => "null",
            JArray array => $"an array of {array.Count} items",
            JObject => "an object",
            _ => token.ToString(Formatting.None),
        };
    }
}
