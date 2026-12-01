using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Reveal.Sdk.Dom.Visualizations.VisualizationSpecs;
using System;

namespace Reveal.Sdk.Dom.Core.Serialization.Converters
{
    // Reads the spec of a category chart whatever its type, as Reveal saves a chart with only values ("Totals Only") with a pivot spec.
    // Its type is kept, so it is saved with the type it was read with. The pivot-only Columns and ShowGrandTotals, which a chart doesn't use, aren't kept.
    internal class CategoryVisualizationDataSpecConverter : CustomJsonConverter<CategoryVisualizationDataSpec>
    {
        public override CategoryVisualizationDataSpec ReadJson(JsonReader reader, Type objectType, CategoryVisualizationDataSpec existingValue, bool hasExistingValue, JsonSerializer serializer)
        {
            if (reader.TokenType == JsonToken.Null)
                return null;

            var spec = new CategoryVisualizationDataSpec();
            serializer.Populate(JObject.Load(reader).CreateReader(), spec);
            return spec;
        }
    }
}
