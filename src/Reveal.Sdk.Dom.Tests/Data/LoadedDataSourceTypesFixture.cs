using Newtonsoft.Json.Linq;
using Reveal.Sdk.Dom.Data;
using Reveal.Sdk.Dom.Visualizations;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Xunit;

namespace Reveal.Sdk.Dom.Tests.Data
{
    public class LoadedDataSourceTypesFixture
    {
        static RdashDocument CreateSqlDocument()
        {
            var dataSource = new MicrosoftSqlServerDataSource { Title = "SQL", Host = "db", Database = "Sales" };
            var item = new MicrosoftSqlServerDataSourceItem("Orders", "orders", dataSource)
            {
                Fields = new List<IField> { new TextField("region"), new DateField("order_date"), new NumberField("total") },
            };
            var document = new RdashDocument("Orders");
            document.Visualizations.Add(new ColumnChartVisualization("c", item).SetLabel("region").SetValue("total"));
            return document;
        }

        static RdashDocument CreateJoinedDocument()
        {
            var dataSource = new MicrosoftSqlServerDataSource { Title = "SQL", Host = "db", Database = "Northwind" };
            var orders = new MicrosoftSqlServerDataSourceItem("Orders", "Orders", dataSource)
            {
                Fields = new List<IField> { new NumberField("EmployeeID"), new NumberField("Freight") },
            };
            var employees = new MicrosoftSqlServerDataSourceItem("Employees", "Employees", dataSource)
            {
                Fields = new List<IField> { new NumberField("EmployeeID"), new TextField("LastName") },
            };
            orders.Join("E", "EmployeeID", "EmployeeID", employees);
            var document = new RdashDocument("Orders");
            document.Visualizations.Add(new ColumnChartVisualization("By employee", orders).SetLabel("E.LastName").SetValue("Freight"));
            return document;
        }

        static DataSourceItem ItemOf(RdashDocument document, int index) => document.Visualizations[index].DataDefinition.DataSourceItem;

        static string[] FieldNames(DataSourceItem item) => item.Fields.Select(f => f.FieldName).ToArray();

        [Fact]
        public void LoadFromJson_CreatesConnectorClasses_FromProvider()
        {
            var loaded = RdashDocument.LoadFromJson(CreateSqlDocument().ToJsonString());

            var dataSource = Assert.IsType<MicrosoftSqlServerDataSource>(loaded.DataSources[0]);
            Assert.Equal("db", dataSource.Host);
            Assert.Equal("Sales", dataSource.Database);
            var item = Assert.IsType<MicrosoftSqlServerDataSourceItem>(ItemOf(loaded, 0));
            Assert.Equal("orders", item.Table);
        }

        [Fact]
        public void LoadFromJson_GivesItemTheFieldsItsVisualizationDeclares_SoItBuildsNewVisualizations()
        {
            var loaded = RdashDocument.LoadFromJson(CreateSqlDocument().ToJsonString());
            var item = ItemOf(loaded, 0);

            Assert.Equal(new[] { "region", "order_date", "total" }, FieldNames(item));
            Assert.IsType<NumberField>(item.Fields[2]);
            loaded.Visualizations.Add(new ColumnChartVisualization("c2", item).SetLabel("region").SetValue("total"));
            var saved = JObject.Parse(loaded.ToJsonString());
            Assert.Equal(new[] { "region", "order_date", "total" }, saved["Widgets"][1]["DataSpec"]["Fields"].Select(f => (string)f["FieldName"]));
        }

