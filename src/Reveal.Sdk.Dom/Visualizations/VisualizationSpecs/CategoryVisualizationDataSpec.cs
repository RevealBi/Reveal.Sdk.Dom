using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Reveal.Sdk.Dom.Core.Constants;
using System.Collections.Generic;

namespace Reveal.Sdk.Dom.Visualizations.VisualizationSpecs
{
    internal class CategoryVisualizationDataSpec : LabelsVisualizationDataSpec
    {
        public CategoryVisualizationDataSpec()
        {
            SchemaTypeName = SchemaTypeNames.CategoryVisualizationDataSpecType;
        }

        public DimensionColumn Category { get; set; }

        public List<MeasureColumn> Values { get; set; } = new List<MeasureColumn>();

        public List<IFixedLine> FixedLines { get; set; } = new List<IFixedLine>();

        // Kept as read from a chart saved with a pivot spec, where Reveal takes the only column, if there is one, as the category.
        [JsonProperty]
        internal JToken Columns { get; set; }

        [JsonProperty]
        internal JToken ShowGrandTotals { get; set; }
    }
}
