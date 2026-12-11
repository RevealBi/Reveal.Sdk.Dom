using Xunit;
using Moq;
using Reveal.Sdk.Dom.Data;
using Reveal.Sdk.Dom.Visualizations;
using System.Collections.Generic;
using Xunit.Sdk;
using Newtonsoft.Json.Linq;
using System.Runtime.Serialization;
using Newtonsoft.Json;
using Reveal.Sdk.Dom.Core.Utilities;
using System;
using Reveal.Sdk.Dom.Filters;

namespace Reveal.Sdk.Dom.Tests.Visualizations
{
    public class VisualizationFixture
    {
        [Fact]
        public void Constructor_SetTitleAndChartType_WhenConstructedWithoutDatasource()
        {
            // Arrange
            var testTitle = "testTitle";

            // Act
            var visualization = new Mock<Visualization>(testTitle, null) { CallBase = true }.Object;

            // Assert
            Assert.Equal(testTitle, visualization.Title);
            Assert.Equal(ChartType.Unknown, visualization.ChartType);
        }


        [Fact]
        public void Constructor_UseTabularDataDefinition_WhenUseTabularDataSource()
        {
            // Arrange
            var dataSource = new DataSource();
            var dataSourceItem = new DataSourceItem
            {
                DataSource = dataSource,
                HasTabularData = true,
                Fields = new List<IField>
                {
                    new TextField("A"),
                    new TextField("B"),
                    new TextField("C"),
                    new TextField("D"),
                }
            };

            // Mock join tables
            var leftJoinFieldName = "left";
            var rightJoinFieldName = "right";
            var aliasName = "Alias";
            var joinConditions = new List<JoinCondition> { new JoinCondition(leftJoinFieldName, rightJoinFieldName) };
            var dataSourceItemToJoin = new DataSourceItem();

            dataSourceItem.Join(aliasName, leftJoinFieldName, rightJoinFieldName, dataSourceItemToJoin);

            // Act
            var mock = new Mock<Visualization>("testTitle", dataSourceItem) { CallBase = true };
            var visualization = mock.Object;

            // Assert
            Assert.IsType<TabularDataDefinition>(visualization.DataDefinition);
            Assert.Equal(dataSourceItem, visualization.DataDefinition.DataSourceItem);
            Assert.Equal(dataSourceItem.Fields.Count, (visualization.DataDefinition as TabularDataDefinition).Fields.Count);
            Assert.Equal(dataSourceItem.JoinTables.Count, (visualization.DataDefinition as TabularDataDefinition).JoinTables.Count);
        }

        [Fact]
        public void Constructor_UseXmlaDataDefinition_WhenNotUseTabularDataSource()
        {
            // Arrange
            var dataSource = new DataSource();
            var dataSourceItem = new DataSourceItem
            {
                DataSource = dataSource,
                HasTabularData = false,
            };

            // Act
            var visualization = new Mock<Visualization>("testTitle", dataSourceItem) { CallBase = true }.Object;

            // Assert
            Assert.IsType<XmlaDataDefinition>(visualization.DataDefinition);
        }

        [Fact]
        public void Constructor_UseResourceDataDefinition_WhenDataSourceItemIsAsset()
        {
            // Arrange
            var dataSource = new DataSource();
            var dataSourceItem = new DataSourceItem
            {
                DataSource = dataSource,
                HasTabularData = false,
                HasAsset = true,
            };

            // Act
            var visualization = new Mock<Visualization>("testTitle", dataSourceItem) { CallBase = true }.Object;

            // Assert
            Assert.IsType<ResourceDataDefinition>(visualization.DataDefinition);
            Assert.Same(dataSourceItem, visualization.DataDefinition.DataSourceItem);
        }

        [Fact]
        public void Id_IsUnique_WhenConstructed()
        {
            // Arrange
            var dataSourceItem = new DataSourceItem();

            // Act
            var visualization = new Mock<Visualization>("testTitle", dataSourceItem) { CallBase = true }.Object;
            var visualization2 = new Mock<Visualization>("testTitle2", dataSourceItem) { CallBase = true }.Object;

            // Assert
            Assert.NotEmpty(visualization.Id);
            Assert.NotEmpty(visualization2.Id);
            Assert.NotEqual(visualization.Id, visualization2.Id);
        }

        [Fact]
        public void Constructor_SizesTheVisualization10ColumnsBy20Rows_WhenConstructed()
        {
            // Act
            var visualization = new Mock<Visualization>("testTitle", null) { CallBase = true }.Object;

            // Assert
            Assert.Equal(10, visualization.ColumnSpan);
            Assert.Equal(20, visualization.RowSpan);
        }

