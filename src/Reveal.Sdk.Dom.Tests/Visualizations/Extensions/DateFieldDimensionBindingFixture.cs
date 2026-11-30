using Newtonsoft.Json.Linq;
using Reveal.Sdk.Dom.Data;
using Reveal.Sdk.Dom.Visualizations;
using System;
using System.Collections.Generic;
using Xunit;

namespace Reveal.Sdk.Dom.Tests.Visualizations.Extensions
{
    public class DateFieldDimensionBindingFixture
    {
        private static MicrosoftSqlServerDataSourceItem OrdersItem() =>
            new MicrosoftSqlServerDataSourceItem("Orders", "orders", new MicrosoftSqlServerDataSource { Id = "db" })
            {
                Fields = new List<IField> { new TextField("region"), new DateField("order_date"), new NumberField("total") },
            };

        private static void AssertYearDimension(DimensionColumn column)
        {
            var dataField = Assert.IsType<DateDataField>(column.DataField);
            Assert.Equal("order_date", dataField.FieldName);
            Assert.Equal(DateAggregationType.Year, dataField.AggregationType);
        }

        [Fact]
        public void SetLabel_WritesDateDimensionWithYearAggregation_WhenFieldIsDeclaredAsDate()
        {
            // Arrange
            var document = new RdashDocument("Orders");
            document.Visualizations.Add(new ColumnChartVisualization("c", OrdersItem()).SetLabel("order_date").SetValue("total"));

            // Act
            var row = JObject.Parse(document.ToJsonString())["Widgets"][0]["VisualizationDataSpec"]["Rows"][0]["SummarizationField"];

            // Assert
            Assert.Equal("SummarizationDateFieldType", row["_type"].Value<string>());
            Assert.Equal("order_date", row["FieldName"].Value<string>());
            Assert.Equal("Year", row["DateAggregationType"].Value<string>());
        }

        [Fact]
        public void SetLabels_KeepsTextFieldPlainDimension_AndWritesDateFieldAsDateDimension()
        {
            // Act
            var visualization = new ColumnChartVisualization("c", OrdersItem()).SetLabels("region", "order_date");

            // Assert
            Assert.IsType<TextDataField>(visualization.Labels[0].DataField);
            AssertYearDimension(visualization.Labels[1]);
        }

        [Fact]
        public void SetLabel_KeepsAggregation_WhenDateDataFieldIsPassedExplicitly()
        {
            // Act
            var visualization = new ColumnChartVisualization("c", OrdersItem())
                .SetLabel(new DateDataField("order_date") { AggregationType = DateAggregationType.Month });

            // Assert
            Assert.Equal(DateAggregationType.Month, Assert.IsType<DateDataField>(visualization.Labels[0].DataField).AggregationType);
        }

        public static IEnumerable<object[]> NameBindings()
        {
            var bindings = new Dictionary<string, Func<IEnumerable<DimensionColumn>>>
            {
                ["ILabel.SetLabel"] = () => new[] { new ScatterMapVisualization("v", OrdersItem()).SetLabel("order_date").Label },
                ["ILabels.SetLabel"] = () => new TreeMapVisualization("v", OrdersItem()).SetLabel("order_date").Labels,
                ["ILabels.SetLabels"] = () => new TreeMapVisualization("v", OrdersItem()).SetLabels("order_date").Labels,
                ["ICategory.SetCategory"] = () => new[] { new ColumnChartVisualization("v", OrdersItem()).SetCategory("order_date").Category },
                ["ICategories.SetCategory"] = () => new KpiTimeVisualization("v", OrdersItem()).SetCategory("order_date").Categories,
                ["ICategories.SetCategories"] = () => new KpiTimeVisualization("v", OrdersItem()).SetCategories("order_date").Categories,
                ["IRows.SetRow"] = () => new PivotVisualization("v", OrdersItem()).SetRow("order_date").Rows,
                ["IRows.SetRows"] = () => new PivotVisualization("v", OrdersItem()).SetRows("order_date").Rows,
                ["IColumns.SetColumn"] = () => new PivotVisualization("v", OrdersItem()).SetColumn("order_date").Columns,
                ["IColumns.SetColumns"] = () => new PivotVisualization("v", OrdersItem()).SetColumns("order_date").Columns,
            };
            foreach (var binding in bindings)
                yield return new object[] { binding.Key, binding.Value };
        }

        [Theory]
        [MemberData(nameof(NameBindings))]
        public void BindingByName_WritesDateDimension_WhenFieldIsDeclaredAsDate(string setter, Func<IEnumerable<DimensionColumn>> bind)
        {
            Assert.NotNull(setter);
            AssertYearDimension(Assert.Single(bind()));
        }
    }
}
