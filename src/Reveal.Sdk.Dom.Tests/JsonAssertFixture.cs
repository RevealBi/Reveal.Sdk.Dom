using Newtonsoft.Json.Linq;
using Xunit;
using Xunit.Sdk;

namespace Reveal.Sdk.Dom.Tests
{
    public class JsonAssertFixture
    {
        [Fact]
        public void Equal_Fails_WhenAPropertyNameDiffers()
        {
            var expected = JObject.Parse("""{ "Properties": { "Collection": "data" } }""");
            var actual = JObject.Parse("""{ "Properties": { "Table": "data" } }""");

            var exception = Assert.Throws<FailException>(() => JsonAssert.Equal(expected, actual));
            Assert.Contains("$.Properties.Collection is missing", exception.Message);
        }

        [Fact]
        public void Equal_Fails_WhenTheActualJsonHasAnExtraProperty()
        {
            var expected = JObject.Parse("""{ "Properties": { "Table": "data" } }""");
            var actual = JObject.Parse("""{ "Properties": { "Table": "data", "Schema": "dbo" } }""");

            var exception = Assert.Throws<FailException>(() => JsonAssert.Equal(expected, actual));
            Assert.Contains("$.Properties.Schema is not expected", exception.Message);
        }

        [Fact]
        public void Equal_Fails_WhenAnArrayHasAnotherLength()
        {
            var expected = JObject.Parse("""{ "Items": [ 1, 2 ] }""");
            var actual = JObject.Parse("""{ "Items": [ 1 ] }""");

            var exception = Assert.Throws<FailException>(() => JsonAssert.Equal(expected, actual));
            Assert.Contains("$.Items is an array of 1 items instead of an array of 2 items", exception.Message);
        }

        [Fact]
        public void Equal_Fails_WhenAValueDiffers()
        {
            var expected = JObject.Parse("""{ "Items": [ { "Id": "a" } ] }""");
            var actual = JObject.Parse("""{ "Items": [ { "Id": "b" } ] }""");

            var exception = Assert.Throws<FailException>(() => JsonAssert.Equal(expected, actual));
            Assert.Contains("$.Items[0].Id is \"b\" instead of \"a\"", exception.Message);
        }

        [Fact]
        public void Equal_Fails_WhenAValueHasAnotherType()
        {
            var expected = JObject.Parse("""{ "Rate": 180 }""");
            var actual = JObject.Parse("""{ "Rate": "180" }""");

            var exception = Assert.Throws<FailException>(() => JsonAssert.Equal(expected, actual));
            Assert.Contains("$.Rate is \"180\" instead of 180", exception.Message);
        }

        [Fact]
        public void Equal_Passes_WhenTheSameNumberIsWrittenWithADecimalPoint()
        {
            JsonAssert.Equal(JObject.Parse("""{ "X": 1, "Y": 2.5 }"""), JObject.Parse("""{ "Y": 2.50, "X": 1.0 }"""));
        }

        [Theory]
        [InlineData("9007199254740993", "9007199254740992.0")]
        [InlineData("9007199254740992.0", "9007199254740993")]
        [InlineData("18446744073709551617", "18446744073709551616.0")]
        public void Equal_Fails_WhenALargeIntegerDiffersFromAFloat(string expected, string actual)
        {
            Assert.Throws<FailException>(() => JsonAssert.Equal(JToken.Parse(expected), JToken.Parse(actual)));
        }

        [Theory]
        [InlineData("1", "1.0")]
        [InlineData("-3", "-3.00")]
        [InlineData("9007199254740992", "9007199254740992.0")]
        [InlineData("18446744073709551616", "18446744073709551616.0")]
        public void Equal_Passes_WhenAnIntegerEqualsAFloat(string expected, string actual)
        {
            JsonAssert.Equal(JToken.Parse(expected), JToken.Parse(actual));
            JsonAssert.Equal(JToken.Parse(actual), JToken.Parse(expected));
        }
    }
}
