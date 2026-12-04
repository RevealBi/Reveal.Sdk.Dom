using Newtonsoft.Json;
using Reveal.Sdk.Dom.Visualizations;
using System;

namespace Reveal.Sdk.Dom.Core.Serialization.Converters
{
    internal class UnsupportedVisualizationConverter : JsonConverter<UnsupportedVisualization>
    {
        public override bool CanRead => false;

        public override void WriteJson(JsonWriter writer, UnsupportedVisualization value, JsonSerializer serializer)
        {
            value.Json.WriteTo(writer);
        }

        public override UnsupportedVisualization ReadJson(JsonReader reader, Type objectType, UnsupportedVisualization existingValue, bool hasExistingValue, JsonSerializer serializer)
        {
            throw new NotSupportedException();
        }
    }
}
