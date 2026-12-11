using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Reveal.Sdk.Dom.Core.Serialization;
using Reveal.Sdk.Dom.Data;
using Reveal.Sdk.Dom.Filters;
using Reveal.Sdk.Dom.Visualizations;
using Reveal.Sdk.Dom.Visualizations.Settings;
using Reveal.Sdk.Dom.Visualizations.VisualizationSpecs;
using Xunit;

namespace Reveal.Sdk.Dom.Tests.Visualizations;

public class ColumnChartVisualizationFixture
{
    [Fact]
    public void Constructor_InitializesDefaultValues_WhenInstanceIsCreated()
    {
        var columnChartVisualization = new ColumnChartVisualization();

        Assert.Equal(ChartType.Column, columnChartVisualization.ChartType);
        Assert.Null(columnChartVisualization.Category);
        Assert.Equal(10, columnChartVisualization.ColumnSpan);
        Assert.Null(columnChartVisualization.DataDefinition);
        Assert.Null(columnChartVisualization.Description);
        Assert.NotNull(columnChartVisualization.Id);
        Assert.True(columnChartVisualization.IsTitleVisible);
        Assert.NotNull(columnChartVisualization.Labels);
        Assert.Empty(columnChartVisualization.Labels);
        Assert.Null(columnChartVisualization.Linker);
        Assert.Equal(20, columnChartVisualization.RowSpan);
        Assert.NotNull(columnChartVisualization.Settings);
        Assert.IsType<ColumnChartVisualizationSettings>(columnChartVisualization.Settings);
        Assert.Null(columnChartVisualization.Title);
        Assert.NotNull(columnChartVisualization.Values);
        Assert.Empty(columnChartVisualization.Values);
        Assert.NotNull(columnChartVisualization.VisualizationDataSpec);
        Assert.IsType<CategoryVisualizationDataSpec>(columnChartVisualization.VisualizationDataSpec);
    }


    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Constructor_InitializesColumnChartVisualizationWithDataSourceItem_WhenDataSourceItemIsProvided(
        bool hasTabularData)
    {
        // Arrange
        var dataSourceItem = new DataSourceItem { HasTabularData = hasTabularData };

        // Act
        var columnChartVisualization = new ColumnChartVisualization(dataSourceItem);

        // Assert
        Assert.Equal(ChartType.Column, columnChartVisualization.ChartType);
        Assert.Equal(dataSourceItem, columnChartVisualization.DataDefinition.DataSourceItem);
        Assert.Null(columnChartVisualization.Title);
        Assert.Equal(hasTabularData, columnChartVisualization.DataDefinition.DataSourceItem.HasTabularData);
        Assert.IsType(
            hasTabularData
                ? typeof(TabularDataDefinition)
                : typeof(XmlaDataDefinition),
            columnChartVisualization.DataDefinition);
    }

    [Theory]
    [InlineData("Test Title", null, null)]
    [InlineData(null, null, null)]
    [InlineData("Test Title with Data Source", true, true)]
    [InlineData("Test Title without Tabular Data", false, false)]
    public void Constructor_SetsTitleAndDataSourceItem_WhenArgumentsAreProvided(string title, bool? hasTabularData,
        bool? expectedHasTabularData)
    {
        // Arrange
        var dataSourceItem = hasTabularData.HasValue
            ? new DataSourceItem { HasTabularData = hasTabularData.Value }
            : null;
        // Act
        var columnChartVisualization = new ColumnChartVisualization(title, dataSourceItem);

        // Assert
        Assert.Equal(title, columnChartVisualization.Title);
        Assert.Equal(ChartType.Column, columnChartVisualization.ChartType);

        if (dataSourceItem == null)
        {
            Assert.Null(columnChartVisualization.DataDefinition);
        }
        else
        {
            Assert.NotNull(columnChartVisualization.DataDefinition);
            Assert.Equal(expectedHasTabularData, columnChartVisualization.DataDefinition.DataSourceItem.HasTabularData);
            Assert.IsType(
                hasTabularData.Value
                    ? typeof(TabularDataDefinition)
                    : typeof(XmlaDataDefinition),
                columnChartVisualization.DataDefinition);
        }
    }