        [Fact]
        public void Save_WritesTheDefaultSize_ForANewVisualization()
        {
            // Arrange
            var document = new RdashDocument("Sales");
            document.Visualizations.Add(new TextBoxVisualization("Notes"));

            // Act
            var widget = JObject.Parse(document.ToJsonString())["Widgets"][0];

            // Assert
            Assert.Equal(10, widget["ColumnSpan"].Value<int>());
            Assert.Equal(20, widget["RowSpan"].Value<int>());
        }

        [Theory]
        [InlineData(60, 30)]
        [InlineData(0, 0)]
        public void Load_KeepsTheSizeOfAVisualization(int columnSpan, int rowSpan)
        {
            // Arrange: 0 is the size dashboards saved before the default existed have
            var document = new RdashDocument("Sales");
            document.Visualizations.Add(new TextBoxVisualization("Notes") { ColumnSpan = columnSpan, RowSpan = rowSpan });

            // Act
            var loaded = RdashDocument.LoadFromJson(document.ToJsonString());

            // Assert
            Assert.Equal(columnSpan, loaded.Visualizations[0].ColumnSpan);
            Assert.Equal(rowSpan, loaded.Visualizations[0].RowSpan);
        }

        [Theory]
        [InlineData(true, true, 0, 0)]
        [InlineData(true, false, 0, 30)]
        [InlineData(false, true, 60, 0)]
        public void Load_ReadsAMissingSizeAs0_LikeReveal(bool removeColumnSpan, bool removeRowSpan, int expectedColumnSpan, int expectedRowSpan)
        {
            // Arrange
            var document = new RdashDocument("Sales");
            document.Visualizations.Add(new TextBoxVisualization("Notes") { ColumnSpan = 60, RowSpan = 30 });
            var json = JObject.Parse(document.ToJsonString());
            var widget = (JObject)json["Widgets"][0];
            if (removeColumnSpan) widget.Remove("ColumnSpan");
            if (removeRowSpan) widget.Remove("RowSpan");

            // Act
            var loaded = RdashDocument.LoadFromJson(json.ToString());

            // Assert
            Assert.Equal(expectedColumnSpan, loaded.Visualizations[0].ColumnSpan);
            Assert.Equal(expectedRowSpan, loaded.Visualizations[0].RowSpan);
        }

        [Fact]
        public void FilterBindings_EqualDataDefinitionBindings_WhenUsed()
        {
            // Arrange
            var dataSourceItem = new DataSourceItem();
            var mock = new Mock<Visualization>("testTitle", dataSourceItem) { CallBase = true };
            var visualization = mock.Object;
            var testBindings = new DataSpecBindings();
            ((DataDefinitionBase)visualization.DataDefinition).Bindings = testBindings;

            // Act
            var filterBindings = visualization.FilterBindings;

            // Assert
            Assert.Equal(testBindings.Bindings, filterBindings);
        }

        [Fact]
        public void GetDataSourceItem_ReturnsCorrectDataSourceItem_Always()
        {
            // Arrange
            var dataSource = new DataSource()
            {
                Id = "DataSourceId",
            };
            var dataSourceItem = new DataSourceItem
            {
                DataSource = dataSource,
                Fields = new List<IField>
                {
                    new TextField("A"),
                    new TextField("B"),
                    new TextField("C"),
                    new TextField("D"),
                }
            };

            var mock = new Mock<Visualization>("testTitle", dataSourceItem) { CallBase = true };
            var visualization = mock.Object;

            var document = new RdashDocument();

            document.Visualizations.Add(visualization);

            RdashDocumentValidator.Validate(document);

            // Act
            var dataSourceItemResult = visualization.GetDataSourceItem();

            // Assert
            Assert.Equal(dataSourceItem, dataSourceItemResult);
            Assert.Equal(dataSourceItemResult.DataSource.Id, dataSource.Id);
        }

