using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Reveal.Sdk.Dom.Core.Constants;
using Reveal.Sdk.Dom.Visualizations.VisualizationSpecs;
using System;

namespace Reveal.Sdk.Dom.Core.Serialization.Converters
{
    // Reads the spec of a category chart as a category or a pivot spec, as Reveal saves a chart with only values ("Totals Only") with a pivot spec.
    // Its type is kept, so it is saved with the type it was read with, and so are the pivot spec's Columns and ShowGrandTotals.
    // Any other type fails, so that the chart is kept as it was read, as an UnsupportedVisualization, instead of losing what this spec doesn't model.
    internal class CategoryVisualizationDataSpecConverter : CustomJsonConverter<CategoryVisualizationDataSpec>
    {
        public override CategoryVisualizationDataSpec ReadJson(JsonReader reader, Type objectType, CategoryVisualizationDataSpec existingValue, bool hasExistingValue, JsonSerializer serializer)
        {
            if (reader.TokenType == JsonToken.Null)
                return null;

            var json = JObject.Load(reader);
            var type = json["_type"]?.ToString();
            if (type != null && type != SchemaTypeNames.CategoryVisualizationDataSpecType && type != SchemaTypeNames.PivotVisualizationDataSpecType)
                throw new JsonSerializationException($"The visualization data spec type '{type}' isn't supported.");

            var spec = new CategoryVisualizationDataSpec();
            serializer.Populate(json.CreateReader(), spec);
            return spec;
        }
    }
}
