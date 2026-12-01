using System.Linq;

namespace Reveal.Sdk.Dom.Visualizations
{
    internal static class DimensionDataFieldFactory
    {
        /// <summary>
        /// Creates the data field for a label, row, column or category bound by name. A field that the
        /// data source item declares as a <see cref="DateField"/> becomes a date dimension with the default aggregation.
        /// </summary>
        internal static DimensionDataField Create(object visualization, string field)
        {
            var fields = ((visualization as IVisualization)?.DataDefinition as TabularDataDefinition)?.Fields;
            if (fields != null && fields.Any(f => f.FieldName == field && f is DateField))
                return new DateDataField(field);

            return new TextDataField(field);
        }
    }
}
