using Newtonsoft.Json.Linq;
using Reveal.Sdk.Dom.Data;
using Reveal.Sdk.Dom.Visualizations;
using System;
using System.Collections.Generic;
using Xunit;

namespace Reveal.Sdk.Dom.Tests.Visualizations.Settings;

public class ChartLegendFixture
{
    // The charts the Reveal editor shows the legend settings for.
    public static IEnumerable<object[]> Charts => new List<object[]>
    {
        new object[] { typeof(ColumnChartVisualization) }, new object[] { typeof(LineChartVisualization) },
        new object[] { typeof(TimeSeriesVisualization) }, new object[] { typeof(ComboChartVisualization) },
        new object[] { typeof(ScatterVisualization) }, new object[] { typeof(BubbleVisualization) },
        new object[] { typeof(RadialVisualization) }, new object[] { typeof(PieChartVisualization) },
        new object[] { typeof(DoughnutChartVisualization) }, new object[] { typeof(FunnelChartVisualization) },
    };

    private static RdashDocument Chart(Type type)
    {
        var source = new DataSourceItemFactory().Create(DataSourceType.REST, "", "")
            .SetFields(new List<IField> { new TextField("Category"), new NumberField("Amount") });
        var document = new RdashDocument();
        document.Visualizations.Add((IVisualization)Activator.CreateInstance(type, source));
        return document;
    }

    private static object Settings(IVisualization visualization) =>
        visualization.GetType().GetProperty("Settings").GetValue(visualization);

    private static JToken SettingsJson(string json) => JObject.Parse(json)["Widgets"][0]["VisualizationSettings"];

    [Theory]
    [MemberData(nameof(Charts))]
    public void ToJsonString_LeavesLegendPositionOut_ByDefault(Type type)
    {
        // Act
        var settings = SettingsJson(Chart(type).ToJsonString());

        // Assert
        Assert.Null(settings["LegendLocation"]);
        Assert.Null(settings["LegendHorizontalAlignment"]);
    }

    [Theory]
    [MemberData(nameof(Charts))]
    public void LoadFromJson_KeepsLegendPosition_WhenSetInCode(Type type)
    {
        // Arrange
        var document = Chart(type);
        var settings = Settings(document.Visualizations[0]);
        settings.GetType().GetProperty("LegendLocation").SetValue(settings, LegendLocation.Bottom);
        settings.GetType().GetProperty("LegendAlignment").SetValue(settings, LegendAlignment.Center);

        // Act
        var json = document.ToJsonString();
        var loaded = Settings(RdashDocument.LoadFromJson(json).Visualizations[0]);

        // Assert
        Assert.Equal("Bottom", (string)SettingsJson(json)["LegendLocation"]);
        Assert.Equal("Center", (string)SettingsJson(json)["LegendHorizontalAlignment"]);
        Assert.Equal(LegendLocation.Bottom, loaded.GetType().GetProperty("LegendLocation").GetValue(loaded));
        Assert.Equal(LegendAlignment.Center, loaded.GetType().GetProperty("LegendAlignment").GetValue(loaded));
    }

    [Theory]
    [MemberData(nameof(Charts))]
    public void LoadFromJson_KeepsLegendPosition_WhenSetInTheEditor(Type type)
    {
        // Arrange
        var json = JObject.Parse(Chart(type).ToJsonString());
        json["Widgets"][0]["VisualizationSettings"]["LegendLocation"] = "Bottom";
        json["Widgets"][0]["VisualizationSettings"]["LegendHorizontalAlignment"] = "Right";

        // Act
        var saved = SettingsJson(RdashDocument.LoadFromJson(json.ToString()).ToJsonString());

        // Assert
        Assert.Equal("Bottom", (string)saved["LegendLocation"]);
        Assert.Equal("Right", (string)saved["LegendHorizontalAlignment"]);
    }
}
