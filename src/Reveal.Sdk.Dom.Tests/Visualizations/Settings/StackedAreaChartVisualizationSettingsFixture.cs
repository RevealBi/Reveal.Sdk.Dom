using Newtonsoft.Json.Linq;
using Reveal.Sdk.Dom.Visualizations;
using Reveal.Sdk.Dom.Visualizations.Settings;
using Xunit;

namespace Reveal.Sdk.Dom.Tests.Visualizations.Settings;

public class StackedAreaChartVisualizationSettingsFixture
{
    [Fact]
    public void Constructor_FieldsHaveDefaultValues_WhenInstanceIsCreated()
    {
        // Act
        var settings = new StackedAreaChartVisualizationSettings();

        // Assert
        Assert.Equal(RdashChartType.StackedArea, settings.ChartType);
    }

    [Fact]
    public void ToJsonString_GeneratesCorrectJson_WhenSerialized()
    {
        // Arrange
        var expectedJson =
            """
            {
              "_type" : "ChartVisualizationSettingsType",
              "IsPercentageDistributed" : true,
              "ShowTotalsInTooltip" : true,
              "AutomaticLabelRotation" : true,
              "SyncAxisVisibleRange" : false,
              "ZoomScaleHorizontal" : 1.0,
              "ZoomScaleVertical" : 1.0,
              "LeftAxisLogarithmic" : false,
              "ShowLegends" : true,
              "ChartType" : "StackedArea",
              "VisualizationType" : "CHART",
              "AxisTitlesMode" : "None",
              "GridLinesMode" : "None",
            }
            """;

        var settings = new StackedAreaChartVisualizationSettings
        {
            IsPercentageDistributed = true,
            ShowTotalsInTooltip = true
        };

        // Act
        var actualJson = settings.ToJsonString();
        var expectedJObject = JObject.Parse(expectedJson);
        var actualJObject = JObject.Parse(actualJson);

        // Assert
        JsonAssert.Equal(expectedJObject, actualJObject);
    }
}