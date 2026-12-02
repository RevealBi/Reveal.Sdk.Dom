using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using Reveal.Sdk.Dom.Core.Constants;

namespace Reveal.Sdk.Dom.Visualizations.Settings
{
    public sealed class AssetVisualizationSettings : VisualizationSettings
    {
        public AssetVisualizationSettings()
        {
            SchemaTypeName = SchemaTypeNames.AssetVisualizationSettingsType;
            VisualizationType = VisualizationTypes.IMAGE;
        }

        /// <summary>
        /// Gets or sets how the image is sized to fit the visualization.
        /// </summary>
        [JsonConverter(typeof(StringEnumConverter))]
        public ContentMode ContentMode { get; set; } = ContentMode.AspectFit;

        /// <summary>
        /// Gets or sets a value indicating whether the image can be zoomed.
        /// </summary>
        public bool ZoomEnabled { get; set; }
    }
}
