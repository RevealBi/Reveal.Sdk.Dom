using Moq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Reveal.Sdk.Dom.Data;
using Reveal.Sdk.Dom.Filters;
using Reveal.Sdk.Dom.Visualizations;
using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;
using System.Reflection;

namespace Reveal.Sdk.Dom.Tests.Visualizations.Extensions
{
    public class IVisualizationExtensionsFixture
    {
        [Fact]
        public void SetPosition_UpdateRowAndColumnSpan_WithoutCondition()
        {
            // Arrange
            var mockVisualization = new Mock<IVisualization>();
            mockVisualization.SetupProperty(v => v.RowSpan);
            mockVisualization.SetupProperty(v => v.ColumnSpan);
            var visualization = mockVisualization.Object;

            var rowSpan = 10;
            var columnSpan = 20;

            // Act
            var updatedVisualization = visualization.SetPosition(rowSpan, columnSpan);

            // Assert
            Assert.Equal(rowSpan, updatedVisualization.RowSpan);
            Assert.Equal(columnSpan, updatedVisualization.ColumnSpan);
            Assert.Same(visualization, updatedVisualization);
        }

        [Fact]
        public void AddDataFilter_UpdateDataDefinition_ForTabularDataDefinition()
        {
            // Arrange
            var mockVS = new Mock<IVisualization>() { };
            var dataDefinition = new TabularDataDefinition()
            {
                Fields = new List<IField>()
                {
                    new Mock_Field("testField")
                }
            };
            mockVS.SetupGet(p => p.DataDefinition).Returns(dataDefinition);
            var visualization = mockVS.Object;

            var filter = new Mock_IFilter();
            var vsDataDefinitionFields = (visualization.DataDefinition as TabularDataDefinition).Fields;

            // Act
            visualization.AddDataFilter("testField", filter);

            // Assert
            Assert.Equal(filter, ((FieldBase<Mock_IFilter>)(vsDataDefinitionFields.First())).DataFilter);
        }

        [Fact]
        public void AddDataFilter_ThrowException_WithNotFoundField()
        {
            // Arrange
            var mockVS = new Mock<IVisualization>() { };
            var dataDefinition = new TabularDataDefinition();
            var field = new Mock_Field("testField");
            dataDefinition.Fields.Add(field);
            mockVS.SetupGet(p => p.DataDefinition).Returns(dataDefinition);
            var visualization = mockVS.Object;

            var filter = new Mock_IFilter();
            var vsDataDefinitionFields = (visualization.DataDefinition as TabularDataDefinition).Fields;

            // Act
            var action = () => visualization.AddDataFilter("NotFoundField", filter);

            // Assert
            var ex = Assert.Throws<Exception>(action);
            Assert.Equal("AddDataFilter: Field NotFoundField cannot be found.", ex.Message);
        }

        [Fact]
        public void AddDataFilter_ThrowException_WithGeneralException()
        {
            // Arrange
            var mockVS = new Mock<IVisualization>() { };
            var dataDefinition = new TabularDataDefinition();
            var field = new Mock_Field("testField");
            dataDefinition.Fields.Add(field);
            mockVS.SetupGet(p => p.DataDefinition).Returns(dataDefinition);
            var visualization = mockVS.Object;

            var filter = new TextFilter();
            var vsDataDefinitionFields = (visualization.DataDefinition as TabularDataDefinition).Fields;

            // Act
            var action = () => visualization.AddDataFilter("testField", filter);

            // Assert
            var ex = Assert.Throws<Exception>(action);
            Assert.Equal($"AddDataFilter: Field testField is not compatible with {filter.GetType()}.", ex.Message);
        }

        [Fact]
        public void AddFilter_AddQuickFilter_DataDefinitionIsTabular()
        {
            // Arrange
            var mockVS = new Mock<IVisualization>() { };

            var dataDefinition = new TabularDataDefinition();

            var fieldName = "testField";
            var field = new TextField(fieldName);
            dataDefinition.Fields.Add(field);

            mockVS.SetupGet(p => p.DataDefinition).Returns(dataDefinition);
            var visualization = mockVS.Object;
            var expectedQuickFilter = new VisualizationFilter(fieldName);

            // Act
            visualization.AddFilter(fieldName);

            // Assert
            Assert.Equivalent(expectedQuickFilter, (visualization.DataDefinition as TabularDataDefinition).QuickFilters.FirstOrDefault());
        }

