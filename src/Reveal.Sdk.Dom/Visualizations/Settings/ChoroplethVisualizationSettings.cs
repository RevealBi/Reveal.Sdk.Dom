using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using Reveal.Sdk.Dom.Core.Constants;
using System.Collections.Generic;

namespace Reveal.Sdk.Dom.Visualizations.Settings
{
    public sealed class ChoroplethVisualizationSettings : MapVisualizationSettingsBase
    {
        public ChoroplethVisualizationSettings()
        {
            SchemaTypeName = SchemaTypeNames.ChoroplethMapVisualizationSettingsType;
            VisualizationType = VisualizationTypes.CHOROPLETH_MAP;
        }

        /// <summary>
        /// Gets or sets how the map color will be applied to regions that contain data.
        /// </summary>
        [JsonProperty("ColorizationStyle")]
        [JsonConverter(typeof(StringEnumConverter))]
        public MapColorStyle ColorStyle { get; set; } = MapColorStyle.RangeOfValues;

        /// <summary>
        /// Gets or sets whether labels will be displayed on the regions.
        /// </summary>
        [JsonProperty]
        [JsonConverter(typeof(StringEnumConverter))]
        public MapLabelVisibility LabelVisibility { get; set; } = MapLabelVisibility.HasValues;

        /// <summary>
        /// Gets or sets whether the labels are displayed as abbrevaited geographical names, or as values.
        /// </summary>
        [JsonProperty]
        [JsonConverter(typeof(StringEnumConverter))]
        public MapLabelStyle LabelStyle { get; set; } = MapLabelStyle.LocationAbbreviation;
        
        /// <summary>
        /// Gets or sets the language locale to use for the map.
        /// </summary>
        [JsonProperty]
        [JsonConverter(typeof(StringEnumConverter))]
        public MapDataLocale DataLocale { get; set; } = MapDataLocale.English;

        // The map of each drill-down level, as the Reveal editor writes it. Not modeled yet: kept as written.
        internal List<string> Regions { get; set; }

        // The editor starts the list over with the new region when the region changes, and Reveal uses
        // the region when the list is missing, so a list that no longer starts with it is left out.
        [JsonProperty("Regions", ObjectCreationHandling = ObjectCreationHandling.Replace)]
        internal List<string> WrittenRegions
        {
            get => Regions != null && Regions.Count > 0 && Regions[0] == Region ? Regions : null;
            set => Regions = value;
        }
    }
}
