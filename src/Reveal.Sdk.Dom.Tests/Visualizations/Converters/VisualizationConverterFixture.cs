using Newtonsoft.Json.Linq;
using Reveal.Sdk.Dom.Core.Utilities;
using Reveal.Sdk.Dom.Data;
using Reveal.Sdk.Dom.Visualizations;
using System.Linq;
using Xunit;

namespace Reveal.Sdk.Dom.Tests.Visualizations.Converters
{
    public class VisualizationConverterFixture
    {
        [Fact]
        public void ToGrid_ThrowsArgumentNullException_WhenSourceVisualizationIsNull()
        {
            // Act & Assert
            Assert.Throws<System.ArgumentNullException>(() => VisualizationConverter.ToGrid(null));
        }

        [Fact]
        public void ToGrid_ReturnsNull_WhenVisualizationIsGrid()
        {
            // Arrange
            var dataSourceItem = new RestDataSourceItem("Test");
            var gridViz = new GridVisualization(dataSourceItem);

            // Act
            var result = VisualizationConverter.ToGrid(gridViz);

            // Assert
            Assert.Null(result);
        }

        [Fact]
        public void ToGrid_ReturnsNull_WhenVisualizationIsTextBox()
        {
            // Arrange
            var textBoxViz = new TextBoxVisualization();

            // Act
            var result = VisualizationConverter.ToGrid(textBoxViz);

            // Assert
            Assert.Null(result);
        }

        [Fact]
        public void ToGrid_ReturnsNull_WhenVisualizationIsCustom()
        {
            // Arrange
            var dataSourceItem = new RestDataSourceItem("Test");
            var customViz = new CustomVisualization(dataSourceItem);

            // Act
            var result = VisualizationConverter.ToGrid(customViz);

            // Assert
            Assert.Null(result);
        }

        [Fact]
        public void ToGrid_ReturnsNull_WhenVisualizationIsImage()
        {
            // Arrange
            var imageViz = new ImageVisualization();

            // Act
            var result = VisualizationConverter.ToGrid(imageViz);

            // Assert
            Assert.Null(result);
        }

        [Fact]
        public void ToGrid_ConvertsColumnChart_WithVisualizationFields()
        {
            // Arrange
            var dataSourceItem = new RestDataSourceItem("Test");
            var columnChart = new ColumnChartVisualization(dataSourceItem)
                .SetLabel("Region")
                .SetValue(new NumberDataField("Sales"));
            columnChart.Title = "Sales by Region";
            columnChart.Id = "test-id";

            // Act
            var result = VisualizationConverter.ToGrid(columnChart);

            // Assert
            Assert.NotNull(result);
            Assert.Equal("test-id", result.Id);
            Assert.Equal("Sales by Region", result.Title);
            Assert.Equal(2, result.Columns.Count);
            Assert.Contains(result.Columns, c => c.FieldName == "Region");
            Assert.Contains(result.Columns, c => c.FieldName == "Sales");
        }

        [Fact]
        public void ToGrid_ConvertsColumnChart_WithAllFields()
        {
            // Arrange
            var dataSourceItem = new RestDataSourceItem("Test");
            dataSourceItem.Fields.Add(new TextField("Region"));
            dataSourceItem.Fields.Add(new NumberField("Sales"));
            dataSourceItem.Fields.Add(new NumberField("Profit"));
            dataSourceItem.Fields.Add(new DateField("Date"));

            var columnChart = new ColumnChartVisualization(dataSourceItem)
                .SetLabel("Region")
                .SetValue(new NumberDataField("Sales"));

            var options = new GridConversionOptions { IncludeAllFields = true };

            // Act
            var result = VisualizationConverter.ToGrid(columnChart, options);

            // Assert
            Assert.NotNull(result);
            Assert.Equal(4, result.Columns.Count);
            Assert.Contains(result.Columns, c => c.FieldName == "Region");
            Assert.Contains(result.Columns, c => c.FieldName == "Sales");
            Assert.Contains(result.Columns, c => c.FieldName == "Profit");
            Assert.Contains(result.Columns, c => c.FieldName == "Date");
        }

        [Fact]
        public void ToGrid_PreservesVisualizationProperties()
        {
            // Arrange
            var dataSourceItem = new RestDataSourceItem("Test");
            var columnChart = new ColumnChartVisualization(dataSourceItem)
            {
                Id = "viz-123",
                Title = "Test Chart",
                IsTitleVisible = false,
                BackgroundColor = "#FF0000",
                ColumnSpan = 6,
                RowSpan = 4,
                Description = "Test Description"
            };
            columnChart.SetLabel(new TextDataField("Category"));

            // Act
            var result = VisualizationConverter.ToGrid(columnChart);

            // Assert
            Assert.NotNull(result);
            Assert.Equal("viz-123", result.Id);
            Assert.Equal("Test Chart", result.Title);
            Assert.False(result.IsTitleVisible);
            Assert.Equal("#FF0000", result.BackgroundColor);
            Assert.Equal(6, result.ColumnSpan);
            Assert.Equal(4, result.RowSpan);
            Assert.Equal("Test Description", result.Description);
        }

