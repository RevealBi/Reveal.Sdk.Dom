using Newtonsoft.Json.Linq;
using Newtonsoft.Json;
using System;
using System.IO;
using Reveal.Sdk.Dom.Visualizations;

namespace Reveal.Sdk.Dom.Core.Serialization.Converters
{
    internal class VisualizationCollectionConverter : CustomJsonConverter<VisualizationCollection>
    {
        public override VisualizationCollection ReadJson(JsonReader reader, Type objectType, VisualizationCollection existingValue, bool hasExistingValue, JsonSerializer serializer)
        {
            var collection = existingValue ?? new VisualizationCollection();
            var token = LoadAsWritten(reader);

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

        // Keeps date strings as they were written, so a visualization the library can't read is saved with them unchanged.
        static JToken LoadAsWritten(JsonReader reader)
        {
            var dateParseHandling = reader.DateParseHandling;
            reader.DateParseHandling = DateParseHandling.None;
            try
            {
                return JToken.Load(reader);
            }
            finally
            {
                reader.DateParseHandling = dateParseHandling;
            }
        }

        // A visualization the library can't read is kept as it was read, instead of failing the whole document.
        static IVisualization ReadVisualization(JToken token)
        {
            try
            {
                // Read from the text, so date strings become dates as they do in the rest of the document.
                using (var reader = new JsonTextReader(new StringReader(token.ToString(Formatting.None))))
                {
                    return JsonSerializer.CreateDefault().Deserialize<IVisualization>(reader);
                }
            }
            catch (Exception e) when (token is JObject json)
            {
                return new UnsupportedVisualization((JObject)json.DeepClone(), e.Message);
            }
        }
    }
}
