using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Reveal.Sdk.Dom.Core.Constants;
using Reveal.Sdk.Dom.Data;
using Reveal.Sdk.Dom.Visualizations;
using Reveal.Sdk.Dom.Visualizations.Settings;
using Reveal.Sdk.Dom.Visualizations.VisualizationSpecs;
using Xunit;

namespace Reveal.Sdk.Dom.Tests.Visualizations.Settings;

public class PivotVisualizationSettingsFixture
{
    [Fact]
    public void Constructor_FieldsHaveDefaultValues_WhenInstanceIsCreated()
    {
        // Act
        var settings = new PivotVisualizationSettings();

        // Assert
        Assert.Equal(SchemaTypeNames.PivotVisualizationSettingsType, settings.SchemaTypeName);
        Assert.Equal(VisualizationTypes.PIVOT, settings.VisualizationType);
        Assert.Empty(settings.ColumnSettings);
        Assert.False(settings.HideGrandTotals);
        Assert.Null(settings._visualizationDataSpec);
    }

    [Fact]
    public void ToJsonString_GeneratesCorrectJson_WhenSerialized()
    {
        // Arrange
        var expectedJson =
            """
            {
              "_type" : "PivotVisualizationSettingsType",
              "FontSize" : "Large",
              "VisualizationColumns" : [],
              "HideGrandTotals" : false,
              "Style" : {
                "FixedLeftColumns" : false,
                "TextAlignment" : "Center",
                "NumericAlignment" : "Right",
                "DateAlignment" : "Left"
              },
              "VisualizationType" : "PIVOT"
            }
            """;

        var settings = new PivotVisualizationSettings
        {
            _visualizationDataSpec = new PivotVisualizationDataSpec(),
            FontSize = FontSize.Large,
            Style = new GridVisualizationStyle
            {
                FixedLeftColumns = false,
                TextAlignment = Alignment.Center,
                NumericAlignment = Alignment.Right,
                DateAlignment = Alignment.Left
            },
            ShowGrandTotals = true,
        };

        // Act
        var actualJson = settings.ToJsonString();
        var expectedJObject = JObject.Parse(expectedJson);
        var actualJObject = JObject.Parse(actualJson);

        // Assert
        JsonAssert.Equal(expectedJObject, actualJObject);
    }

    [Fact]
    public void ShowGrandTotals_SetAndGet_UpdatesVisualizationDataSpec()
    {
        // Arrange
        var settings = new PivotVisualizationSettings();
        settings._visualizationDataSpec = new PivotVisualizationDataSpec();

        // Act
        settings.ShowGrandTotals = true;

        // Assert
        Assert.True(settings.ShowGrandTotals);
        Assert.True(settings._visualizationDataSpec.ShowGrandTotals);
    }

    [Fact]
    public void HideGrandTotals_IsSerializedAsHideGrandTotals()
    {
        // Arrange
        var settings = new PivotVisualizationSettings { HideGrandTotals = true };

        // Act
        var actualJson = JObject.Parse(settings.ToJsonString());

        // Assert
        Assert.True(actualJson["HideGrandTotals"].Value<bool>());
    }

    [Fact]
    public void HideGrandTotals_IsRead_WhenDeserialized()
    {
        // Act
        var settings = JsonConvert.DeserializeObject<PivotVisualizationSettings>("""{ "HideGrandTotals": true }""");

        // Assert
        Assert.True(settings.HideGrandTotals);
    }

    [Fact]
    public void HideGrandTotals_IsKept_WhenDocumentIsLoadedAndSaved()
    {
        // Arrange
        var dataSourceItem = new DataSourceItem("Orders", new DataSource())
            .SetFields(new List<IField> { new TextField("Country"), new NumberField("Freight") });
        var document = new RdashDocument("Pivot");
        document.Visualizations.Add(new PivotVisualization("Orders", dataSourceItem).SetRows("Country").SetValues("Freight"));
        var json = JObject.Parse(document.ToJsonString());
        json["Widgets"][0]["VisualizationSettings"]["HideGrandTotals"] = true;

        // Act
        var saved = JObject.Parse(RdashDocument.LoadFromJson(json.ToString()).ToJsonString());

        // Assert
        var hideGrandTotals = saved["Widgets"][0]["VisualizationSettings"]["HideGrandTotals"];
        Assert.NotNull(hideGrandTotals);
        Assert.True(hideGrandTotals.Value<bool>());
    }
}
