using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Reveal.Sdk.Dom.Core.Constants;
using Reveal.Sdk.Dom.Visualizations;
using Reveal.Sdk.Dom.Visualizations.Settings;
using Xunit;

namespace Reveal.Sdk.Dom.Tests.Visualizations.Settings;

public class ColumnChartVisualizationSettingsFixture
{
    [Fact]
    public void Constructor_FieldsHaveDefaultValues_WhenInstanceIsCreated()
    {
        // Act
        var settings = new ColumnChartVisualizationSettings();

        // Assert
        Assert.True(settings.AutomaticLabelRotation);
        Assert.Equal(RdashChartType.Column, settings.ChartType);
        Assert.Equal(SchemaTypeNames.ChartVisualizationSettingsType, settings.SchemaTypeName);
        Assert.True(settings.ShowLegend);
        Assert.False(settings.ShowTotalsInTooltip);
        Assert.Null(settings.StartColorIndex);
        Assert.False(settings.SyncAxis);
        Assert.Equal(default(TrendlineType), settings.Trendline);
        Assert.Equal(VisualizationTypes.CHART, settings.VisualizationType);
        Assert.False(settings.YAxisIsLogarithmic);
        Assert.Null(settings.YAxisMaxValue);
        Assert.Null(settings.YAxisMinValue);
        Assert.Equal(1.0, settings.ZoomLevel);
        Assert.Equal(1.0, settings.ZoomScaleHorizontal);
        Assert.Equal(1.0, settings.ZoomScaleVertical);
    }

    [Fact]
    public void ToJsonString_GeneratesCorrectJson_WhenSerialized()
    {
        // Arrange
        var expectedJson =
            """
            {
              "_type" : "ChartVisualizationSettingsType",
              "Annotations" : [],
              "CategoryAxisGap": 0.4,
              "CategoryAxisOverlap": -0.2,
              "ShowTotalsInTooltip" : false,
              "TrendlineType" : "None",
              "AutomaticLabelRotation" : true,
              "SyncAxisVisibleRange" : false,
              "ZoomScaleHorizontal" : 1.0,
              "ZoomScaleVertical" : 1.0,
              "LeftAxisLogarithmic" : false,
              "LeftAxisMinValue" : null,
              "LeftAxisMaxValue" : null,
              "AxisTitlesMode" : "None",
              "GridLinesMode" : "None",
              "ShowLegends" : true,
              "LegendLocation" : null,
              "LegendHorizontalAlignment" : null,
              "BrushOffsetIndex" : null,
              "ChartType" : "Column",
              "VisualizationType" : "CHART"
            }
            """;

        var settings = new ColumnChartVisualizationSettings();

        // Act
        var actualJson = JsonConvert.SerializeObject(settings);
        var expectedJObject = JObject.Parse(expectedJson);
        var actualJObject = JObject.Parse(actualJson);

        // Assert
        JsonAssert.Equal(expectedJObject, actualJObject);
    }
}