        [Fact]
        public void LoadFromJson_GivesItemTheUnionOfFieldsOfEveryVisualizationUsingIt_FirstDeclarationWinning()
        {
            var loaded = RdashDocument.LoadFromJson(CreateDashboard(
                CreateWidget("a", "orders", "sql", Field("Region", "String"), Field("Total", "Number")),
                CreateWidget("b", "orders", "sql", Field("Total", "String"), Field("Date", "Date")),
                CreateWidget("c", "customers", "sql", Field("Name", "String"))).ToString());

            foreach (var index in new[] { 0, 1 })
            {
                var item = ItemOf(loaded, index);
                Assert.Equal(new[] { "Region", "Total", "Date" }, FieldNames(item));
                Assert.IsType<NumberField>(item.Fields[1]);
            }
            Assert.Equal(new[] { "Name" }, FieldNames(ItemOf(loaded, 2)));
            Assert.NotSame(ItemOf(loaded, 0).Fields[0], ItemOf(loaded, 1).Fields[0]);
            Assert.NotSame(((TabularDataDefinition)loaded.Visualizations[0].DataDefinition).Fields[0], ItemOf(loaded, 0).Fields[0]);
        }

        [Fact]
        public void LoadFromJson_GivesItemOnlyTheFieldIdentity_SoAnotherVisualizationsLabelFilterAndSortingDontReachNewVisualizations()
        {
            var labeled = Field("Region", "String");
            labeled["FieldLabel"] = "Area";
            labeled["UserCaption"] = "Area";
            labeled["Sorting"] = "Asc";
            labeled["Filter"] = new JObject { ["_type"] = "StringFilterType", ["RuleType"] = "Contains", ["Value"] = "North" };
            var calculated = Field("Margin", "Number");
            calculated["IsCalculated"] = true;
            calculated["Expression"] = "[Total] * 0.2";
            calculated["FieldLabel"] = "Profit";
            calculated["UserCaption"] = "Profit";
            var loaded = RdashDocument.LoadFromJson(CreateDashboard(
                CreateWidget("a", "orders", "sql", labeled, Field("Total", "Number"), calculated),
                CreateWidget("b", "orders", "sql", Field("Region", "String"), Field("Total", "Number"))).ToString());

            loaded.Visualizations.Add(new ColumnChartVisualization("c", ItemOf(loaded, 1)).SetLabel("Region").SetValue("Margin"));
            var fields = JObject.Parse(loaded.ToJsonString())["Widgets"][2]["DataSpec"]["Fields"];
            var region = fields.First(f => (string)f["FieldName"] == "Region");
            var margin = fields.First(f => (string)f["FieldName"] == "Margin");

            Assert.Equal("Region", (string)region["FieldLabel"]);
            Assert.Null(region["Filter"]);
            Assert.Equal("None", (string)region["Sorting"]);
            Assert.Equal("Number", (string)margin["FieldType"]);
            Assert.True((bool)margin["IsCalculated"]);
            Assert.Equal("[Total] * 0.2", (string)margin["Expression"]);
            Assert.Equal("Margin", (string)margin["FieldLabel"]);
        }

        [Fact]
        public void LoadFromJson_KeepsBaseClasses_ForProviderWithoutConnectorClass()
        {
            var json = CreateDashboard(CreateWidget("a", "orders", "sql", Field("Region", "String")));
            json["DataSources"][0]["Provider"] = "SOME_FUTURE_PROVIDER";
            var loaded = RdashDocument.LoadFromJson(json.ToString());

            Assert.Equal(typeof(DataSource), loaded.DataSources[0].GetType());
            Assert.Equal(typeof(DataSourceItem), ItemOf(loaded, 0).GetType());
            Assert.Equal(new[] { "Region" }, FieldNames(ItemOf(loaded, 0)));
        }

        [Fact]
        public void LoadFromJson_CreatesHttpAnalysisServicesDataSource_FromItsMode()
        {
            var document = new RdashDocument("Cube");
            document.DataSources.Add(new HttpAnalysisServicesDataSource { Url = "https://ssas.example.com" });
            var loaded = RdashDocument.LoadFromJson(document.ToJsonString());

            var dataSource = Assert.IsType<HttpAnalysisServicesDataSource>(loaded.DataSources[0]);
            Assert.Equal("https://ssas.example.com", dataSource.Url);
        }

