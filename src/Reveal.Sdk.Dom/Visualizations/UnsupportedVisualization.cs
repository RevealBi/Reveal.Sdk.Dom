using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Reveal.Sdk.Dom.Core;
using Reveal.Sdk.Dom.Core.Serialization.Converters;
using Reveal.Sdk.Dom.Data;
using Reveal.Sdk.Dom.Filters;
using System.Collections.Generic;

namespace Reveal.Sdk.Dom.Visualizations
{
    /// <summary>
    /// A visualization of a loaded dashboard that the library can't read, such as a kind of visualization or a setting it
    /// doesn't support. It keeps the visualization's JSON as it was read and saves it back unchanged, so the rest of the
    /// dashboard can still be loaded, edited and saved. Its position, size and title can be changed; its data can't.
    /// </summary>
    [JsonConverter(typeof(UnsupportedVisualizationConverter))]
    public sealed class UnsupportedVisualization : IVisualization, IParentDocument
    {
        internal UnsupportedVisualization(JObject json, string reason)
        {
            Json = json;
            Reason = reason;
        }

        /// <summary>
        /// The visualization's JSON, which is saved as it is.
        /// </summary>
        internal JObject Json { get; }

        /// <summary>
        /// Gets why the library couldn't read the visualization.
        /// </summary>
        public string Reason { get; }

        public string Id
        {
            get => Json.Value<string>("Id");
            set => SetString("Id", value);
        }

        public string Title
        {
            get => Json.Value<string>("Title");
            set => SetString("Title", value);
        }

        public string Description
        {
            get => Json.Value<string>("Description");
            set => SetString("Description", value);
        }

        public string BackgroundColor
        {
            get => Json.Value<string>("CustomBackgroundColor");
            set => SetString("CustomBackgroundColor", value);
        }

        public bool IsTitleVisible
        {
            get => Json.Value<bool?>("IsTitleVisible") ?? true;
            set => Json["IsTitleVisible"] = value;
        }

        public int ColumnSpan
        {
            get => Json.Value<int?>("ColumnSpan") ?? 0;
            set => Json["ColumnSpan"] = value;
        }

        public int RowSpan
        {
            get => Json.Value<int?>("RowSpan") ?? 0;
            set => Json["RowSpan"] = value;
        }

        // Leaves out a null value, as the other visualizations do when saved.
        void SetString(string name, string value)
        {
            if (value == null)
                Json.Remove(name);
            else
                Json[name] = value;
        }

        public ChartType ChartType => ChartType.Unknown;

        /// <summary>
        /// Always null: the library doesn't model the data of a visualization it can't read.
        /// </summary>
        public IDataDefinition DataDefinition => null;

        /// <summary>
        /// Always empty: the visualization's filters are kept as they were read.
        /// </summary>
        public List<VisualizationFilter> Filters
        {
            get => new List<VisualizationFilter>();
            set { }
        }

        /// <summary>
        /// Always empty: the visualization's filter bindings are kept as they were read.
        /// </summary>
        public List<Binding> FilterBindings
        {
            get => new List<Binding>();
            set { }
        }

        RdashDocument IParentDocument.Document { get; set; }

        /// <summary>
        /// Always null: the library doesn't model the data of a visualization it can't read.
        /// </summary>
        public DataSourceItem GetDataSourceItem() => null;
    }
}
