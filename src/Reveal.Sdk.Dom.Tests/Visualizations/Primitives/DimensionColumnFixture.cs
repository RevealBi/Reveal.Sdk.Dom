using Newtonsoft.Json.Linq;
using Reveal.Sdk.Dom.Visualizations;
using Reveal.Sdk.Dom.Core.Constants;
using Xunit;
using Newtonsoft.Json;
using Reveal.Sdk.Dom.Data;
using System.Collections.Generic;

namespace Reveal.Sdk.Dom.Tests.Visualizations.Primitives
{
    public class DimensionColumnFixture
    {
        [Fact]
        public void Constructor_SchemaTypeIsDimensionColSpecType_WhenConstructed()
        {

            // Act
            var column = new DimensionColumn();

            // Assert
            Assert.Equal(SchemaTypeNames.DimensionColumnSpecType, column.SchemaTypeName);
        }

        [Fact]
        public void Constructor_SchemaTypeIsDimensionColSpecType_WhenConstructedWithDataField()
        {
            // Arrange
            var dataField = new TextDataField("test field");
            // Act
            var column = new DimensionColumn(dataField);

            // Assert
            Assert.Equal(dataField, column.DataField);
        }

        [Fact]
        public void ConvertToJson_UseExpectedFields_WhenCalled()
        {
            // Arrange
            var dataField = new TextDataField("test field");
            var column = new DimensionColumn(dataField);
            column.DataField = new TextDataField("test field");
            column.XmlaElement = new TestXmlaDimensionElement();

            var expectedJson = JObject.Parse("""
            {
              "_type": "DimensionColumnSpecType",
              "SummarizationField": {
                "_type": "SummarizationRegularFieldType",
                "DrillDownElements": [],
                "ExpandedItems": [],
                "FieldName": "test field"
              },
              "XmlaElement": {
                "DimensionType": "Regular",
                "DrillDownElements": [],
                "Sorting": "None",
                "FieldSortingByLabel": false,
                "FullyExpandedLevels": 0,
                "ExpandedItems": [],
                "DateAggregationType": "Year",
                "DateFiscalYearStartMonth": 0,
                "DrillDownMembers": []
              }
            }
            """);

            // Act
            var outputJson = JsonConvert.SerializeObject(column, Formatting.Indented, new JsonSerializerSettings()
            {
                NullValueHandling = NullValueHandling.Ignore,
                ReferenceLoopHandling = ReferenceLoopHandling.Ignore
            });

            // Assert
            Assert.Equal(expectedJson.ToString(), outputJson);
        }

        [Fact]
        public void Deserialize_SkipsTheDataField_WhenItsTypeIsUnknown()
        {
            var json = """
            { "_type": "DimensionColumnSpecType", "SummarizationField": { "_type": "SummarizationFutureFieldType", "FieldName": "CampaignID" } }
            """;

            var column = JsonConvert.DeserializeObject<DimensionColumn>(json);

            Assert.NotNull(column);
            Assert.Null(column.DataField);
        }

        [Fact]
        public void Deserialize_SkipsTheDataField_WhenItHasNoType()
        {
            var json = """
            { "_type": "DimensionColumnSpecType", "SummarizationField": { "FieldName": "CampaignID" } }
            """;

            var column = JsonConvert.DeserializeObject<DimensionColumn>(json);

            Assert.NotNull(column);
            Assert.Null(column.DataField);
        }

        [Fact]
        public void Load_LoadsTheVisualizationWithoutTheDataField_WhenItsTypeIsUnknown()
        {
            var document = new RdashDocument("Marketing");
            document.Visualizations.Add(new PivotVisualization("New Seats by Campaign ID", new DataSourceItem("Campaigns", new DataSource()).SetFields(new List<IField> { new TextField("Region") })).SetRows("Region"));
            var dashboard = JObject.Parse(document.ToJsonString());
            var rows = (JArray)dashboard["Widgets"][0]["VisualizationDataSpec"]["Rows"];
            rows.Add(JObject.Parse("""
            { "_type": "DimensionColumnSpecType", "SummarizationField": { "_type": "SummarizationFutureFieldType", "FieldName": "CampaignID" } }
            """));

            var loaded = RdashDocument.LoadFromJson(dashboard.ToString());

            var pivot = Assert.IsType<PivotVisualization>(Assert.Single(loaded.Visualizations));
            Assert.Equal(2, pivot.Rows.Count);
            Assert.Equal("Region", pivot.Rows[0].DataField.FieldName);
            Assert.Null(pivot.Rows[1].DataField);
            var savedRows = JObject.Parse(loaded.ToJsonString())["Widgets"][0]["VisualizationDataSpec"]["Rows"];
            Assert.True(JToken.DeepEquals(JObject.Parse("""{ "_type": "DimensionColumnSpecType" }"""), savedRows[1]), savedRows[1].ToString());
        }

        private class TestXmlaDimensionElement : XmlaDimensionElement
        {
        }
    }
}