        [Fact]
        public void AddFilter_AddQuickFilters_DataDefinitionIsTabular()
        {
            // Arrange
            var mockVS = new Mock<IVisualization>() { };

            var dataDefinition = new TabularDataDefinition();

            var fieldNames = new List<string>() { "Field1", "Field2" };
            foreach (var fieldName in fieldNames)
            {
                dataDefinition.Fields.Add(new TextField(fieldName));
            }

            mockVS.SetupGet(p => p.DataDefinition).Returns(dataDefinition);
            var visualization = mockVS.Object;
            var expectedQuickFilters = new List<VisualizationFilter>();
            foreach (var fieldName in fieldNames)
            {
                expectedQuickFilters.Add(new VisualizationFilter(fieldName));
            }

            // Act
            visualization.AddFilters(fieldNames.ToArray());

            // Assert
            Assert.Equivalent(expectedQuickFilters, (visualization.DataDefinition as TabularDataDefinition).QuickFilters);
        }

        [Fact]
        public void ConnectDashboardFilter_BindDateFilter_ConnectDateFilterAndWithoutFieldName()
        {
            // Arrange
            var mockVS = new Mock<IVisualization>() { };

            var dataDefinition = new TabularDataDefinition();
            dataDefinition.Fields.Add(new DateField("Date"));

            mockVS.SetupGet(p => p.DataDefinition).Returns(dataDefinition);
            mockVS.SetupGet(p => p.FilterBindings).Returns(new List<Binding>());
            var visualization = mockVS.Object;

            var dateFilter = new DashboardDateFilter(DateFilterRule.Last(1, PeriodType.Year));
            var expectedBinding = new DashboardDateFilterBinding(dateFilter, "Date");

            // Act
            visualization.ConnectDashboardFilter(dateFilter);

            // Assert
            Assert.Equivalent(expectedBinding, visualization.FilterBindings.FirstOrDefault());
        }

        [Fact]
        public void ConnectDashboardFilter_BindDataFilter_ConnectDataFilterAndWithoutFieldName()
        {
            // Arrange
            var mockVS = new Mock<IVisualization>() { };

            var dataDefinition = new TabularDataDefinition();

            mockVS.SetupGet(p => p.DataDefinition).Returns(dataDefinition);
            mockVS.SetupGet(p => p.FilterBindings).Returns(new List<Binding>());
            var visualization = mockVS.Object;

            var dataFilter = new DashboardDataFilter();
            var expectedBinding = new DashboardDataFilterBinding(dataFilter);

            // Act
            visualization.ConnectDashboardFilter(dataFilter);

            // Assert
            Assert.Equivalent(expectedBinding, visualization.FilterBindings.FirstOrDefault());
        }

        [Fact]
        public void ConnectDashboardFilter_BindDateFilter_ConnectDateFilterAndWithFieldName()
        {
            // Arrange
            var mockVS = new Mock<IVisualization>() { };

            var dataDefinition = new TabularDataDefinition();

            mockVS.SetupGet(p => p.DataDefinition).Returns(dataDefinition);
            mockVS.SetupGet(p => p.FilterBindings).Returns(new List<Binding>());
            var visualization = mockVS.Object;

            var dateFieldName = "TestDate";
            var dateFilter = new DashboardDateFilter(DateFilterRule.Last(1, PeriodType.Year));
            var expectedBinding = new DashboardDateFilterBinding(dateFilter, dateFieldName);

            // Act
            visualization.ConnectDashboardFilter(dateFilter, dateFieldName);

            // Assert
            Assert.Equivalent(expectedBinding, visualization.FilterBindings.FirstOrDefault());
        }

        [Fact]
        public void ConnectDashboardFilter_BindDataFilter_ConnectDataFilterAndWithFieldName()
        {
            // Arrange
            var mockVS = new Mock<IVisualization>() { };

            var dataDefinition = new TabularDataDefinition();

            mockVS.SetupGet(p => p.DataDefinition).Returns(dataDefinition);
            mockVS.SetupGet(p => p.FilterBindings).Returns(new List<Binding>());
            var visualization = mockVS.Object;

            var dataFieldName = "TestDate";
            var dataFilter = new DashboardDataFilter();
            var expectedBinding = new DashboardDataFilterBinding(dataFilter, dataFieldName);

            // Act
            visualization.ConnectDashboardFilter(dataFilter, dataFieldName);

            // Assert
            Assert.Equivalent(expectedBinding, visualization.FilterBindings.FirstOrDefault());
        }