    [Fact]
    public void ToJsonString_GeneratesCorrectJson_WhenColumnChartVisualizationIsSerialized()
    {
        // Arrange
        var expectedJson =
            """
            [ {
              "Description" : "Create Column Visualization",
              "Id" : "439a95a0-08d4-4e75-8ae8-485f55c80d22",
              "Title" : "Column",
              "IsTitleVisible" : true,
              "ColumnSpan" : 10,
              "RowSpan" : 20,
              "VisualizationSettings" : {
                "_type" : "ChartVisualizationSettingsType",
                "CategoryAxisGap": 0.4,
                "CategoryAxisOverlap": -0.2,
                "Annotations" : [],
                "ShowTotalsInTooltip" : false,
                "TrendlineType" : "LinearFit",
                "AutomaticLabelRotation" : true,
                "SyncAxisVisibleRange" : true,
                "ZoomScaleHorizontal" : 1.0,
                "ZoomScaleVertical" : 1.0,
                "LeftAxisLogarithmic" : false,
                "AxisTitlesMode" : "None",
                "GridLinesMode" : "None",
                "ShowLegends" : true,
                "ChartType" : "Column",
                "VisualizationType" : "CHART"
              },
              "DataSpec" : {
                "_type" : "TabularDataSpecType",
                "IsTransposed" : false,
                "Fields" : [ {
                  "FieldName" : "Date",
                  "FieldLabel" : "Date",
                  "UserCaption" : "Date",
                  "IsCalculated" : false,
                  "Properties" : { },
                  "Sorting" : "None",
                  "FieldType" : "Date"
                }, {
                  "FieldName" : "Paid Traffic",
                  "FieldLabel" : "Paid Traffic",
                  "UserCaption" : "Paid Traffic",
                  "IsCalculated" : false,
                  "Properties" : { },
                  "Sorting" : "None",
                  "FieldType" : "Number"
                }, {
                  "FieldName" : "Organic Traffic",
                  "FieldLabel" : "Organic Traffic",
                  "UserCaption" : "Organic Traffic",
                  "IsCalculated" : false,
                  "Properties" : { },
                  "Sorting" : "None",
                  "FieldType" : "Number"
                }, {
                  "FieldName" : "Other Traffic",
                  "FieldLabel" : "Other Traffic",
                  "UserCaption" : "Other Traffic",
                  "IsCalculated" : false,
                  "Properties" : { },
                  "Sorting" : "None",
                  "FieldType" : "Number"
                } ],
                "TransposedFields" : [ ],
                "QuickFilters" : [ ],
                "AdditionalTables" : [ ],
                "ServiceAdditionalTables" : [ ],
                "FieldListSorting" : "Asc",
                "DataSourceItem" : {
                  "_type" : "DataSourceItemType",
                  "Id" : "0c7f6ae5-776b-42e3-8a10-5afc423da76f",
                  "Title" : "Marketing Sheet",
                  "Subtitle" : "Excel Data Source Item",
                  "DataSourceId" : "__EXCEL",
                  "HasTabularData" : true,
                  "HasAsset" : false,
                  "Properties" : {
                    "Sheet" : "Marketing"
                  },
                  "Parameters" : { },
                  "ResourceItem" : {
                    "_type" : "DataSourceItemType",
                    "Id" : "41f049de-2b31-433e-99ad-82fa3b01b021",
                    "Title" : "Marketing Sheet",
                    "Subtitle" : "Excel Data Source Item",
                    "DataSourceId" : "33077d1e-19c5-44fe-b981-6765af3156a6",
                    "HasTabularData" : true,
                    "HasAsset" : false,
                    "Properties" : {
                      "Url" : "http://dl.infragistics.com/reportplus/reveal/samples/Samples.xlsx"
                    },
                    "Parameters" : { }
                  }
                },
                "Expiration" : 1440,
                "Bindings" : {
                  "Bindings" : [ ]
                }
              },
              "VisualizationDataSpec" : {
                "_type" : "CategoryVisualizationDataSpecType",
                "Values" : [ {
                  "_type" : "MeasureColumnSpecType",
                  "SummarizationField" : {
                    "_type" : "SummarizationValueFieldType",
                    "FieldLabel" : "Paid Traffic",
                    "UserCaption" : "Paid Traffic",
                    "IsHidden" : false,
                    "AggregationType" : "Sum",
                    "Sorting" : "None",
                    "IsCalculated" : false,
                    "Formatting": {
                      "_type": "NumberFormattingSpecType",
                      "CurrencySymbol": "$",
                      "DecimalDigits": 2,
                      "FormatType": "Number",
                      "MKFormat": "None",
                      "NegativeFormat": "MinusSign",
                      "ShowGroupingSeparator": false,
                      "ShowDataLabelsInChart": true,
                      "OverrideDefaultSettings": false
                    },
                    "FieldName" : "Paid Traffic"
                  }
                }, {
                  "_type" : "MeasureColumnSpecType",
                  "SummarizationField" : {
                    "_type" : "SummarizationValueFieldType",
                    "FieldLabel" : "Organic Traffic",
                    "UserCaption" : "Organic Traffic",
                    "IsHidden" : false,
                    "AggregationType" : "Sum",
                    "Sorting" : "None",
                    "IsCalculated" : false,
                    "Formatting": {
                      "_type": "NumberFormattingSpecType",
                      "CurrencySymbol": "$",
                      "DecimalDigits": 2,
                      "FormatType": "Number",
                      "MKFormat": "None",
                      "NegativeFormat": "MinusSign",
                      "ShowGroupingSeparator": false,
                      "ShowDataLabelsInChart": true,
                      "OverrideDefaultSettings": false
                    },
                    "FieldName" : "Organic Traffic"
                  }
                }, {
                  "_type" : "MeasureColumnSpecType",
                  "SummarizationField" : {
                    "_type" : "SummarizationValueFieldType",
                    "FieldLabel" : "Other Traffic",
                    "UserCaption" : "Other Traffic",
                    "IsHidden" : false,
                    "AggregationType" : "Sum",
                    "Sorting" : "None",
                    "IsCalculated" : false,
                    "Formatting": {
                      "_type": "NumberFormattingSpecType",
                      "CurrencySymbol": "$",
                      "DecimalDigits": 2,
                      "FormatType": "Number",
                      "MKFormat": "None",
                      "NegativeFormat": "MinusSign",
                      "ShowGroupingSeparator": false,
                      "ShowDataLabelsInChart": true,
                      "OverrideDefaultSettings": false
                    },
                    "FieldName" : "Other Traffic"
                  }
                } ],
                "FixedLines": [],
                "FormatVersion" : 1,
                "AdHocExpandedElements" : [ ],
                "Rows" : [ {
                  "_type" : "DimensionColumnSpecType",
                  "SummarizationField" : {
                    "_type" : "SummarizationDateFieldType",
                    "DateAggregationType" : "Month",
                    "DrillDownElements" : [ ],
                    "ExpandedItems" : [ ],
                    "FieldName" : "Date"
                  }
                }, {
                  "_type" : "DimensionColumnSpecType",
                  "SummarizationField" : {
                    "_type" : "SummarizationDateFieldType",
                    "DateAggregationType" : "Day",
                    "DrillDownElements" : [ ],
                    "ExpandedItems" : [ ],
                    "FieldName" : "Date"
                  }
                } ], "AdHocFields": 2
              }
            } ]
            """;

        var document = new RdashDocument("My Dashboard");

        var excelDataSourceItem = new RestDataSourceItem("Marketing Sheet")
        {
            Id = "0c7f6ae5-776b-42e3-8a10-5afc423da76f",
            Subtitle = "Excel Data Source Item",
            Url = "http://dl.infragistics.com/reportplus/reveal/samples/Samples.xlsx",
            IsAnonymous = true,
            ResourceItem = new DataSourceItem
            {
                Id = "41f049de-2b31-433e-99ad-82fa3b01b021",
                DataSourceId = "33077d1e-19c5-44fe-b981-6765af3156a6",
                Title = "Marketing Sheet",
                Subtitle = "Excel Data Source Item",
                HasTabularData = true,
                HasAsset = false,
                Properties = new Dictionary<string, object>
                {
                    { "Url", "http://dl.infragistics.com/reportplus/reveal/samples/Samples.xlsx" }
                }
            },
            Fields = new List<IField>
            {
                new DateField("Date"),
                new NumberField("Paid Traffic"),
                new NumberField("Organic Traffic"),
                new NumberField("Other Traffic")
            }
        };
        excelDataSourceItem.UseExcel("Marketing");

        document.Visualizations.Add(new ColumnChartVisualization("Column", excelDataSourceItem)
            {
                Id = "439a95a0-08d4-4e75-8ae8-485f55c80d22",
                IsTitleVisible = true,
                Description = "Create Column Visualization"
            }
            .SetLabel(new DateDataField("Date") { AggregationType = DateAggregationType.Month })
            .SetValues("Paid Traffic", "Organic Traffic", "Other Traffic")
            .ConfigureSettings(settings =>
            {
                settings.Trendline = TrendlineType.LinearFit;
                settings.ShowLegend = true;
                settings.ZoomLevel = 1;
                settings.AutomaticLabelRotation = true;
                settings.SyncAxis = true;
            }));

        document.Filters.Add(new DashboardDateFilter("My Date Filter", DateFilterRule.Last(1, PeriodType.Year)));

        RdashSerializer.SerializeObject(document);
        var json = document.ToJsonString();
        var actualJson = JObject.Parse(json)["Widgets"];
        var actualNormalized = JsonConvert.SerializeObject(actualJson, Formatting.Indented);
        var expectedNormalized = JArray.Parse(expectedJson).ToString(Formatting.Indented);

        // Assert
        Assert.Equal(expectedNormalized.Trim(), actualNormalized.Trim());
    }

