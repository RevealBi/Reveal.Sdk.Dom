using Newtonsoft.Json.Linq;
using Reveal.Sdk.Dom.Core.Constants;
using Reveal.Sdk.Dom.Data;
using Reveal.Sdk.Dom.Visualizations;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Xunit;

namespace Reveal.Sdk.Dom.Tests.Visualizations.Primitives
{
    public class DateDataFieldFixture
    {
        [Fact]
        public void Constructor_SetDefaultValues_WithoutFieldName()
        {
            // Act
            var instance = new DateDataField();

            // Assert
            Assert.Equal(string.Empty, instance.FieldName);
            Assert.Equal(SchemaTypeNames.SummarizationDateFieldType, instance.SchemaTypeName);
            Assert.Equal(DateAggregationType.Year, instance.AggregationType);
        }

        [Fact]
        public void Constructor_SetDefaultValues_WithFieldName()
        {
            // Arrange
            var fieldName = "FieldName";

            // Act
            var instance = new DateDataField(fieldName);

            // Assert
            Assert.Equal(fieldName, instance.FieldName);
            Assert.Equal(SchemaTypeNames.SummarizationDateFieldType, instance.SchemaTypeName);
            Assert.Equal(DateAggregationType.Year, instance.AggregationType);
        }

        [Fact]
        public void ToJsonString_CreateCorrectJsonString_WithoutCondition()
        {
            // Arrange
            var expectedJson = """
            {
              "_type": "SummarizationDateFieldType",
              "DateAggregationType": "Quarter",
              "DateFormatting": {
                "_type": "DateFormattingSpecType",
                "DateFormat": "yyyy-MM-dd",
                "OverrideDefaultSettings": false
              },
              "DrillDownElements": [],
              "ExpandedItems": [],
              "FieldName": "Field name"
            }
            """;

            var instance = new DateDataField("Field name")
            {
                Formatting = new DateFormatting("yyyy-MM-dd"),
                AggregationType = DateAggregationType.Quarter
            };

            // Act
            var actualJson = instance.ToJsonString();
            var expectedJObject = JObject.Parse(expectedJson);
            var actualJObject = JObject.Parse(actualJson);

            // Assert
            JsonAssert.Equal(expectedJObject, actualJObject);
        }
        [Fact]
        public void LoadFromJson_WeekRowAsRevealSavesIt_LoadsWeekAndSavesItBack()
        {
            // Arrange: the shape Reveal saves (weekLinking_parent.rdash): document format 6, a pivot spec in format 1 with one Week row.
            var item = new DataSourceItemFactory().Create(DataSourceType.REST, "", "")
                .SetFields(new List<IField> { new DateTimeField("OrderDate"), new NumberField("OrderID") });
            var document = RdashDocument.LoadFromJson("{}");
            document.Visualizations.Add(new PivotVisualization(item).SetRow(new DateDataField("OrderDate")).SetValue("OrderID"));
            var json = JObject.Parse(document.ToJsonString());
            var spec = json["Widgets"][0]["VisualizationDataSpec"];
            spec["FormatVersion"] = 1;
            spec["Rows"][0]["SummarizationField"]["DateAggregationType"] = "Week";

            // Act
            var loaded = RdashDocument.LoadFromJson(json.ToString());
            var saved = JObject.Parse(loaded.ToJsonString());

            // Assert
            var row = Assert.IsType<DateDataField>(Assert.Single(Assert.IsType<PivotVisualization>(Assert.Single(loaded.Visualizations)).Rows).DataField);
            Assert.Equal(DateAggregationType.Week, row.AggregationType);
            var savedSpec = saved["Widgets"][0]["VisualizationDataSpec"];
            Assert.Equal(1, (int)savedSpec["FormatVersion"]);
            Assert.Equal("Week", (string)Assert.Single(savedSpec["Rows"])["SummarizationField"]["DateAggregationType"]);
        }
    }
}