        [Fact]
        public void LoadFromJson_CreatesItemClass_ForXmlaVisualization()
        {
            var dataSource = new MicrosoftAnalysisServicesDataSource { Title = "SSAS", Host = "ssas" };
            var item = new MicrosoftAnalysisServicesDataSourceItem("Sales", dataSource) { Catalog = "Adventure Works", Cube = "Sales" };
            var document = new RdashDocument("Cube");
            document.DataSources.Add(dataSource);
            document.Visualizations.Add(new PivotVisualization("p", item));
            var loaded = RdashDocument.LoadFromJson(document.ToJsonString());

            Assert.IsType<MicrosoftAnalysisServicesDataSource>(loaded.DataSources[0]);
            var loadedItem = Assert.IsType<MicrosoftAnalysisServicesDataSourceItem>(ItemOf(loaded, 0));
            Assert.Equal("Sales", loadedItem.Cube);
        }

        [Fact]
        public void LoadFromJson_CreatesExcelFileItem_FromItsProvider()
        {
            var item = new ExcelFileDataSourceItem("Sales", "sales.xlsx", "Orders")
            {
                Fields = new List<IField> { new TextField("Region"), new NumberField("Total") },
            };
            var document = new RdashDocument("Excel");
            document.Visualizations.Add(new ColumnChartVisualization("c", item).SetLabel("Region").SetValue("Total"));
            var json = document.ToJsonString();
            var loaded = RdashDocument.LoadFromJson(json);

            var loadedItem = Assert.IsType<ExcelFileDataSourceItem>(ItemOf(loaded, 0));
            Assert.Equal("local:sales.xlsx", loadedItem.Path);
            Assert.Equal("Orders", loadedItem.Sheet);
            Assert.Equal(json, loaded.ToJsonString());
        }

        [Theory]
        [InlineData("TestRest.rdash", typeof(RestDataSourceItem))]
        [InlineData("TestWebResource.rdash", typeof(WebServiceDataSourceItem))]
        [InlineData("Sales.rdash", typeof(WebServiceDataSourceItem))]
        [InlineData("TestGoogleSheet.rdash", typeof(GoogleSheetsDataSourceItem))]
        [InlineData("TestMySQL.rdash", typeof(MySqlDataSourceItem))]
        public void Load_CreatesItemClasses_ForDashboardsSavedByReveal(string file, Type itemType)
        {
            var loaded = RdashDocument.Load(Path.Combine(Environment.CurrentDirectory, "Dashboards", file));

            foreach (var visualization in loaded.Visualizations.Where(v => v.DataDefinition is TabularDataDefinition))
            {
                var item = visualization.DataDefinition.DataSourceItem;
                Assert.Equal(itemType, item.GetType());
                Assert.NotEmpty(item.Fields);
                Assert.Equal(typeof(DataSourceItem), item.ResourceItem?.GetType() ?? typeof(DataSourceItem));
            }
        }

        [Fact]
        public void Load_CreatesRestItem_WithItsUrl()
        {
            var loaded = RdashDocument.Load(Path.Combine(Environment.CurrentDirectory, "Dashboards", "TestRest.rdash"));

            var item = Assert.IsType<RestDataSourceItem>(ItemOf(loaded, 0));
            Assert.Equal("https://excel2json.io/api/share/6e0f06b3-72d3-4fec-7984-08da43f56bb9", item.Url);
            Assert.Contains(loaded.DataSources, d => d is RestDataSource);
        }

        [Theory]
        [InlineData("TestRest.rdash")]
        [InlineData("TestWebResource.rdash")]
        public void GetDataSourceItem_ReturnsLoadedWebServiceItem_WithoutChangingTheDocument(string file)
        {
            var loaded = RdashDocument.Load(Path.Combine(Environment.CurrentDirectory, "Dashboards", file));
            var json = loaded.ToJsonString();
            var visualization = loaded.Visualizations[0];

            Assert.IsAssignableFrom<WebServiceDataSourceItem>(visualization.GetDataSourceItem());
            Assert.Equal(json, loaded.ToJsonString());
        }