    private static string SalesChartDashboard(string label)
    {
        var item = new RestDataSourceItem("Sales") { Url = "https://example.com/sales", Fields = new List<IField> { new DateField("Date"), new TextField("Region"), new NumberField("Amount") } };
        var document = new RdashDocument("Sales");
        document.Visualizations.Add(new ColumnChartVisualization("Sales", item).SetLabel(label).SetValue("Amount"));
        return document.ToJsonString();
    }

    [Fact]
    public void Load_ReadsAChartWithOnlyValues_SavedWithAPivotSpec()
    {
        // Reveal saves a chart with only values ("Totals Only") with a pivot spec.
        var json = JObject.Parse(SalesChartDashboard("Region"));
        var spec = (JObject)json["Widgets"][0]["VisualizationDataSpec"];
        spec["_type"] = "PivotVisualizationDataSpecType";
        spec["Columns"] = new JArray();
        spec["ShowGrandTotals"] = true;

        var document = RdashDocument.LoadFromJson(json.ToString());

        var chart = Assert.IsType<ColumnChartVisualization>(document.Visualizations[0]);
        Assert.Equal("Region", chart.Labels.Single().DataField.FieldName);
        Assert.Equal("Amount", chart.Values.Single().DataField.FieldName);
        var saved = JObject.Parse(document.ToJsonString())["Widgets"][0]["VisualizationDataSpec"];
        Assert.Equal("PivotVisualizationDataSpecType", saved["_type"].Value<string>());
        Assert.True(JToken.DeepEquals(new JArray(), saved["Columns"]));
        Assert.True(saved["ShowGrandTotals"].Value<bool>());
    }

