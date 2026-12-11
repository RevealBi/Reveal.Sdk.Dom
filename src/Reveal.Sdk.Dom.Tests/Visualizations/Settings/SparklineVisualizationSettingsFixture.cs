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

public class SparklineVisualizationSettingsFixture
{
    [Fact]
    public void Constructor_FieldsHaveDefaultValues_WhenInstanceIsCreated()
    {
        // Act
        var settings = new SparklineVisualizationSettings();

        // Assert
        Assert.Equal(SchemaTypeNames.SparklineVisualizationSettingsType, settings.SchemaTypeName);
        Assert.Equal(VisualizationTypes.SPARKLINE, settings.VisualizationType);
        Assert.Empty(settings.ColumnSettings);
        Assert.False(settings.HideGrandTotals);
        Assert.Equal(SparklineChartType.Line, settings.ChartType);
        Assert.True(settings.ShowLastTwoValues);
        Assert.True(settings.ShowDifference);
        Assert.False(settings.PositiveIsRed);
    }

    [Fact]
    public void ToJsonString_GeneratesCorrectJson_WhenSerialized()
    {
        // Arrange
        var expectedJson =
            """
            {
              "_type" : "SparklineVisualizationSettingsType",
              "ChartType" : "Line",
              "PositiveIsRed" : true,
              "ShowLastTwoValues" : false,
              "ShowDifference" : false,
              "FontSize" : "Medium",
              "VisualizationColumns" : [],
              "HideGrandTotals" : false,
              "Style" : {
                "FixedLeftColumns" : false,
                "TextAlignment" : "Inherit",
                "NumericAlignment" : "Inherit",
                "DateAlignment" : "Inherit"
              },
              "VisualizationType" : "SPARKLINE"
            }
            """;

        var settings = new SparklineVisualizationSettings
        {
            _visualizationDataSpec = new SparklineVisualizationDataSpec()
            {
                IndicatorType = IndicatorVisualizationType.MonthToDatePreviousMonth
            },
            ChartType = SparklineChartType.Line,
            ShowLastTwoValues = false,
            ShowDifference = false,
            PositiveIsRed = true,
            AggregationType = SparklineAggregationType.Days,
            FontSize = FontSize.Medium,
            NumberOfPeriods = 5,
        };

        // Act
        var actualJson = settings.ToJsonString();
        var expectedJObject = JObject.Parse(expectedJson);
        var actualJObject = JObject.Parse(actualJson);

        // Assert
        JsonAssert.Equal(expectedJObject, actualJObject);
    }
    
    [Theory]
    [InlineData(IndicatorVisualizationType.LastDays, SparklineAggregationType.Days)]
    [InlineData(IndicatorVisualizationType.LastMonths, SparklineAggregationType.Months)]
    [InlineData(IndicatorVisualizationType.LastYears, SparklineAggregationType.Years)]
    internal void AggregationType_SetAndGet_ConvertsValuesCorrectly(
        IndicatorVisualizationType indicatorType,
        SparklineAggregationType expectedAggregationType)
    {
        // Arrange
        var settings = new SparklineVisualizationSettings
        {
            _visualizationDataSpec = new SparklineVisualizationDataSpec
            {
                IndicatorType = indicatorType
            }
        };

        // Act
        var aggregationType = settings.AggregationType;

        // Assert
        Assert.Equal(expectedAggregationType, aggregationType);
    }

    [Theory]
    [InlineData(SparklineAggregationType.Days, IndicatorVisualizationType.LastDays)]
    [InlineData(SparklineAggregationType.Months, IndicatorVisualizationType.LastMonths)]
    [InlineData(SparklineAggregationType.Years, IndicatorVisualizationType.LastYears)]
    internal void AggregationType_SetAndGet_UpdatesVisualizationDataSpec(
        SparklineAggregationType aggregationType,
        IndicatorVisualizationType expectedIndicatorType)
    {
        // Arrange
        var settings = new SparklineVisualizationSettings
        {
            _visualizationDataSpec = new SparklineVisualizationDataSpec()
        };

        // Act
        settings.AggregationType = aggregationType;

        // Assert
        Assert.Equal(expectedIndicatorType, settings._visualizationDataSpec.IndicatorType);
    }