        [Fact]
        public void GetDataSourceItem_KeepsTheLoadedItemFields_SoTheFieldsOfOneVisualizationDontReplaceThem()
        {
            var labeled = Field("Date", "Date");
            labeled["FieldLabel"] = "When";
            labeled["UserCaption"] = "When";
            var loaded = RdashDocument.LoadFromJson(CreateDashboard(
                CreateWidget("a", "orders", "sql", Field("Region", "String"), Field("Total", "Number")),
                CreateWidget("b", "orders", "sql", labeled)).ToString());

            var item = loaded.Visualizations[1].GetDataSourceItem();

            Assert.Same(ItemOf(loaded, 1), item);
            Assert.Equal(new[] { "Region", "Total", "Date" }, FieldNames(item));
            Assert.Equal("Date", item.Fields[2].FieldLabel);
        }

        [Fact]
        public void LoadedRestItem_EditsTheItem_WithoutItsDataSourceObject()
        {
            var loaded = RdashDocument.Load(Path.Combine(Environment.CurrentDirectory, "Dashboards", "TestRest.rdash"));
            var item = Assert.IsType<RestDataSourceItem>(ItemOf(loaded, 0));

            item.Url = "https://example.com/sales.json";
            item.IsAnonymous = true;
            item.AddHeader(HeaderType.Authorization, "token");
            item.Fields = new List<IField> { new TextField("Region") };

            var saved = JObject.Parse(loaded.ToJsonString())["Widgets"][0]["DataSpec"]["DataSourceItem"];
            Assert.Equal("https://example.com/sales.json", (string)saved["ResourceItem"]["Properties"]["Url"]);
            Assert.Equal(new[] { "Region" }, saved["Parameters"]["config"]["columnsConfig"].Select(c => (string)c["key"]));
        }

        [Theory]
        [InlineData("Sales.rdash")]
        [InlineData("TestRest.rdash")]
        [InlineData("TestWebResource.rdash")]
        [InlineData("TestGoogleSheet.rdash")]
        [InlineData("TestMySQL.rdash")]
        [InlineData("TestOracle.rdash")]
        [InlineData("TestMongoDb.rdash")]
        public void ToJsonString_WritesLoadedDashboardAsItWasRead(string file)
        {
            var json = RdashDocument.Load(Path.Combine(Environment.CurrentDirectory, "Dashboards", file)).ToJsonString();

            Assert.Equal(json, RdashDocument.LoadFromJson(json).ToJsonString());
        }

        [Theory]
        [InlineData(DataSourceProvider.MicrosoftSqlServer, typeof(MicrosoftSqlServerDataSourceItem))]
        [InlineData(DataSourceProvider.MicrosoftAzureSqlServer, typeof(MicrosoftAzureSqlServerDataSourceItem))]
        [InlineData(DataSourceProvider.MicrosoftAzureSynapseAnalytics, typeof(MicrosoftAzureSynapseAnalyticsDataSourceItem))]
        [InlineData(DataSourceProvider.MySQL, typeof(MySqlDataSourceItem))]
        [InlineData(DataSourceProvider.PostgreSQL, typeof(PostgreSqlDataSourceItem))]
        [InlineData(DataSourceProvider.Snowflake, typeof(SnowflakeDataSourceItem))]
        [InlineData(DataSourceProvider.MongoDB, typeof(MongoDbDataSourceItem))]
        public void LoadFromJson_DoesNotAddServerAggregation_ToAnItemSavedWithoutIt(string provider, Type itemType)
        {
            var json = CreateDashboard(CreateWidget("a", "orders", "sql", Field("Region", "String")));
            json["DataSources"][0]["Provider"] = provider;
            var loaded = RdashDocument.LoadFromJson(json.ToString());

            var item = ItemOf(loaded, 0);
            Assert.IsType(itemType, item);
            Assert.False(((IProcessDataOnServer)item).ProcessDataOnServer);
            Assert.Null(JObject.Parse(loaded.ToJsonString())["Widgets"][0]["DataSpec"]["DataSourceItem"]["Properties"]["ServerAggregation"]);
        }

