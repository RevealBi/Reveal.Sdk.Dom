using Moq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Reveal.Sdk.Dom.Core.Constants;
using Reveal.Sdk.Dom.Visualizations;
using System.Collections.Generic;
using Xunit;

namespace Reveal.Sdk.Dom.Tests.Visualizations.Primitives
{
    public class SummarizationSpecFixture
    {
        [Fact]
        public void Constructor_FieldsHaveDefaultValue_WithoutParameters()
        {
            // Act
            var summarizationSpec = new SummarizationSpec();

            // Assert
            Assert.Null(summarizationSpec.AdHocFields);
            Assert.Empty(summarizationSpec.Rows);
            Assert.Empty(summarizationSpec.Columns);
            Assert.Empty(summarizationSpec.Values);
            Assert.Empty(summarizationSpec.AdHocExpandedElements);
        }

        [Fact]
        public void ToJsonString_CreateCorrectJsonString_WithoutCondition()
        {
            // Arrange
            var expectedJson = """
                {
                  "HideGrandTotalRow": true,
                  "HideGrandTotalCol": true,
                  "AdHocFields": 12,
                  "Rows": [],
                  "Columns": [],
                  "Values": [],
                  "AdHocExpandedElements": []
                }
                """;
            var summarizationSpec = new SummarizationSpec()
            {
                HideGrandTotalRow = true,
                HideGrandTotalCol = true,
                AdHocFields = 12,
                Rows = new List<IDimensionDataField>(),
                Columns = new List<IDimensionDataField>(),
                AdHocExpandedElements = new List<AdHocExpandedElement>(),
                Values = new List<NumberDataField>(),
            };

            // Act
            var actualJson = summarizationSpec.ToJsonString();
            var expectedJObject = JObject.Parse(expectedJson);
            var actualJObject = JObject.Parse(actualJson);

            // Assert
            JsonAssert.Equal(expectedJObject, actualJObject);
        }

        [Fact]
        public void Deserialize_LeavesOutTheRowsAndColumns_WhoseTypeIsUnknown()
        {
            var json = """
                {
                  "Rows": [
                    { "_type": "SummarizationFutureFieldType", "FieldName": "CampaignID" },
                    { "_type": "SummarizationRegularFieldType", "FieldName": "Region" }
                  ],
                  "Columns": [ { "_type": "SummarizationFutureFieldType", "FieldName": "CampaignID" } ]
                }
                """;

            var summarizationSpec = JsonConvert.DeserializeObject<SummarizationSpec>(json);

            Assert.Equal("Region", Assert.Single(summarizationSpec.Rows).FieldName);
            Assert.Empty(summarizationSpec.Columns);
        }

        [Fact]
        public void Deserialize_KeepsTheValues_WhoseTypeIsUnknown()
        {
            var json = """
                { "Values": [ { "_type": "SummarizationFutureFieldType", "FieldName": "Spend" } ] }
                """;

            var summarizationSpec = JsonConvert.DeserializeObject<SummarizationSpec>(json);

            Assert.Equal("Spend", Assert.Single(summarizationSpec.Values).FieldName);
        }

        [Fact]
        public void Serialize_WritesTheValueFieldType_ForValuesWhoseLoadedTypeIsUnknown()
        {
            var json = """
                { "Values": [ { "_type": "SummarizationFutureFieldType", "FieldName": "Spend" } ] }
                """;
            var summarizationSpec = JsonConvert.DeserializeObject<SummarizationSpec>(json);

            var saved = JObject.Parse(JsonConvert.SerializeObject(summarizationSpec));

            Assert.Equal(SchemaTypeNames.SummarizationValueFieldType, (string)saved["Values"][0]["_type"]);
        }
    }
}
