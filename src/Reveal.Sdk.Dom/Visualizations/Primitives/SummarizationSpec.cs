using System.Collections.Generic;
using System.Runtime.Serialization;

namespace Reveal.Sdk.Dom.Visualizations
{
    internal sealed class SummarizationSpec
    {
        public bool HideGrandTotalRow { get; set; }
        public bool HideGrandTotalCol { get; set; }
        public int? AdHocFields { get; set; }
        public List<IDimensionDataField> Rows { get; set; } = new List<IDimensionDataField>();
        public List<IDimensionDataField> Columns { get; set; } = new List<IDimensionDataField>();
        public List<NumberDataField> Values { get; set; } = new List<NumberDataField>();
        public List<AdHocExpandedElement> AdHocExpandedElements { get; set; } = new List<AdHocExpandedElement>();

        [OnDeserialized]
        private void OnDeserialized(StreamingContext context)
        {
            // Like Reveal, leave out the fields of a type the DataFieldConverter skipped.
            Rows?.RemoveAll(field => field == null);
            Columns?.RemoveAll(field => field == null);
        }
    }
}
