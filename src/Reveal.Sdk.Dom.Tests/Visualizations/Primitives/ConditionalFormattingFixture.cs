using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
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
    public class ConditionalFormattingFixture
    {
        [Fact]
        public void Constructor_SetDefaultBounds_WhenCreated()
        {
            // Arrange
            var expectedMinimum = new Bound() { ValueType = BoundValueType.LowestValue };
            var expectedMaximum = new Bound() { ValueType = BoundValueType.HighestValue };

            // Act
            var conditionalFormatting = new ConditionalFormatting();

            // Assert
            Assert.Equivalent(expectedMinimum, conditionalFormatting.Minimum);
            Assert.Equivalent(expectedMaximum, conditionalFormatting.Maximum);
        }
        [Fact]
        public void ToJsonString_CreateCorrectJsonString_WithoutCondition()
        {
            // Arrange
            var expectedJson = """
            {
                "Minimum": {
                    "ValueType": "LowestValue"
                },
                "Maximum": {
                    "ValueType": "HighestValue"
                },
                "Bands": [
                    {
                        "_type": "ConditionalFormattingBandType",
                        "Shape": "Circle",
                        "Type": "Percentage",
                        "Color": "Green",
                        "Value": 80.0
                    },
                    {
                        "_type": "ConditionalFormattingBandType",
                        "Shape": "Circle",
                        "Type": "Percentage",
                        "Color": "Yellow",
                        "Value": 50.0
                    },
                    {
                        "_type": "ConditionalFormattingBandType",
                        "Shape": "Circle",
                        "Type": "Percentage",
                        "Color": "Red"
                    }
                ]
            }
            """;
            var pivotVSDataSpec = new ConditionalFormatting();

            // Act
            var actualJson = pivotVSDataSpec.ToJsonString();
            var expectedJObject = JObject.Parse(expectedJson);
            var actualJObject = JObject.Parse(actualJson);

            // Assert
            JsonAssert.Equal(expectedJObject, actualJObject);
        }

        // As the Reveal editor writes them (from Reveal's conditional formatting test dashboards).
        private static JObject EditorFormatting(string ruleInputType, params string[] definitions) => JObject.Parse($$"""
            {
              "Minimum": { "ValueType": "LowestValue" }, "Maximum": { "ValueType": "HighestValue" },
              "RuleInputType": "{{ruleInputType}}", "FormattingStyle": "Rules", "Definitions": [{{string.Join(",", definitions)}}]
            }
            """);

        private const string Style = """ "ForegroundColor": "#ff000000", "IconColor": "#81c783", "Bold": false, "Italic": false, "Strikethrough": false """;

        private static readonly Dictionary<string, JObject> EditorFields = new Dictionary<string, JObject>
        {
            ["Spend"] = EditorFormatting("NumberValue",
                $$"""{ "_type": "ConditionalFormattingNumberRuleDefinitionType", {{Style}}, "Icon": "None", "BackgroundColor": "#ffff8a65", "ComparisonFieldName": "Average Spend", "ComparisonOperator": "GreaterThan", "Value": 0, "LegacyBandColorType": "None" }""",
                $$"""{ "_type": "ConditionalFormattingNumberRuleDefinitionType", {{Style}}, "Icon": "Circle", "ComparisonOperator": "Between", "Value": 150000, "ValueTo": 200000, "LegacyBandColorType": "None" }"""),
            ["Score"] = EditorFormatting("Percentage",
                $$"""{ "_type": "ConditionalFormattingNumberRuleDefinitionType", {{Style}}, "Icon": "None", "ComparisonOperator": "GreaterThan", "Value": 50.5, "LegacyBandColorType": "None" }"""),
            ["Budget"] = EditorFormatting("NumberValue"),
            ["Region"] = EditorFormatting("String",
                $$"""{ "_type": "ConditionalFormattingStringRuleDefinitionType", {{Style}}, "Icon": "Circle", "ComparisonOperator": "Equals", "Value": "EMEA" }"""),
            ["OrderedOn"] = EditorFormatting("Date",
                $$"""{ "_type": "ConditionalFormattingDateRuleDefinitionType", {{Style}}, "Icon": "Circle", "RuleType": "CustomRange", "CustomDateRange": { "From": { "_type": "date", "value": "2019-01-15T00:00:00Z" }, "To": { "_type": "date", "value": "2019-01-19T00:00:00Z" } }, "IncludeToday": true }""")
        };

        private static JObject GridWithEditorFormatting()
        {
            var source = new DataSourceItemFactory().Create(DataSourceType.REST, "", "")
                .SetFields(new List<IField> { new NumberField("Spend"), new NumberField("Score"), new NumberField("Budget"), new TextField("Region"), new DateField("OrderedOn") });
            var document = new RdashDocument();
            document.Visualizations.Add(new GridVisualization(source).SetColumns(EditorFields.Keys.ToArray()));
            var json = JObject.Parse(document.ToJsonString());
            foreach (var field in json["Widgets"][0]["DataSpec"]["Fields"])
                field["ConditionalFormatting"] = EditorFields[(string)field["FieldName"]].DeepClone();
            return json;
        }

        private static void AssertEditorFormattingKept(JObject saved)
        {
            foreach (var field in saved["Widgets"][0]["DataSpec"]["Fields"])
                Assert.True(JToken.DeepEquals(EditorFields[(string)field["FieldName"]], field["ConditionalFormatting"]), (string)field["FieldName"]);
        }

        private static RdashDocument PivotWithEditorRules()
        {
            var source = new DataSourceItemFactory().Create(DataSourceType.REST, "", "")
                .SetFields(new List<IField> { new TextField("Region"), new NumberField("Amount") });
            var document = new RdashDocument();
            document.Visualizations.Add(new PivotVisualization(source).SetRow("Region").SetValue("Amount"));
            var json = JObject.Parse(document.ToJsonString());
            json["Widgets"][0]["VisualizationDataSpec"]["Values"][0]["SummarizationField"]["ConditionalFormatting"] = PivotRules.DeepClone();
            return RdashDocument.LoadFromJson(json.ToString());
        }

        private static readonly JObject PivotRules = EditorFormatting("NumberValue",
            $$"""{ "_type": "ConditionalFormattingNumberRuleDefinitionType", {{Style}}, "Icon": "None", "BackgroundColor": "#FF9CCC64", "ComparisonOperator": "GreaterThanOrEqual", "Value": -35, "LegacyBandColorType": "None" }""");

        private static JToken PivotValueFormatting(RdashDocument document) =>
            JObject.Parse(document.ToJsonString())["Widgets"][0]["VisualizationDataSpec"]["Values"][0]["SummarizationField"]["ConditionalFormatting"];

        [Fact]
        public void LoadFromJson_KeepsRules_WhenGridFieldsHaveEditorConditionalFormatting()
        {
            // Arrange
            var json = GridWithEditorFormatting();

            // Act
            var saved = JObject.Parse(RdashDocument.LoadFromJson(json.ToString()).ToJsonString());

            // Assert
            AssertEditorFormattingKept(saved);
        }

        [Fact]
        public void Import_KeepsRules_WhenGridFieldsHaveEditorConditionalFormatting()
        {
            // Arrange
            var source = RdashDocument.LoadFromJson(GridWithEditorFormatting().ToString());
            var target = new RdashDocument();

            // Act
            target.Import(source);

            // Assert
            AssertEditorFormattingKept(JObject.Parse(target.ToJsonString()));
        }

        [Fact]
        public void LoadFromJson_KeepsRulesInsteadOfDefaultBands_WhenPivotValueHasRules()
        {
            // Act
            var document = PivotWithEditorRules();

            // Assert
            Assert.True(JToken.DeepEquals(PivotRules, PivotValueFormatting(document)));
        }

        [Fact]
        public void ToJsonString_DoesNotWriteBands_WhenTheBandsOfAFormattingWithRulesAreUsed()
        {
            // Arrange
            var document = PivotWithEditorRules();
            var formatting = ((PivotVisualization)document.Visualizations[0]).Values[0].DataField.ConditionalFormatting;

            // Act
            formatting.UpperBand.Value = 10;
            formatting.ValueComparisonType = ValueComparisonType.Number;

            // Assert
            Assert.True(JToken.DeepEquals(PivotRules, PivotValueFormatting(document)));
        }

        [Fact]
        public void ToJsonString_KeepsBands_WhenLoadedWithBands()
        {
            // Arrange: a formatting written with bands, by an older editor or by this library
            var json = JObject.Parse("""
            {
              "Minimum": { "ValueType": "LowestValue" }, "Maximum": { "ValueType": "HighestValue" },
              "Bands": [
                { "_type": "ConditionalFormattingBandType", "Shape": "Circle", "Type": "Percentage", "Color": "Green", "Value": 90.0 },
                { "_type": "ConditionalFormattingBandType", "Shape": "Circle", "Type": "Percentage", "Color": "Yellow", "Value": 50.0 },
                { "_type": "ConditionalFormattingBandType", "Shape": "Circle", "Type": "Percentage", "Color": "Red" }
              ]
            }
            """);

            // Act
            var saved = JObject.Parse(JsonConvert.DeserializeObject<ConditionalFormatting>(json.ToString()).ToJsonString());

            // Assert
            Assert.True(JToken.DeepEquals(json, saved));
        }

        [Fact]
        public void ToJsonString_LeavesConditionalFormattingOut_WhenFieldHasNone()
        {
            // Act
            var json = JObject.Parse(new NumberField("Amount").ToJsonString());

            // Assert
            Assert.Null(json["ConditionalFormatting"]);
        }
    }
}
