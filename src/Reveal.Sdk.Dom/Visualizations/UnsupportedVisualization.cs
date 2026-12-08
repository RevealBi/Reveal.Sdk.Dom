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

        /// <summary>
        /// Gets or sets the visualization's ID.
        /// </summary>
        public string Id
        {
            get => GetString("Id");
            set => SetString("Id", value);
        }

        /// <summary>
        /// Gets or sets the visualization's title.
        /// </summary>
        public string Title
        {
            get => GetString("Title");
            set => SetString("Title", value);
        }

        /// <summary>
        /// Gets or sets the visualization's description.
        /// </summary>
        public string Description
        {
            get => GetString("Description");
            set => SetString("Description", value);
        }

        /// <summary>
        /// Gets or sets the visualization's background color.
        /// </summary>
        public string BackgroundColor
        {
            get => GetString("CustomBackgroundColor");
            set => SetString("CustomBackgroundColor", value);
        }

        /// <summary>
        /// Gets or sets whether the visualization's title is shown.
        /// </summary>
        public bool IsTitleVisible
        {
            get => Json.Value<bool?>("IsTitleVisible") ?? true;
            set => Json["IsTitleVisible"] = value;
        }

        /// <summary>
        /// Gets or sets the number of columns the visualization spans in the dashboard.
        /// </summary>
        public int ColumnSpan
        {
            get => Json.Value<int?>("ColumnSpan") ?? 0;
            set => Json["ColumnSpan"] = value;
        }

        /// <summary>
        /// Gets or sets the number of rows the visualization spans in the dashboard.
        /// </summary>
        public int RowSpan
        {
            get => Json.Value<int?>("RowSpan") ?? 0;
            set => Json["RowSpan"] = value;
        }

        // Null for a value that isn't text, a number or the like, such as an object or an array, which is still saved as it was read.
        string GetString(string name) => Json[name] is JValue value ? (string)value : null;

        // Leaves out a null value, as the other visualizations do when saved.
        void SetString(string name, string value)
        {
            if (value == null)
                Json.Remove(name);
            else
                Json[name] = value;
        }

        /// <summary>
        /// Always <see cref="ChartType.Unknown"/>: the library doesn't know the kind of visualization.
        /// </summary>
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