        [Fact]
        public void ToGrid_ConvertsPivotVisualization()
        {
            // Arrange
            var dataSourceItem = new RestDataSourceItem("Test");
            var pivotViz = new PivotVisualization(dataSourceItem);
            pivotViz.Rows.Add(new DimensionColumn(new TextDataField("Category")));
            pivotViz.Columns.Add(new DimensionColumn(new TextDataField("Region")));
            pivotViz.Values.Add(new MeasureColumn(new NumberDataField("Sales")));

            // Act
            var result = VisualizationConverter.ToGrid(pivotViz);

            // Assert
            Assert.NotNull(result);
            Assert.Equal(3, result.Columns.Count);
            Assert.Contains(result.Columns, c => c.FieldName == "Category");
            Assert.Contains(result.Columns, c => c.FieldName == "Region");
            Assert.Contains(result.Columns, c => c.FieldName == "Sales");
        }

        [Fact]
        public void ToGrid_ConvertsScatterMapVisualization()
        {
            // Arrange
            var dataSourceItem = new RestDataSourceItem("Test");
            var scatterMap = new ScatterMapVisualization(dataSourceItem)
            {
                Label = new DimensionColumn(new TextDataField("City")),
                Latitude = new DimensionColumn(new TextDataField("Lat")),
                Longitude = new DimensionColumn(new TextDataField("Long")),
                MapColorCategory = new DimensionColumn(new TextDataField("Category"))
            };
            scatterMap.MapColor.Add(new MeasureColumn(new NumberDataField("Value")));
            scatterMap.BubbleRadius.Add(new MeasureColumn(new NumberDataField("Size")));

            // Act
            var result = VisualizationConverter.ToGrid(scatterMap);

            // Assert
            Assert.NotNull(result);
            Assert.True(result.Columns.Count >= 5);
            Assert.Contains(result.Columns, c => c.FieldName == "City");
            Assert.Contains(result.Columns, c => c.FieldName == "Lat");
            Assert.Contains(result.Columns, c => c.FieldName == "Long");
        }

        [Fact]
        public void ToGrid_PreventsDuplicateColumns()
        {
            // Arrange
            var dataSourceItem = new RestDataSourceItem("Test");
            var columnChart = new ColumnChartVisualization(dataSourceItem);
            // Add the same field multiple times in different roles
            columnChart.Labels.Add(new DimensionColumn(new TextDataField("Category")));
            columnChart.Labels.Add(new DimensionColumn(new TextDataField("Category")));
            columnChart.Values.Add(new MeasureColumn(new NumberDataField("Sales")));

            // Act
            var result = VisualizationConverter.ToGrid(columnChart);

            // Assert
            Assert.NotNull(result);
            Assert.Equal(2, result.Columns.Count); // Should only have Category and Sales, no duplicates
        }