        [Fact]
        public void GetDataSourceItem_ReturnsCorrectResourceItemDataSource_WhenSetResourceItem()
        {
            // Arrange
            var dataSource = new DataSource()
            {
                Id = "DataSourceId",
            };
            var dataSourceResourceItem = new DataSource()
            {
                Id = "dataSourceResourceItemId",
            };
            var dataSourceItem = new DataSourceItem
            {
                DataSource = dataSource,
                Fields = new List<IField>
                {
                    new TextField("A"),
                    new TextField("B"),
                    new TextField("C"),
                    new TextField("D"),
                }
            };
            dataSourceItem.ResourceItem = new DataSourceItem()
            {
                DataSource = dataSourceResourceItem,
                Id = "ResourceItem",
            };

            var mock = new Mock<Visualization>("testTitle", dataSourceItem) { CallBase = true };
            var visualization = mock.Object;

            var document = new RdashDocument();
            document.DataSources.Add(dataSourceResourceItem);
            document.Visualizations.Add(visualization);

            RdashDocumentValidator.Validate(document);

            // Act
            var dataSourceItemResult = visualization.GetDataSourceItem();

            // Assert
            Assert.Equal(dataSourceItemResult.ResourceItemDataSource.Id, dataSourceResourceItem.Id);
        }

        [Fact]
        public void GetDataSourceItem_LeavesTheSharedItemFieldsAsTheyAre()
        {
            // Arrange
            var dataSourceItem = new DataSourceItem
            {
                HasTabularData = true,
                Fields = new List<IField> { new TextField("Region"), new NumberField("Sales"), new NumberField("Cost") }
            };
            var chart = new ColumnChartVisualization("Chart", dataSourceItem);
            var chartFields = ((TabularDataDefinition)chart.DataDefinition).Fields;
            chartFields[0].FieldLabel = "Area";
            chartFields.RemoveAt(2);

            // Act
            var dataSourceItemResult = chart.GetDataSourceItem();
            var grid = new GridVisualization("Grid", dataSourceItem);

            // Assert
            Assert.Same(dataSourceItem, dataSourceItemResult);
            var gridFields = ((TabularDataDefinition)grid.DataDefinition).Fields;
            Assert.Equal(new[] { "Region", "Sales", "Cost" }, gridFields.ConvertAll(f => f.FieldName));
            Assert.Equal("Region", gridFields[0].FieldLabel);
        }

        [Fact]
        public void GetDataSourceItem_KeepsTheItemDataSource_WhenTheDocumentDoesntHoldItYet()
        {
            // Arrange
            var dataSource = new MicrosoftSqlServerDataSource { Host = "h", Database = "db" };
            var resourceItemDataSource = new DataSource { Id = "ResourceDataSource" };
            var dataSourceItem = new MicrosoftSqlServerDataSourceItem("Orders", dataSource)
            {
                Table = "Orders",
                Fields = new List<IField> { new TextField("Region"), new NumberField("Sales") }
            };
            dataSourceItem.ResourceItem = new DataSourceItem { DataSource = resourceItemDataSource };
            dataSourceItem.ResourceItemDataSource = resourceItemDataSource;
            var document = new RdashDocument("d");
            var grid = new GridVisualization("g", dataSourceItem).SetColumns("Region");
            document.Visualizations.Add(grid);

            // Act
            var dataSourceItemResult = grid.GetDataSourceItem();

            // Assert
            Assert.Same(dataSource, dataSourceItemResult.DataSource);
            Assert.Equal(dataSource.Id, dataSourceItemResult.DataSourceId);
            Assert.Same(resourceItemDataSource, dataSourceItemResult.ResourceItemDataSource);
            var reloaded = RdashDocument.LoadFromJson(document.ToJsonString());
            Assert.Contains(reloaded.DataSources, x => x.Id == dataSource.Id);
            Assert.Equal(dataSource.Id, reloaded.Visualizations[0].GetDataSourceItem().DataSourceId);
        }

        [Fact]
        public void GetDataSourceItem_ReturnsTheItemWithItsOwnFields_WhenUseTabularData()
        {
            // Arrange
            var dataSource = new DataSource()
            {
                Id = "DataSourceId",
            };
            var dataSourceResourceItem = new DataSource()
            {
                Id = "dataSourceResourceItemId",
            };
            var dataSourceItem = new DataSourceItem
            {
                DataSource = dataSource,
                HasTabularData = true,
                Fields = new List<IField>
                {
                    new TextField("A"),
                    new TextField("B"),
                    new TextField("C"),
                    new TextField("D"),
                }
            };
            dataSourceItem.ResourceItem = new DataSourceItem()
            {
                DataSource = dataSourceResourceItem,
                Id = "ResourceItem",
            };

            var mock = new Mock<Visualization>("testTitle", dataSourceItem) { CallBase = true };
            var visualization = mock.Object;

            var document = new RdashDocument();
            document.DataSources.Add(dataSourceResourceItem);
            document.Visualizations.Add(visualization);

            RdashDocumentValidator.Validate(document);

            // Act
            var dataSourceItemResult = visualization.GetDataSourceItem();

            // Assert
            Assert.Equal(dataSourceItem, dataSourceItemResult);
            Assert.Equal(new[] { "A", "B", "C", "D" }, dataSourceItemResult.Fields.ConvertAll(f => f.FieldName));
            Assert.Equal(dataSourceItemResult.DataSource.Id, dataSource.Id);
            Assert.Equal(dataSourceItemResult.ResourceItemDataSource.Id, dataSourceResourceItem.Id);
        }

