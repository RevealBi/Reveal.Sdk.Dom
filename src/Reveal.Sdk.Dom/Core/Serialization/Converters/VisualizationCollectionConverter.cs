using Newtonsoft.Json.Linq;
using Newtonsoft.Json;
using System;
using System.Diagnostics;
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

        // Keeps date strings as they were written, so a visualization the library can't read is saved with them unchanged,
        // also when the reader parses dates (loading a document already doesn't).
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
                return token.ToObject<IVisualization>();
            }
            catch (Exception e) when (token is JObject json)
            {
                var unsupported = new UnsupportedVisualization((JObject)json.DeepClone(), e.Message);
                Trace.WriteLine($"Warning: Visualization \"{unsupported.Title}\" ({unsupported.Id}) is kept as it was read, because the library can't read it: {unsupported.Reason}", "warn");
                return unsupported;
            }
        }
    }
}
