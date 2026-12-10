using Newtonsoft.Json;
using Reveal.Sdk.Dom.Core.Constants;
using Reveal.Sdk.Dom.Core.Serialization.Converters;
using Reveal.Sdk.Dom.Filters;
using System.Collections.Generic;
using System.Runtime.Serialization;

namespace Reveal.Sdk.Dom.Visualizations
{
    public sealed class TabularDataDefinition : DataDefinitionBase
    {
        public TabularDataDefinition()
        {
            SchemaTypeName = SchemaTypeNames.TabularDataSpecType;
        }

        //not sure what this is for yet
        [JsonProperty]
        internal bool IsTransposed { get; set; }

        // Neither Fields nor TransposedFields keeps a field's IsHidden, on purpose. Reveal recomputes TransposedFields[].IsHidden
        // from the grid columns, and pivots and charts don't use it. On a transposed widget Reveal does filter Fields by
        // IsHidden before transposing, so a hidden row comes back after a load and save. The editor hides every field in
        // Fields, which works the same as hiding none, so only hand-written dashboards lose that, and the DOM accepts it.
        // See RevealBi/Reveal.Sdk.Dom#440 and RevealBi/revealbi-dom#73.
        [JsonProperty]
        public List<IField> Fields { get; internal set; } = new List<IField>();

        //not sure what this is for yet
        [JsonProperty]
        internal List<IField> TransposedFields { get; set; } = new List<IField>();

        //this is used as visualization filters. 
        //todo: let's find a better way to expose this
        [JsonProperty]
        internal List<VisualizationFilter> QuickFilters { get; set; } = new List<VisualizationFilter>();

        //not sure what this is for yet
        [JsonProperty]
        internal SummarizationSpec SummarizationSpec { get; set; }

        //used when joining tables from multiple data sources
        [JsonProperty("AdditionalTables")]
        internal List<JoinTable> JoinTables { get; set; } = new List<JoinTable>();

        //not sure what this is for yet
        [JsonProperty]
        internal List<ServiceAdditionalTable> ServiceAdditionalTables { get; set; } = new List<ServiceAdditionalTable>();

        /// <summary>
        /// Gets or sets the order of the field list the Reveal editor shows for this data. Asc by default.
        /// </summary>
        [JsonConverter(typeof(SortingTypeConverter))]
        public SortingType FieldListSorting { get; set; } = SortingType.Asc;

        [OnDeserializing]
        internal void ReadLegacyFieldListSorting(StreamingContext context)
        {
            // Reveal reads a missing FieldListSorting as None, not as the Asc a new data spec starts with.
            FieldListSorting = SortingType.None;
        }
    }
}