        [Fact]
        public void UpdateDataSourceItem_UpdateNewDataSourceItem_WithTabularDSItem()
        {
            // Arrange
            var dataSource = new DataSource()
            {
                Id = "DataSourceId",
            };

            var dataSourceItem = new DataSourceItem
            {
                DataSource = dataSource,
                HasTabularData = true,
                Fields = new List<IField>
                {
                    new TextField("A"),
                    new TextField("B"),
                }
            };

            var mock = new Mock<Visualization>("testTitle", dataSourceItem) { CallBase = true };
            var visualization = mock.Object;

            var newDataSource = new DataSource();
            var newDataSourceItem = new DataSourceItem
            {
                DataSource = newDataSource,
                HasTabularData = true,
                Fields = new List<IField>
                {
                    new TextField("A1"),
                    new TextField("B2"),
                    new TextField("C3"),
                    new TextField("D4"),
                }
            };

            // Mock join tables
            var leftJoinFieldName = "left";
            var rightJoinFieldName = "right";
            var aliasName = "Alias";
            var joinConditions = new List<JoinCondition> { new JoinCondition(leftJoinFieldName, rightJoinFieldName) };
            var dataSourceItemToJoin = new DataSourceItem();

            newDataSourceItem.Join(aliasName, leftJoinFieldName, rightJoinFieldName, dataSourceItemToJoin);

            // Act
            visualization.UpdateDataSourceItem(newDataSourceItem);

            // Assert
            Assert.Equal(newDataSourceItem, visualization.DataDefinition.DataSourceItem);
            Assert.Equal(newDataSourceItem.Fields.Count, (visualization.DataDefinition as TabularDataDefinition).Fields.Count);
            Assert.Equal(newDataSourceItem.JoinTables.Count, (visualization.DataDefinition as TabularDataDefinition).JoinTables.Count);
        }

        [Fact]
        public void UpdateDataSourceItem_UpdateNewDataSourceItem_WithNonTabularDsItem()
        {
            // Arrange
            var dataSource = new DataSource()
            {
                Id = "DataSourceId",
            };

            var dataSourceItem = new DataSourceItem
            {
                DataSource = dataSource,
                HasTabularData = false,
            };

            var mock = new Mock<Visualization>("testTitle", dataSourceItem) { CallBase = true };
            var visualization = mock.Object;

            var newDataSource = new DataSource();
            var newDataSourceItem = new DataSourceItem
            {
                DataSource = newDataSource,
                HasTabularData = false,
            };

            // Act
            visualization.UpdateDataSourceItem(newDataSourceItem);

            // Assert
            Assert.Equal(newDataSourceItem, visualization.DataDefinition.DataSourceItem);
        }

        [Fact]
        public void UpdateDataSourceItem_ChangeNothing_IfDataSourceItemIsNull()
        {
            // Arrange
            var dataSource = new DataSource()
            {
                Id = "DataSourceId",
            };

            var dataSourceItem = new DataSourceItem
            {
                DataSource = dataSource,
                HasTabularData = false,
            };

            var mock = new Mock<Visualization>("testTitle", dataSourceItem) { CallBase = true };
            var visualization = mock.Object;

            // Act
            visualization.UpdateDataSourceItem(null);

            // Assert
            Assert.Equal(dataSourceItem, visualization.DataDefinition.DataSourceItem);
        }

