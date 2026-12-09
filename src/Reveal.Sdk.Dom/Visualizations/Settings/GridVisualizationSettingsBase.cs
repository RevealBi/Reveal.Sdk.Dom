using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using System.Collections.Generic;

namespace Reveal.Sdk.Dom.Visualizations.Settings
{
    public abstract class GridVisualizationSettingsBase : VisualizationSettings
    {
        protected GridVisualizationSettingsBase() { }

        /// <summary>
        /// Gets or sets the appearance and behavior settings for individual grid columns.
        /// A column is identified by its rendered column name.
        /// </summary>
        [JsonProperty("VisualizationColumns")]
        public List<GridColumnSettings> ColumnSettings { get; set; } = new List<GridColumnSettings>();

        /// <summary>
        /// Gets or sets the HideGrandTotals setting that Reveal writes on grid, pivot and sparkline settings. Reveal reads it only when
        /// migrating a legacy XMLA grid, which it turns into a pivot, so it doesn't show or hide totals: it is kept so a load and save
        /// doesn't drop it. A grid's summary row comes from <see cref="GridVisualizationSettings.SummarizedColumns"/>, and a pivot's
        /// totals from <see cref="PivotVisualizationSettings.ShowGrandTotals"/>.
        /// </summary>
        [JsonProperty("HideGrandTotals")]
        public bool HideGrandTotals { get; set; } = false;

        /// <summary>
        /// Gets or sets the alignment of text in a date field.
        /// </summary>
        [JsonIgnore]
        public Alignment DateFieldAlignment
        {
            get { return Style.DateAlignment; }
            set { Style.DateAlignment = value; }
        }

        /// <summary>
        /// Gets or set the size of the font
        /// </summary>
        [JsonConverter(typeof(StringEnumConverter))]
        public FontSize FontSize { get; set; } = FontSize.Small;

        /// <summary>
        /// Gets or sets the alignment of text in a number field.
        /// </summary>
        [JsonIgnore]
        public Alignment NumericFieldAlignment
        {
            get { return Style.NumericAlignment; }
            set { Style.NumericAlignment = value; }
        }

        /// <summary>
        /// Gets or sets the alignment of text in a text field.
        /// </summary>
        [JsonIgnore]
        public Alignment TextFieldAlignment 
        {
            get { return Style.TextAlignment; }
            set { Style.TextAlignment = value; }
        }

        [JsonProperty]
        internal GridVisualizationStyle Style { get; set; } = new GridVisualizationStyle();
    }
}
