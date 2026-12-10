using Newtonsoft.Json.Linq;
using Reveal.Sdk.Dom.Core.Constants;
using Reveal.Sdk.Dom.Visualizations;
using Reveal.Sdk.Dom.Visualizations.Settings;
using Xunit;

namespace Reveal.Sdk.Dom.Tests.Visualizations.Settings;

public class AssetVisualizationSettingsFixture
{
    [Fact]
    public void Constructor_FieldsHaveDefaultValues_WhenInstanceIsCreated()
    {
        // Act
        var settings = new AssetVisualizationSettings();

        // Assert
        Assert.Equal(SchemaTypeNames.AssetVisualizationSettingsType, settings.SchemaTypeName);
        Assert.Equal(VisualizationTypes.IMAGE, settings.VisualizationType);
        Assert.Equal(ContentMode.AspectFit, settings.ContentMode);
        Assert.False(settings.ZoomEnabled);
    }

    [Fact]
    public void ToJsonString_GeneratesCorrectJson_WhenSerialized()
    {
        // Arrange
        var expectedJson =
            """
            {
              "_type": "AssetVisualizationSettingsType",
              "VisualizationType": "IMAGE",
              "ContentMode": "FullSize",
              "ZoomEnabled": true
            }
            """;

        var settings = new AssetVisualizationSettings
        {
            ContentMode = ContentMode.FullSize,
            ZoomEnabled = true
        };

        // Act
        var actualJson = settings.ToJsonString();
        var expectedJObject = JObject.Parse(expectedJson);
        var actualJObject = JObject.Parse(actualJson);

        // Assert
        JsonAssert.Equal(expectedJObject, actualJObject);
    }
}