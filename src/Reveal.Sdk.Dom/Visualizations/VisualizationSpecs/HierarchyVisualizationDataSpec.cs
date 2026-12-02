using System.Collections.Generic;
using System.Linq;

namespace Reveal.Sdk.Dom.Visualizations.VisualizationSpecs
{
    internal class HierarchyVisualizationDataSpec : VisualizationDataSpec
    {
		public int? AdHocFields { get; set; }
		// Reveal migrates a format 0 hierarchy when it loads a document older than 7, and that migration never ends on a Week row.
		// Reveal itself saves a hierarchy that starts with a Week date as format 1, so write it that way.
		public int FormatVersion
		{
			get => _formatVersion == 0 && (Rows.FirstOrDefault()?.DataField as DateDataField)?.AggregationType == DateAggregationType.Week ? 1 : _formatVersion;
			set => _formatVersion = value;
		}
		public List<AdHocExpandedElement> AdHocExpandedElements { get; set; } = new List<AdHocExpandedElement>();
		public List<DimensionColumn> Rows { get; set; } = new List<DimensionColumn>();

		private int _formatVersion;
	}
}