        [Fact]
        public void ExportJson_ReturnsExpectedJsonFields_WhenUsed()
        {
            // Arrange
            var dataSource = new DataSource()
            {
                Id = "DataSourceId",
            };
            var dataSourceItem = new DataSourceItem
            {
                Id = "DatasourceItemId",
                DataSource = dataSource,
                HasTabularData = true,
                Fields = new List<IField>
                {
                    new TextField("A"),
                }
            };

            var visualization = new ConcreteVisualization("testTitle", dataSourceItem)
            {
                Id = "VisualizationId",
                ColumnSpan = 10,
                RowSpan = 20,
                Description = "Description",
                IsTitleVisible = true,
            };

            var document = new RdashDocument();

            document.Visualizations.Add(visualization);

            RdashDocumentValidator.Validate(document);

            var expectedJson = JObject.Parse("""
                {
                  "Description": "Description",
                  "Id": "VisualizationId",
                  "Title": "testTitle",
                  "IsTitleVisible": true,
                  "ColumnSpan": 10,
                  "RowSpan": 20,
                  "DataSpec": {
                    "_type": "TabularDataSpecType",
                    "IsTransposed": false,
                    "Fields": [
                      {
                        "FieldName": "A",
                        "FieldLabel": "A",
                        "UserCaption": "A",
                        "IsCalculated": false,
                        "Properties": {},
                        "Sorting": "None",
                        "FieldType": "String"
                      }
                    ],
                    "TransposedFields": [],
                    "QuickFilters": [],
                    "AdditionalTables": [],
                    "ServiceAdditionalTables": [],
                    "FieldListSorting": "Asc",
                    "DataSourceItem": {
                      "_type": "DataSourceItemType",
                      "Id": "DatasourceItemId",
                      "DataSourceId": "DataSourceId",
                      "HasTabularData": true,
                      "HasAsset": false,
                      "Properties": {},
                      "Parameters": {}
                    },
                    "Expiration": 1440,
                    "Bindings": {
                      "Bindings": []
                    }
                  }
                }
            """);

            // Act
            var outputJson = JsonConvert.SerializeObject(visualization, Formatting.Indented, new JsonSerializerSettings()
            {
                NullValueHandling = NullValueHandling.Ignore,
                ReferenceLoopHandling = ReferenceLoopHandling.Ignore
            });

            // Assert
            Assert.Equal(expectedJson.ToString(), outputJson);

        }

        [Theory]
        [InlineData("Asc")]
        [InlineData("Desc")]
        [InlineData("None")]
        public void LoadFromJson_KeepsFieldListSorting_WhenWidgetHasIt(string fieldListSorting)
        {
            // Arrange: the field list order the Reveal editor saves with a widget
            var json = DocumentWithCityGrid();
            json["Widgets"][0]["DataSpec"]["FieldListSorting"] = fieldListSorting;

            // Act
            var loaded = RdashDocument.LoadFromJson(json.ToString());
            var saved = JObject.Parse(loaded.ToJsonString());

            // Assert
            Assert.Equal(fieldListSorting, ((TabularDataDefinition)loaded.Visualizations[0].DataDefinition).FieldListSorting.ToString());
            Assert.Equal(fieldListSorting, (string)saved["Widgets"][0]["DataSpec"]["FieldListSorting"]);
        }

        [Fact]
        public void LoadFromJson_ReadsMissingFieldListSortingAsNone_LikeReveal()
        {
            // Arrange
            var json = DocumentWithCityGrid();
            ((JObject)json["Widgets"][0]["DataSpec"]).Remove("FieldListSorting");

            // Act
            var saved = JObject.Parse(RdashDocument.LoadFromJson(json.ToString()).ToJsonString());

            // Assert
            Assert.Equal("None", (string)saved["Widgets"][0]["DataSpec"]["FieldListSorting"]);
        }

        [Theory]
        [InlineData("null")]
        [InlineData("\"Foo\"")]
        [InlineData("\"asc\"")]
        [InlineData("1")]
        [InlineData("{}")]
        public void LoadFromJson_ReadsUnknownFieldListSortingAsNone_LikeReveal(string fieldListSorting)
        {
            // Arrange
            var json = DocumentWithCityGrid();
            json["Widgets"][0]["DataSpec"]["FieldListSorting"] = JToken.Parse(fieldListSorting);

            // Act
            var saved = JObject.Parse(RdashDocument.LoadFromJson(json.ToString()).ToJsonString());

            // Assert
            Assert.Equal("None", (string)saved["Widgets"][0]["DataSpec"]["FieldListSorting"]);
        }

        private static JObject DocumentWithCityGrid()
        {
            var source = new DataSourceItemFactory().Create(DataSourceType.REST, "", "").SetFields(new List<IField> { new TextField("City"), new NumberField("Sales") });
            var document = new RdashDocument();
            document.Visualizations.Add(new GridVisualization(source).SetColumns("City", "Sales"));
            return JObject.Parse(document.ToJsonString());
        }

        private class ConcreteVisualization : Visualization
        {
            public ConcreteVisualization(string title, DataSourceItem dataSourceItem) : base(title, dataSourceItem)
            {
            }
        }
    }
}