        [Fact]
        public void LoadFromJson_GivesItemItsJoins_SoAVisualizationAddedOnItWritesTheSameAdditionalTables()
        {
            var loaded = RdashDocument.LoadFromJson(CreateJoinedDocument().ToJsonString());
            var item = ItemOf(loaded, 0);
            loaded.Visualizations.Add(new BarChartVisualization("Also by employee", item).SetLabel("E.LastName").SetValue("Freight"));

            var widgets = JObject.Parse(loaded.ToJsonString())["Widgets"];
            Assert.True(JToken.DeepEquals(widgets[0]["DataSpec"]["AdditionalTables"], widgets[1]["DataSpec"]["AdditionalTables"]));
            Assert.Equal(new[] { "E" }, widgets[1]["DataSpec"]["AdditionalTables"].Select(t => (string)t["Alias"]));
            var condition = widgets[1]["DataSpec"]["AdditionalTables"][0]["JoinConditions"][0];
            Assert.Equal("[EmployeeID]", (string)condition["LeftFieldName"]);
            Assert.Equal("E.[EmployeeID]", (string)condition["RightFieldName"]);
        }

        [Fact]
        public void LoadFromJson_GivesItemOnlyItsOwnVisualizationsJoins_AsRevealNamesEachVisualizationsTablesOnItsOwn()
        {
            var document = CreateJoinedDocument();
            var orders = ItemOf(document, 0);
            var dataSource = (MicrosoftSqlServerDataSource)orders.DataSource;
            MicrosoftSqlServerDataSourceItem SameItem() => new MicrosoftSqlServerDataSourceItem("Orders", "Orders", dataSource)
            {
                Id = orders.Id,
                Fields = new List<IField> { new NumberField("EmployeeID"), new NumberField("CustomerID"), new NumberField("Freight") },
            };
            var unjoined = SameItem();
            unjoined.ProcessDataOnServer = true;
            // Another table under the alias of the first visualization's, as the Reveal editor writes it.
            var byCustomer = SameItem();
            var customers = new MicrosoftSqlServerDataSourceItem("Customers", "Customers", dataSource)
            {
                Fields = new List<IField> { new NumberField("CustomerID"), new TextField("CompanyName") },
            };
            byCustomer.Join("E", "CustomerID", "CustomerID", customers);
            document.Visualizations.Insert(0, new ColumnChartVisualization("Unjoined", unjoined).SetLabel("EmployeeID").SetValue("Freight"));
            document.Visualizations.Add(new ColumnChartVisualization("By customer", byCustomer).SetLabel("E.CompanyName").SetValue("Freight"));
            var loaded = RdashDocument.LoadFromJson(document.ToJsonString());

            Assert.Equal(new[] { "EmployeeID", "CustomerID", "Freight" }, FieldNames(ItemOf(loaded, 0)));
            Assert.Equal(new[] { "EmployeeID", "CustomerID", "Freight", "E.CustomerID", "E.CompanyName" }, FieldNames(ItemOf(loaded, 2)));
            loaded.Visualizations.Add(new BarChartVisualization("Unjoined", ItemOf(loaded, 0)).SetLabel("EmployeeID").SetValue("Freight"));
            loaded.Visualizations.Add(new BarChartVisualization("By customer", ItemOf(loaded, 2)).SetLabel("E.CompanyName").SetValue("Freight"));

            var widgets = JObject.Parse(loaded.ToJsonString())["Widgets"];
            Assert.Empty(widgets[3]["DataSpec"]["AdditionalTables"]);
            Assert.True((bool)widgets[3]["DataSpec"]["DataSourceItem"]["Properties"]["ServerAggregation"]);
            Assert.True(JToken.DeepEquals(widgets[2]["DataSpec"]["AdditionalTables"], widgets[4]["DataSpec"]["AdditionalTables"]));
            Assert.Equal("Customers", (string)widgets[4]["DataSpec"]["AdditionalTables"][0]["DataSpec"]["DataSourceItem"]["Title"]);
        }

