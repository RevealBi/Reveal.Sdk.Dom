using Newtonsoft.Json;
using Reveal.Sdk.Dom.Core.Serialization.Converters;
using Reveal.Sdk.Dom.Data;
using Reveal.Sdk.Dom.Visualizations.Settings;
using Reveal.Sdk.Dom.Visualizations.VisualizationSpecs;
using System.Collections.Generic;

namespace Reveal.Sdk.Dom.Visualizations
{
    /// <summary>
    /// The base class of the visualizations that plot values by category, such as column, bar, line and area charts.
    /// </summary>
    /// <typeparam name="TSettings">The type of the visualization's settings.</typeparam>
    public abstract class CategoryVisualizationBase<TSettings> : Visualization<TSettings>, ILabels, IValues, ICategory, IFixedLines
        where TSettings : ChartVisualizationSettingsBase, new()
    {
        /// <summary>
        /// Creates a visualization with no title over a data source item.
        /// </summary>
        /// <param name="dataSourceItem">The data source item the visualization gets its data from.</param>
        protected CategoryVisualizationBase(DataSourceItem dataSourceItem) : this(null, dataSourceItem) { }

        /// <summary>
        /// Creates a visualization with a title over a data source item.
        /// </summary>
        /// <param name="title">The visualization's title.</param>
        /// <param name="dataSourceItem">The data source item the visualization gets its data from.</param>
        protected CategoryVisualizationBase(string title, DataSourceItem dataSourceItem) : base(title, dataSourceItem) { }

        /// <summary>
        /// Gets the columns whose values label the categories along the axis.
        /// </summary>
        [JsonIgnore]
        public List<DimensionColumn> Labels { get { return VisualizationDataSpec.Rows; } }

        /// <summary>
        /// Gets the columns whose values are plotted.
        /// </summary>
        [JsonIgnore]
        public List<MeasureColumn> Values { get { return VisualizationDataSpec.Values; } }

        /// <summary>
        /// Gets or sets the column that splits each value into one series per value of the column.
        /// </summary>
        [JsonIgnore]
        public DimensionColumn Category
        {
            get { return VisualizationDataSpec.Category; }
            set { VisualizationDataSpec.Category = value; }
        }

        /// <summary>
        /// Gets the fixed lines, such as a constant or a statistic of a value, drawn across the chart.
        /// </summary>
        [JsonIgnore]
        public List<IFixedLine> FixedLines { get { return VisualizationDataSpec.FixedLines; } }

        [JsonProperty(Order = 7)]
        [JsonConverter(typeof(CategoryVisualizationDataSpecConverter))]
        internal CategoryVisualizationDataSpec VisualizationDataSpec { get; set; } = new CategoryVisualizationDataSpec();
    }
}