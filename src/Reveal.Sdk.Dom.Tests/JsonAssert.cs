using System;
using System.Globalization;
using System.Linq;
using System.Numerics;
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
                ? NumbersEqual(((JValue)expected).Value, ((JValue)actual).Value)
                : JToken.DeepEquals(expected, actual);
            return equal ? null : $"{path} is {Describe(actual)} instead of {Describe(expected)}";
        }

        private static bool IsNumber(JToken token) => token?.Type is JTokenType.Integer or JTokenType.Float;

        // Compares the exact values, unlike JValue.CompareTo, which converts an integer compared with a float
        // to double, so 9007199254740993 would equal 9007199254740992.0.
        private static bool NumbersEqual(object expected, object actual)
        {
            if (expected is double or float && actual is double or float)
                return Convert.ToDouble(expected) == Convert.ToDouble(actual);
            if (!IsFinite(expected) || !IsFinite(actual))
                return false;
            var expectedNumerator = ToFraction(expected, out var expectedDenominator);
            var actualNumerator = ToFraction(actual, out var actualDenominator);
            return expectedNumerator * actualDenominator == actualNumerator * expectedDenominator;
        }

        private static bool IsFinite(object number) =>
            number is not (double or float) || !double.IsNaN(Convert.ToDouble(number)) && !double.IsInfinity(Convert.ToDouble(number));

        // Returns the numerator of the exact value of a number as a fraction.
        private static BigInteger ToFraction(object number, out BigInteger denominator)
        {
            denominator = BigInteger.One;
            switch (number)
            {
                case BigInteger integer:
                    return integer;
                case double or float:
                    var bits = BitConverter.DoubleToInt64Bits(Convert.ToDouble(number));
                    var exponent = (int)((bits >> 52) & 0x7FF);
                    var mantissa = new BigInteger(bits & 0xFFFFFFFFFFFFFL);
                    if (exponent == 0)
                        exponent = 1;
                    else
                        mantissa += BigInteger.One << 52;
                    if (bits < 0)
                        mantissa = -mantissa;
                    exponent -= 1075;
                    if (exponent >= 0)
                        return mantissa << exponent;
                    denominator = BigInteger.One << -exponent;
                    return mantissa;
                default:
                    // Integers and decimals print exactly.
                    var text = Convert.ToString(number, CultureInfo.InvariantCulture);
                    var point = text.IndexOf('.');
                    if (point < 0)
                        return BigInteger.Parse(text, CultureInfo.InvariantCulture);
                    denominator = BigInteger.Pow(10, text.Length - point - 1);
                    return BigInteger.Parse(text.Remove(point, 1), CultureInfo.InvariantCulture);
            }
        }

        private static string Describe(JToken token) => token switch
        {
            null => "null",
            JArray array => $"an array of {array.Count} items",
            JObject => "an object",
            _ => token.ToString(Formatting.None),
        };
    }
}