    [Fact]
    public void Load_KeepsTheColumnsOfAChartSavedWithAPivotSpec()
    {
        var json = JObject.Parse(SalesChartDashboard("Region"));
        var spec = (JObject)json["Widgets"][0]["VisualizationDataSpec"];
        spec["_type"] = "PivotVisualizationDataSpecType";
        spec["Columns"] = new JArray(spec["Rows"][0].DeepClone());
        spec["Rows"] = new JArray();

        var document = RdashDocument.LoadFromJson(json.ToString());

        var saved = JObject.Parse(document.ToJsonString())["Widgets"][0]["VisualizationDataSpec"];
        Assert.True(JToken.DeepEquals(spec["Columns"], saved["Columns"]), saved.ToString());
        Assert.Null(saved["ShowGrandTotals"]);
    }

    [Fact]
    public void Load_KeepsAChartWithASpecTypeItDoesntKnow_AsItWasRead()
    {
        var json = JObject.Parse(SalesChartDashboard("Region"));
        var spec = (JObject)json["Widgets"][0]["VisualizationDataSpec"];
        spec["_type"] = "SomeFutureVisualizationDataSpecType";
        spec["FutureSetting"] = 3;

        var document = RdashDocument.LoadFromJson(json.ToString());

        var chart = Assert.IsType<UnsupportedVisualization>(document.Visualizations[0]);
        Assert.Contains("SomeFutureVisualizationDataSpecType", chart.Reason);
        var saved = JObject.Parse(document.ToJsonString())["Widgets"][0]["VisualizationDataSpec"];
        Assert.True(JToken.DeepEquals(spec, saved), saved.ToString());
    }

    [Fact]
    public void Load_ReadsAWeekLabel()
    {
        var json = JObject.Parse(SalesChartDashboard("Date"));
        var label = json["Widgets"][0]["VisualizationDataSpec"]["Rows"][0]["SummarizationField"];
        label["DateAggregationType"] = "Week";

        var document = RdashDocument.LoadFromJson(json.ToString());

        var chart = Assert.IsType<ColumnChartVisualization>(document.Visualizations[0]);
        Assert.Equal(DateAggregationType.Week, ((DateDataField)chart.Labels.First().DataField).AggregationType);
        var saved = JObject.Parse(document.ToJsonString())["Widgets"][0]["VisualizationDataSpec"]["Rows"][0]["SummarizationField"];
        Assert.Equal("Week", saved["DateAggregationType"].Value<string>());
    }
}