    [Fact]
    public void NumberOfPeriods_SetAndGet_UpdatesVisualizationDataSpec()
    {
        // Arrange
        var settings = new SparklineVisualizationSettings
        {
            _visualizationDataSpec = new SparklineVisualizationDataSpec()
        };

        // Act
        settings.NumberOfPeriods = 10;

        // Assert
        Assert.Equal(10, settings.NumberOfPeriods);
        Assert.Equal(10, settings._visualizationDataSpec.NumberOfPeriods);
    }
    
    [Theory]
    [InlineData(IndicatorVisualizationType.LastDays, SparklineAggregationType.Days)]
    [InlineData(IndicatorVisualizationType.LastMonths, SparklineAggregationType.Months)]
    [InlineData(IndicatorVisualizationType.LastYears, SparklineAggregationType.Years)]
    [InlineData((IndicatorVisualizationType)99, SparklineAggregationType.Years)]
    internal void ConvertIndicatorVisualizationTypeToSparklineAggregationType_MapsCorrectly_WhenCalled(
        IndicatorVisualizationType inputType, 
        SparklineAggregationType expectedOutputType)
    {
        // Arrange
        var settings = new SparklineVisualizationSettings
        {
            _visualizationDataSpec = new SparklineVisualizationDataSpec()
        };

        // Act
        var result = settings.ConvertIndicatorVisualizationTypeToSparklineAggregationType(inputType);

        // Assert
        Assert.Equal(expectedOutputType, result);
    }

    [Theory]
    [InlineData(SparklineAggregationType.Days, IndicatorVisualizationType.LastDays)]
    [InlineData(SparklineAggregationType.Months, IndicatorVisualizationType.LastMonths)]
    [InlineData(SparklineAggregationType.Years, IndicatorVisualizationType.LastYears)]
    [InlineData((SparklineAggregationType)99, IndicatorVisualizationType.LastYears)]
    internal void ConvertSparklineAggregationTypeToIndicatorVisualizationType_MapsCorrectly_WhenCalled(
        SparklineAggregationType inputType, 
        IndicatorVisualizationType expectedOutputType)
    {
        // Arrange
        var settings = new SparklineVisualizationSettings
        {
            _visualizationDataSpec = new SparklineVisualizationDataSpec()
        };

        // Act
        var result = settings.ConvertSparklineAggregationTypeToIndicatorVisualizationType(inputType);

        // Assert
        Assert.Equal(expectedOutputType, result);
    }

    [Fact]
    public void HideGrandTotals_IsSerializedAsHideGrandTotals()
    {
        // Arrange
        var settings = new SparklineVisualizationSettings { HideGrandTotals = true };

        // Act
        var actualJson = JObject.Parse(settings.ToJsonString());

        // Assert
        Assert.True(actualJson["HideGrandTotals"].Value<bool>());
    }

    [Fact]
    public void HideGrandTotals_IsRead_WhenDeserialized()
    {
        // Act
        var settings = JsonConvert.DeserializeObject<SparklineVisualizationSettings>("""{ "HideGrandTotals": true }""");

        // Assert
        Assert.True(settings.HideGrandTotals);
    }

    [Fact]
    public void HideGrandTotals_IsKept_WhenDocumentIsLoadedAndSaved()
    {
        // Arrange
        var dataSourceItem = new DataSourceItem("Orders", new DataSource())
            .SetFields(new List<IField> { new DateField("OrderDate"), new TextField("Country"), new NumberField("Freight") });
        var document = new RdashDocument("Sparkline");
        document.Visualizations.Add(new SparklineVisualization("Orders", dataSourceItem)
            .SetDate("OrderDate").SetValue("Freight").SetCategory("Country"));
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