        [Fact]
        public void ConnectDashboardFilters_BindDataFilters_WithDifferentFilterTypes()
        {
            // Arrange
            var mockVS = new Mock<IVisualization>() { };

            var dataDefinition = new TabularDataDefinition();
            dataDefinition.Fields.Add(new DateField("Date"));

            mockVS.SetupGet(p => p.DataDefinition).Returns(dataDefinition);
            mockVS.SetupGet(p => p.FilterBindings).Returns(new List<Binding>());
            var visualization = mockVS.Object;

            var dateFilter = new DashboardDateFilter(DateFilterRule.Last(1, PeriodType.Year));
            var dataFilter = new DashboardDataFilter();
            var dashboardFilters = new List<DashboardFilter>()
            {
                dateFilter,
                dataFilter
            };
            var expectedDashboardFilterBindings = new List<Binding>()
            {
                new DashboardDateFilterBinding(dateFilter, "Date"),
                new DashboardDataFilterBinding(dataFilter)
            };

            // Act
            visualization.ConnectDashboardFilters(dashboardFilters.ToArray());

            // Assert
            Assert.Equivalent(expectedDashboardFilterBindings, visualization.FilterBindings);
        }

        [Theory]
        [InlineData(typeof(DateField))]
        [InlineData(typeof(DateTimeField))]
        public void ConnectDashboardFilter_WithoutFieldName_BindsTheOnlyDateField(Type dateFieldType)
        {
            var dateField = (IField)Activator.CreateInstance(dateFieldType, "order_date");
            var visualization = new GridVisualization(Orders(new TextField("region"), dateField, new NumberField("total")));
            var dateFilter = new DashboardDateFilter("Order date", DateFilterRule.AllTime);

            visualization.ConnectDashboardFilter(dateFilter);

            Assert.Equal(new[] { "order_date" }, BoundFieldNames(visualization));
        }

        [Fact]
        public void ConnectDashboardFilters_WithDateAndDataFilters_BindsTheOnlyDateField()
        {
            var orders = Orders(new TextField("region"), new DateField("order_date"), new NumberField("total"));
            var visualization = new GridVisualization(orders);
            var dateFilter = new DashboardDateFilter("Order date", DateFilterRule.AllTime);
            var regionFilter = new DashboardDataFilter("region", orders);

            visualization.ConnectDashboardFilters(dateFilter, regionFilter);

            Assert.Equal(new[] { "order_date", "region" }, BoundFieldNames(visualization));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(2)]
        public void ConnectDashboardFilter_WithoutFieldName_ThrowsUnlessTheItemHasOneDateField(int dateFieldCount)
        {
            var fields = new List<IField> { new TextField("region"), new NumberField("total") };
            for (var i = 0; i < dateFieldCount; i++)
                fields.Add(new DateField($"date{i}"));
            var dateFilter = new DashboardDateFilter("Order date", DateFilterRule.AllTime);

            var connectOne = Assert.Throws<InvalidOperationException>(() => new GridVisualization(Orders(fields.ToArray())).ConnectDashboardFilter(dateFilter));
            var connectMany = Assert.Throws<InvalidOperationException>(() => new GridVisualization(Orders(fields.ToArray())).ConnectDashboardFilters(dateFilter));

            Assert.Contains("field name", connectOne.Message);
            Assert.Contains("field name", connectMany.Message);
        }

        [Fact]
        public void ConnectDashboardFilter_WithoutFieldName_BindsTheDateFieldNamedDateWhenTheItemHasSeveral()
        {
            var visualization = new GridVisualization(Orders(new DateTimeField("ShipDate"), new DateField("Date")));
            var dateFilter = new DashboardDateFilter("Order date", DateFilterRule.AllTime);

            visualization.ConnectDashboardFilter(dateFilter);

            Assert.Equal(new[] { "Date" }, BoundFieldNames(visualization));
        }

        [Fact]
        public void ConnectDashboardFilter_WithFieldName_BindsThatFieldWhenTheItemHasSeveralDateFields()
        {
            var visualization = new GridVisualization(Orders(new DateField("order_date"), new DateTimeField("ship_date")));
            var dateFilter = new DashboardDateFilter("Ship date", DateFilterRule.AllTime);

            visualization.ConnectDashboardFilter(dateFilter, "ship_date");

            Assert.Equal(new[] { "ship_date" }, BoundFieldNames(visualization));
        }

        private static DataSourceItem Orders(params IField[] fields) =>
            new DataSourceItemFactory().Create(DataSourceType.REST, "Orders", "orders").SetFields(fields);

        private static string[] BoundFieldNames(IVisualization visualization) =>
            JObject.Parse(JsonConvert.SerializeObject(visualization))["DataSpec"]["Bindings"]["Bindings"]
                .Select(binding => (string)binding["Source"]["FieldName"]).ToArray();

        private class Mock_IFilter : IFilter { }

        private class Mock_Field : FieldBase<Mock_IFilter>
        {
            public Mock_Field(string fieldName) : base(fieldName)
            { }
        }
    }
}