        [Fact]
        public void LoadFromJson_KeepsAJoinedTablesFieldFiltersAndTransposition_InAVisualizationAddedOnTheLoadedItem()
        {
            var json = JObject.Parse(CreateJoinedDocument().ToJsonString());
            var joined = json["Widgets"][0]["DataSpec"]["AdditionalTables"][0]["DataSpec"];
            joined["Fields"][1]["Filter"] = new JObject { ["_type"] = "StringFilterType", ["RuleType"] = "StartsWith", ["Value"] = "D" };
            joined["IsTransposed"] = true;
            joined["TransposedFields"] = new JArray(joined["Fields"][1].DeepClone());
            var loaded = RdashDocument.LoadFromJson(json.ToString());
            loaded.Visualizations.Add(new BarChartVisualization("Also by employee", ItemOf(loaded, 0)).SetLabel("E.LastName").SetValue("Freight"));

            var widgets = JObject.Parse(loaded.ToJsonString())["Widgets"];
            Assert.True(JToken.DeepEquals(widgets[0]["DataSpec"]["AdditionalTables"], widgets[1]["DataSpec"]["AdditionalTables"]));
            var table = widgets[1]["DataSpec"]["AdditionalTables"][0]["DataSpec"];
            Assert.True((bool)table["IsTransposed"]);
            Assert.Equal(new[] { "LastName" }, table["TransposedFields"].Select(f => (string)f["FieldName"]));
            Assert.Equal("D", (string)table["Fields"][1]["Filter"]["Value"]);
        }

        [Fact]
        public void ToJsonString_WritesBuiltDashboardAsItWasRead()
        {
            foreach (var document in new[] { CreateSqlDocument(), CreateJoinedDocument() })
            {
                var json = document.ToJsonString();
                Assert.Equal(json, RdashDocument.LoadFromJson(json).ToJsonString());
            }
        }

        static JObject Field(string name, string type) => new JObject { ["FieldName"] = name, ["FieldType"] = type, ["IsCalculated"] = false };

        static JObject CreateWidget(string id, string itemId, string dataSourceId, params JObject[] fields) => JObject.FromObject(new
        {
            _type = "WidgetType", Id = id, Title = id, RowSpan = 10, ColumnSpan = 10, IsTitleVisible = true,
            DataSpec = new
            {
                _type = "TabularDataSpecType", IsTransposed = false, Expiration = 1440, Bindings = new { Bindings = new object[0] },
                DataSourceItem = new { _type = "DataSourceItemType", Id = itemId, Title = itemId, DataSourceId = dataSourceId, HasTabularData = true, HasAsset = false, Properties = new { Table = itemId }, Parameters = new { } },
                Fields = fields,
            },
            VisualizationDataSpec = new { _type = "GridVisualizationDataSpecType", Columns = new[] { new { _type = "TabularColumnSpecType", FieldName = (string)fields[0]["FieldName"] } } },
            VisualizationSettings = new { _type = "GridVisualizationSettingsType", VisualizationType = "GRID" },
        });

        static JObject CreateDashboard(params JObject[] widgets) => JObject.FromObject(new
        {
            Title = "Loaded", FormatVersion = 8, ThemeName = "rvDashboardMountainTheme", UseAutoLayout = true,
            DataSources = new[] { new { _type = "DataSourceType", Id = "sql", Provider = "SQLSERVER", Description = "SQL", Subtitle = "", Properties = new { Host = "db", Database = "Sales" } } },
            Widgets = widgets,
        });
    }
}
