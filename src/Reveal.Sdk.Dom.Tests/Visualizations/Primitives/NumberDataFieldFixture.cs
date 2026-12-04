using Newtonsoft.Json.Linq;
using Reveal.Sdk.Dom.Core.Constants;
using Reveal.Sdk.Dom.Data;
using Reveal.Sdk.Dom.Filters;
using Reveal.Sdk.Dom.Visualizations;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Xunit;

namespace Reveal.Sdk.Dom.Tests.Visualizations.Primitives
{
    public class NumberDataFieldFixture
    {
        [Fact]
        public void Constructor_SetDefaultValues_WhenConstructed()
        {
            // Act
            var field = new NumberDataField();

            // Assert
            Assert.Equal(SchemaTypeNames.SummarizationValueFieldType, field.SchemaTypeName);
            Assert.Equal(string.Empty, field.FieldName);
            Assert.Equal(AggregationType.Sum, field.AggregationType);
            Assert.Equal(SortingType.None, field.Sorting);

        }

        [Fact]
        public void Constructor_SetFieldName_WhenConstructedWithFieldName()
        {
            // Arrange
            var fieldName = "FieldName";

            // Act
            var field = new NumberDataField(fieldName);

            // Assert
            Assert.Equal(SchemaTypeNames.SummarizationValueFieldType, field.SchemaTypeName);
            Assert.Equal(fieldName, field.FieldName);
            Assert.Equal(fieldName, field.FieldLabel);
            Assert.Equal(fieldName, field.UserCaption);
            Assert.Equal(AggregationType.Sum, field.AggregationType);
            Assert.Equal(SortingType.None, field.Sorting);
        }

        [Fact]
        public void SetFieldLabel_AlsoSetUserCaption_WhenSet()
        {
            // Arrange
            var field = new NumberDataField();
            var fieldLabel = "FieldLabel";

            // Act
            field.FieldLabel = fieldLabel;

            // Assert
            Assert.Equal(fieldLabel, field.FieldLabel);
            Assert.Equal(fieldLabel, field.UserCaption);
        }

        [Fact]
        public void ToJsonString_CreateCorrectJsonString_WithoutCondition()
        {
            // Arrange
            var expectedJson = """
            {
              "_type": "SummarizationValueFieldType",
              "FieldLabel": "FieldLabel",
              "UserCaption": "FieldLabel",
              "IsHidden": false,
              "AggregationType": "Sum",
              "Sorting": "None",
              "IsCalculated": false,
              "Formatting": {
                "_type": "NumberFormattingSpecType",
                "ApplyMkFormat": false,
                "CurrencySymbol": "$",
                "DecimalDigits": 4,
                "FormatType": "Currency",
                "NegativeFormat": "Parenthesis",
                "ShowGroupingSeparator": false,
                "OverrideDefaultSettings": false,
                "ShowDataLabelsInChart": true
               },
              "FieldName": "FieldName"
            }
            """;
            var fieldName = "FieldName";

            var field = new NumberDataField(fieldName);
            field.FieldLabel = "FieldLabel";

            // Act
            var actualJson = field.ToJsonString();
            var expectedJObject = JObject.Parse(expectedJson);
            var actualJObject = JObject.Parse(actualJson);

            // Assert
            Assert.Equal(expectedJObject, actualJObject);
        }

        [Fact]
        public void Filter_IsPublic()
        {
            // Act
            var property = typeof(NumberDataField).GetProperty(nameof(NumberDataField.Filter));

            // Assert
            Assert.NotNull(property);
            Assert.True(property.GetMethod.IsPublic);
            Assert.True(property.SetMethod.IsPublic);
        }

        [Fact]
        public void ToJsonString_WritesTheFilterOnTheValueNotOnTheSourceField_WhenFilterIsSet()
        {
            // Arrange
            var revenue = new NumberDataField("Revenue");
            revenue.Filter = new NumberFilter { FilterType = FilterType.FilterByRule, RuleType = NumberRuleType.TopItems, Value = 3 };

            // Act
            var widget = JObject.Parse(RevenueByProduct(revenue).ToJsonString())["Widgets"][0];

            // Assert
            var filter = widget["VisualizationDataSpec"]["Values"][0]["SummarizationField"]["Filter"];
            Assert.Equal("NumberFilterType", (string)filter["_type"]);
            Assert.Equal("FilterByRule", (string)filter["FilterType"]);
            Assert.Equal("TopItems", (string)filter["RuleType"]);
            Assert.Equal(3, (double)filter["Value"]);
            Assert.Null(widget["DataSpec"]["Fields"].Single(x => (string)x["FieldName"] == "Revenue")["Filter"]);
        }

        [Fact]
        public void LoadFromJson_ReadsTheFilter_WhenTheValueHasOne()
        {
            // Arrange
            var revenue = new NumberDataField("Revenue");
            revenue.Filter = new NumberFilter { FilterType = FilterType.FilterByRule, RuleType = NumberRuleType.TopItems, Value = 3 };
            var json = RevenueByProduct(revenue).ToJsonString();

            // Act
            var document = RdashDocument.LoadFromJson(json);
            var filter = ((ColumnChartVisualization)document.Visualizations[0]).Values[0].DataField.Filter;

            // Assert
            Assert.Equal(FilterType.FilterByRule, filter.FilterType);
            Assert.Equal(NumberRuleType.TopItems, filter.RuleType);
            Assert.Equal(3, filter.Value);
            Assert.True(JToken.DeepEquals(JObject.Parse(json), JObject.Parse(document.ToJsonString())));
        }

        private static RdashDocument RevenueByProduct(NumberDataField revenue)
        {
            var dataSourceItem = new DataSourceItem("Sales", new DataSource())
                .SetFields(new List<IField> { new TextField("Product"), new NumberField("Revenue") });
            var document = new RdashDocument("Sales");
            document.Visualizations.Add(new ColumnChartVisualization("Top products", dataSourceItem).SetLabel("Product").SetValue(revenue));
            return document;
        }
    }
}