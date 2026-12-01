using Newtonsoft.Json.Linq;
using Newtonsoft.Json;
using System;
using Reveal.Sdk.Dom.Visualizations;

namespace Reveal.Sdk.Dom.Core.Serialization.Converters
{
    internal class VisualizationCollectionConverter : CustomJsonConverter<VisualizationCollection>
    {
        public override VisualizationCollection ReadJson(JsonReader reader, Type objectType, VisualizationCollection existingValue, bool hasExistingValue, JsonSerializer serializer)
        {
            var collection = existingValue ?? new VisualizationCollection();
            var token = JToken.Load(reader);

            if (token.Type == JTokenType.Array)
            {
                foreach (var item in token)
                {
                    collection.Add(ReadVisualization(item));
                }
            }
            else if (token.Type == JTokenType.Object)
            {
                collection.Add(ReadVisualization(token));
            }

            return collection;
        }

        // A visualization the library can't read is kept as it was read, instead of failing the whole document.
        static IVisualization ReadVisualization(JToken token)
        {
            try
            {
                return token.ToObject<IVisualization>();
            }
            catch (Exception e) when (token is JObject json)
            {
                return new UnsupportedVisualization((JObject)json.DeepClone(), e.Message);
            }
        }
    }
}
