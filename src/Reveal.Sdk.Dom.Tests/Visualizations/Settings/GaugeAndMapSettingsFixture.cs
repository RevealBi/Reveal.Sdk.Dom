using Newtonsoft.Json.Linq;
using Reveal.Sdk.Dom.Data;
using Reveal.Sdk.Dom.Visualizations;
using System;
using System.Collections.Generic;
using Xunit;

namespace Reveal.Sdk.Dom.Tests.Visualizations.Settings;

public class GaugeAndMapSettingsFixture
{
    public static IEnumerable<object[]> Gauges => new List<object[]>
    {
        new object[] { typeof(LinearGaugeVisualization) }, new object[] { typeof(CircularGaugeVisualization) }, new object[] { typeof(BulletGraphVisualization) },
    };

    private static RdashDocument Document(Type type)
    {
        var source = new DataSourceItemFactory().Create(DataSourceType.REST, "", "")
            .SetFields(new List<IField> { new TextField("State"), new NumberField("Amount") });
        var document = new RdashDocument();
        document.Visualizations.Add((IVisualization)Activator.CreateInstance(type, source));
        return document;
    }

    private static JToken SettingsJson(string json) => JObject.Parse(json)["Widgets"][0]["VisualizationSettings"];

    private static string RoundTrip(JObject json) => RdashDocument.LoadFromJson(json.ToString()).ToJsonString();

    [Theory]
    [MemberData(nameof(Gauges))]
    public void ToJsonString_LeavesSingleValueFormattingEnabledOut_ByDefault(Type type)
    {
        // Act
        var settings = SettingsJson(Document(type).ToJsonString());

        // Assert
        Assert.Null(settings["SingleValueFormattingEnabled"]);
    }

    [Theory]
    [MemberData(nameof(Gauges))]
    public void LoadFromJson_KeepsSingleValueFormattingEnabled_WhenTurnedOffInTheEditor(Type type)
    {
        // Arrange
        var json = JObject.Parse(Document(type).ToJsonString());
        json["Widgets"][0]["VisualizationSettings"]["SingleValueFormattingEnabled"] = false;

        // Act
        var settings = SettingsJson(RoundTrip(json));

        // Assert
        Assert.False((bool)settings["SingleValueFormattingEnabled"]);
    }

    [Theory]
    [MemberData(nameof(Gauges))]
    public void LoadFromJson_KeepsSingleValueFormattingEnabled_WithoutAddingConditionalFormattingToTheValue(Type type)
    {
        // Arrange: a gauge with a bound value and the flag on, as the editor writes most gauges
        var document = Document(type);
        ((IValues)document.Visualizations[0]).SetValue("Amount");
        var json = JObject.Parse(document.ToJsonString());
        json["Widgets"][0]["VisualizationSettings"]["SingleValueFormattingEnabled"] = true;

        // Act
        var saved = JObject.Parse(RoundTrip(json));

        // Assert
        var widget = saved["Widgets"][0];
        Assert.True((bool)widget["VisualizationSettings"]["SingleValueFormattingEnabled"]);
        Assert.Equal(3, ((JArray)widget["VisualizationSettings"]["GaugeBands"]).Count);
        Assert.Null(widget["VisualizationDataSpec"]["Value"][0]["SummarizationField"]["ConditionalFormatting"]);
    }

    private static JObject Choropleth(string map, params string[] regions)
    {
        var json = JObject.Parse(Document(typeof(ChoroplethVisualization)).ToJsonString());
        json["Widgets"][0]["VisualizationSettings"]["Region"] = map;
        json["Widgets"][0]["VisualizationSettings"]["Regions"] = new JArray(regions);
        return json;
    }

    [Fact]
    public void ToJsonString_LeavesRegionsOut_ByDefault()
    {
        // Arrange
        var document = Document(typeof(ChoroplethVisualization));
        ((ChoroplethVisualization)document.Visualizations[0]).Map = "USA States";

        // Act
        var settings = SettingsJson(document.ToJsonString());

        // Assert
        Assert.Null(settings["Regions"]);
    }

    [Fact]
    public void LoadFromJson_KeepsRegions_WhenWrittenByTheEditor()
    {
        // Act
        var settings = SettingsJson(RoundTrip(Choropleth("USA States", "USA States")));

        // Assert
        Assert.Equal(new[] { "USA States" }, settings["Regions"].ToObject<string[]>());
    }

    [Fact]
    public void ToJsonString_LeavesRegionsOut_WhenTheyNoLongerStartWithTheMap()
    {
        // Arrange: Reveal uses the map when the regions are missing
        var document = RdashDocument.LoadFromJson(Choropleth("USA States", "USA States").ToString());
        ((ChoroplethVisualization)document.Visualizations[0]).Map = "WorldCountries";

        // Act
        var settings = SettingsJson(document.ToJsonString());

        // Assert
        Assert.Equal("WorldCountries", (string)settings["Region"]);
        Assert.Null(settings["Regions"]);
    }
}