        // The "Average Months Tenant Stays" chart of Reveal's Market Rents.rdash as Reveal's editor saved it, trimmed:
        // two hidden values that feed a visible post-calculated value.
        private const string MarketRentsJson = """
        {
            "Title": "Market Rents",
            "FormatVersion": 6,
            "DataSources": [{ "_type": "DataSourceType", "Id": "docker_db", "Provider": "SQLITE", "Description": "Docker DB", "Properties": {} }],
            "Widgets": [{
                "_type": "WidgetType",
                "Id": "29c37ac4-3db4-426f-2c22-f1aecc026dd2",
                "Title": "Average Months Tenant Stays",
                "DataSpec": {
                    "_type": "TabularDataSpecType",
                    "DataSourceItem": { "_type": "DataSourceItemType", "Id": "docker_db_Market Rent Analysis", "Title": "Market Rent Analysis", "DataSourceId": "docker_db", "HasTabularData": true, "Properties": { "Table": "Market Rent Analysis" } },
                    "Fields": [
                        { "FieldName": "date", "FieldType": "Date", "IsHidden": true },
                        { "FieldName": "Lease Rent Amount", "FieldType": "Number", "IsHidden": true, "Formatting": { "_type": "NumberFormattingSpecType", "FormatType": "Number", "DecimalDigits": 2 } },
                        { "FieldName": "Market Rent Amount", "FieldType": "Number", "IsHidden": true }
                    ]
                },
                "VisualizationSettings": { "_type": "ChartVisualizationSettingsType", "VisualizationType": "CHART", "ChartType": "Line" },
                "VisualizationDataSpec": {
                    "_type": "CategoryVisualizationDataSpecType",
                    "FormatVersion": 1,
                    "Rows": [{ "_type": "DimensionColumnSpecType", "SummarizationField": { "_type": "SummarizationDateFieldType", "FieldName": "date", "DateAggregationType": "Month" } }],
                    "Values": [
                        { "_type": "MeasureColumnSpecType", "SummarizationField": { "_type": "SummarizationValueFieldType", "FieldName": "Market Rent Amount", "IsHidden": true, "AggregationType": "Avg", "IsCalculated": false,
                            "Formatting": { "_type": "NumberFormattingSpecType", "FormatType": "Currency", "DecimalDigits": 2, "ShowGroupingSeparator": true } } },
                        { "_type": "MeasureColumnSpecType", "SummarizationField": { "_type": "SummarizationValueFieldType", "FieldName": "Lease Rent Amount", "IsHidden": true, "AggregationType": "Avg", "IsCalculated": false,
                            "Formatting": { "_type": "NumberFormattingSpecType", "FormatType": "Number", "DecimalDigits": 0 },
                            "ConditionalFormatting": { "Minimum": { "ValueType": "LowestValue" }, "Maximum": { "ValueType": "HighestValue" }, "Bands": [{ "_type": "ConditionalFormattingBandType", "Type": "NumberValue", "Color": "Green", "Value": 80, "Shape": "Circle" }] } } },
                        { "_type": "MeasureColumnSpecType", "SummarizationField": { "_type": "SummarizationValueFieldType", "FieldName": "Gain/Loss", "IsHidden": false, "AggregationType": "Sum", "IsCalculated": true,
                            "Expression": "[Avg of Lease Rent Amount]-[Avg of Market Rent Amount]",
                            "Formatting": { "_type": "NumberFormattingSpecType", "FormatType": "Number", "DecimalDigits": 0 } } }
                    ]
                }
            }]
        }
        """;

        private static ColumnChartVisualization SalesChart(params NumberDataField[] values)
        {
            var dataSourceItem = new RestDataSourceItem("Test");
            dataSourceItem.Fields.Add(new TextField("Region"));
            dataSourceItem.Fields.Add(new NumberField("Sales"));
            dataSourceItem.Fields.Add(new NumberField("Cost"));
            var chart = new ColumnChartVisualization(dataSourceItem).SetLabel("Region");
            foreach (var value in values)
                chart.Values.Add(new MeasureColumn(value));
            return chart;
        }

        private static IField GridField(GridVisualization grid, string fieldName)
        {
            return ((TabularDataDefinition)grid.DataDefinition).Fields.Single(f => f.FieldName == fieldName);
        }

        [Fact]
        public void ToGrid_KeepsTheChartFieldFormats_WithoutChangingTheDataSourceItem()
        {
            // Arrange
            var dataSourceItem = new RestDataSourceItem("Test");
            dataSourceItem.Fields.Add(new DateField("Date"));
            dataSourceItem.Fields.Add(new NumberField("Sales"));
            var chart = new ColumnChartVisualization(dataSourceItem).SetLabel("Date");
            var chartDate = (DateField)((TabularDataDefinition)chart.DataDefinition).Fields[0];
            chartDate.Formatting = new DateFormatting("dd-MMM-yyyy");

            // Act
            var result = VisualizationConverter.ToGrid(chart);

            // Assert
            Assert.Equal("dd-MMM-yyyy", ((DateField)GridField(result, "Date")).Formatting.DateFormat);
            Assert.Null(((DateField)dataSourceItem.Fields[0]).Formatting);
        }

        [Fact]
        public void ToGrid_GivesAValueColumnTheValueFormatting()
        {
            // Arrange
            var sales = new NumberDataField("Sales");
            sales.Formatting.FormatType = NumberFormattingType.Currency;
            sales.Formatting.DecimalDigits = 4;
            var chart = SalesChart(sales);
            var chartSales = (NumberField)((TabularDataDefinition)chart.DataDefinition).Fields[1];
            chartSales.Formatting = new NumberFormatting { DecimalDigits = 1 };

            // Act
            var result = VisualizationConverter.ToGrid(chart);

            // Assert
            var gridSales = (NumberField)GridField(result, "Sales");
            Assert.Equal(NumberFormattingType.Currency, gridSales.Formatting.FormatType);
            Assert.Equal(4, gridSales.Formatting.DecimalDigits);
            Assert.NotSame(sales.Formatting, gridSales.Formatting);
            Assert.Equal(1, chartSales.Formatting.DecimalDigits);
        }

        [Fact]
        public void ToGrid_ShowsTheColumnOfAValueHiddenInTheChart()
        {
            // Act
            var result = VisualizationConverter.ToGrid(SalesChart(new NumberDataField("Sales"), new NumberDataField("Cost") { IsHidden = true }));

            // Assert
            Assert.Equal(new[] { "Region", "Sales", "Cost" }, result.Columns.Select(c => c.FieldName));
            Assert.All(result.Columns, c => Assert.False(c.IsHidden));
        }

        [Fact]
        public void ToGrid_SkipsAPostCalculatedValue()
        {
            // Arrange
            var margin = new NumberDataField("Margin") { IsCalculated = true, Expression = "[Sum of Sales]-[Sum of Cost]" };
            var chart = SalesChart(new NumberDataField("Sales") { IsHidden = true }, new NumberDataField("Cost") { IsHidden = true }, margin);

            // Act
            var result = VisualizationConverter.ToGrid(chart);

            // Assert
            Assert.Equal(new[] { "Region", "Sales", "Cost" }, result.Columns.Select(c => c.FieldName));
            Assert.All(result.Columns, c => Assert.False(c.IsHidden));
        }

        [Fact]
        public void ToGrid_ConvertsAnEditorChart_WhoseHiddenValuesFeedACalculatedValue()
        {
            // Arrange
            var document = RdashDocument.LoadFromJson(MarketRentsJson);

            // Act
            document.Visualizations.Add(VisualizationConverter.ToGrid(document.Visualizations[0]));

            // Assert
            var grid = JObject.Parse(document.ToJsonString())["Widgets"][1];
            Assert.Equal(new[] { "date", "Market Rent Amount", "Lease Rent Amount" },
                grid["VisualizationDataSpec"]["Columns"].Select(c => (string)c["FieldName"]));
            Assert.All(grid["VisualizationDataSpec"]["Columns"], c => Assert.NotEqual(true, (bool?)c["IsHidden"]));
            var fields = grid["DataSpec"]["Fields"].ToDictionary(f => (string)f["FieldName"]);
            Assert.Equal("Currency", (string)fields["Market Rent Amount"]["Formatting"]["FormatType"]);
            Assert.Equal(2, (int)fields["Market Rent Amount"]["Formatting"]["DecimalDigits"]);
            Assert.True((bool)fields["Market Rent Amount"]["Formatting"]["ShowGroupingSeparator"]);
            Assert.Equal(0, (int)fields["Lease Rent Amount"]["Formatting"]["DecimalDigits"]);
            Assert.Equal("Green", (string)fields["Lease Rent Amount"].SelectToken("ConditionalFormatting.Bands[0].Color"));
            Assert.Equal(80, (double?)fields["Lease Rent Amount"].SelectToken("ConditionalFormatting.Bands[0].Value"));
            Assert.Null(fields["Market Rent Amount"]["ConditionalFormatting"]);
        }

        [Fact]
        public void ToGrid_DoesNotShareTheValueConditionalFormattingRulesWithTheChart()
        {
            // Arrange
            var json = JObject.Parse(MarketRentsJson);
            json["Widgets"][0]["VisualizationDataSpec"]["Values"][1]["SummarizationField"]["ConditionalFormatting"]["Definitions"] =
                JArray.Parse("""[{ "Operator": "GreaterThan", "Value": 80, "Color": "Green" }]""");
            var document = RdashDocument.LoadFromJson(json.ToString());
            var chart = (LineChartVisualization)document.Visualizations[0];
            document.Visualizations.Add(VisualizationConverter.ToGrid(chart));

            // Act
            chart.Values[1].DataField.ConditionalFormatting.Definitions[0]["Color"] = "Red";

            // Assert
            var grid = JObject.Parse(document.ToJsonString())["Widgets"][1];
            var gridField = grid["DataSpec"]["Fields"].Single(f => (string)f["FieldName"] == "Lease Rent Amount");
            Assert.Equal("Green", (string)gridField.SelectToken("ConditionalFormatting.Definitions[0].Color"));
        }

        [Fact]
        public void CanConvertToGrid_ReturnsTrue_ForSupportedVisualization()
        {
            // Arrange
            var dataSourceItem = new RestDataSourceItem("Test");
            var columnChart = new ColumnChartVisualization(dataSourceItem);

            // Act
            var result = VisualizationConverter.CanConvertToGrid(columnChart);

            // Assert
            Assert.True(result);
        }

        [Fact]
        public void CanConvertToGrid_ReturnsFalse_ForUnsupportedVisualization()
        {
            // Arrange
            var textBox = new TextBoxVisualization();

            // Act
            var result = VisualizationConverter.CanConvertToGrid(textBox);

            // Assert
            Assert.False(result);
        }

        [Fact]
        public void CanConvertToGrid_ReturnsFalse_WhenVisualizationIsNull()
        {
            // Act
            var result = VisualizationConverter.CanConvertToGrid(null);

            // Assert
            Assert.False(result);
        }
    }
}
