using Reveal.Sdk.Dom.Data;
using System.IO;
using System.Linq;
using System;
using Xunit;
using Reveal.Sdk.Dom.Core.Extensions;
using Newtonsoft.Json.Linq;
using System.Collections.Generic;
using Reveal.Sdk.Dom.Visualizations;
using Reveal.Sdk.Dom.Core.Serialization;

namespace Reveal.Sdk.Dom.Tests.Data.DataSourceItems
{
    public class OracleDataSourceItemFixture
    {
        [Theory]
        [InlineData("Test Item")]
        [InlineData(null)]
        public void Constructor_SetsTitleAndDataSource_WhenCalled(string title)
        {
            // Arrange
            var dataSource = new OracleDataSource();

            // Act
            var item = new OracleDataSourceItem(title, dataSource);

            // Assert
            Assert.Equal(title, item.Title);
            Assert.Equal(dataSource, item.DataSource);
        }

        [Fact]
        public void Constructor_ProcessesDataOnServer_ByDefault()
        {
            // Arrange
            var items = new[]
            {
                new OracleDataSourceItem("Employees", new OracleDataSource()),
                new OracleDataSourceItem("Employees", new DataSource()),
            };

            // Assert
            Assert.All(items, item => Assert.True(item.ProcessDataOnServer));
        }

        [Fact]
        public void ProcessDataOnServer_WritesServerAggregation_WhenTurnedOff()
        {
            // Arrange
            var item = new OracleDataSourceItem("Employees", new OracleDataSource());

            // Act
            item.ProcessDataOnServer = false;

            // Assert
            Assert.False(item.ProcessDataOnServer);
            Assert.Equal(false, item.Properties["ServerAggregation"]);
        }

        [Fact]
        public void Join_ProcessesDataOnClient()
        {
            // Arrange
            var dataSource = new OracleDataSource();
            var item = new OracleDataSourceItem("Employees", dataSource);
            var joinedItem = new OracleDataSourceItem("Departments", dataSource);

            // Act
            item.Join("D", "DEPARTMENT_ID", "DEPARTMENT_ID", joinedItem);

            // Assert
            Assert.False(item.ProcessDataOnServer);
            Assert.False(joinedItem.ProcessDataOnServer);
        }

        [Fact]
        public void LoadFromJson_DoesNotAddServerAggregation_ToAnItemSavedWithoutIt()
        {
            // Arrange: an Oracle item as saved before the library wrote ServerAggregation
            var item = new OracleDataSourceItem("Employees", new OracleDataSource())
            {
                Table = "EMPLOYEES",
                Fields = new List<IField> { new NumberField("EMPLOYEE_ID") }
            };
            var document = new RdashDocument("Oracle");
            document.Visualizations.Add(new GridVisualization("Employees", item).SetColumns("EMPLOYEE_ID"));
            var json = JObject.Parse(document.ToJsonString());
            ((JObject)json["Widgets"][0]["DataSpec"]["DataSourceItem"]["Properties"]).Remove("ServerAggregation");

            // Act
            var loaded = RdashDocument.LoadFromJson(json.ToString());

            // Assert
            var loadedItem = Assert.IsType<OracleDataSourceItem>(loaded.Visualizations[0].DataDefinition.DataSourceItem);
            Assert.False(loadedItem.ProcessDataOnServer);
            Assert.Null(JObject.Parse(loaded.ToJsonString())["Widgets"][0]["DataSpec"]["DataSourceItem"]["Properties"]["ServerAggregation"]);
        }

        [Fact]
        public void LoadFromJson_KeepsServerAggregation_AsSaved()
        {
            // Arrange
            var item = new OracleDataSourceItem("Employees", new OracleDataSource())
            {
                Table = "EMPLOYEES",
                ProcessDataOnServer = false,
                Fields = new List<IField> { new NumberField("EMPLOYEE_ID") }
            };
            var document = new RdashDocument("Oracle");
            document.Visualizations.Add(new GridVisualization("Employees", item).SetColumns("EMPLOYEE_ID"));

            // Act
            var loaded = RdashDocument.LoadFromJson(document.ToJsonString());

            // Assert
            var loadedItem = Assert.IsType<OracleDataSourceItem>(loaded.Visualizations[0].DataDefinition.DataSourceItem);
            Assert.False(loadedItem.ProcessDataOnServer);
            Assert.Equal(false, (bool?)JObject.Parse(loaded.ToJsonString())["Widgets"][0]["DataSpec"]["DataSourceItem"]["Properties"]["ServerAggregation"]);
        }

        [Fact]
        public void RDashDocument_HasCorrectDataSourceItem_WhenLoadFromFile()
        {
            // Arrange
            var filePath = Path.Combine(Environment.CurrentDirectory, "Dashboards", "TestOracle.rdash");

            // Act
            var document = RdashDocument.Load(filePath);
            var dataSource = document.DataSources.FirstOrDefault();
            var dataSourceItem = document.Visualizations.FirstOrDefault().DataDefinition.DataSourceItem;

            // Assert
            Assert.Equal(dataSource.Id, dataSourceItem.DataSourceId);
            Assert.Equal(DataSourceProvider.Oracle, dataSource.Provider);
            Assert.NotNull(dataSourceItem.Properties.GetValue<string>("Table"));
            Assert.NotNull(dataSourceItem.Properties.GetValue<string>("Database"));
        }

        [Fact]
        public void ToJsonString_CreatesFormattedJson_ForOracleDataSource()
        {
            // Arrange
            var expectedJson =
                """
                {
                  "_type": "DataSourceItemType",
                  "Id": "oracleSIDDSItemId",
                  "Title": "Oracle SID DSItem",
                  "DataSourceId": "oracleSIDId",
                  "HasTabularData": true,
                  "HasAsset": false,
                  "Properties": {
                    "Database": "HR",
                    "Table": "EMPLOYEES",
                    "ServerAggregation": true
                  },
                  "Parameters": {}
                }
                """;

            var oracleDataSource = new OracleDataSource
            {
                Id = "oracleSIDId",
                Title = "Oracle SID DS",
                Subtitle = "Oracle SID Datasource",
                Host = "revealdb01.infragistics.local",
                Database = "HR",
                SID = "orcl",
                Port = 1521
            };

            var oracleDataSourceItem = new OracleDataSourceItem("employees report to ID", oracleDataSource)
            {
                Id = "oracleSIDDSItemId",
                Title = "Oracle SID DSItem",
                Database = "HR",
                Table = "EMPLOYEES",
                Fields = new List<IField>
                {
                    new NumberField("MANAGER_ID"),
                    new NumberField("EMPLOYEE_ID"),
                }
            };

            var document = new RdashDocument()
            {
                Title = "Oracle",
                Description = "Example for Oracle",
                UseAutoLayout = false,
            };

            document.Visualizations.Add(new ColumnChartVisualization("Employees report", oracleDataSourceItem)
                .SetLabel("MANAGER_ID")
                .SetValue("EMPLOYEE_ID")
                .SetPosition(20, 11));
            var expectedJObject = JObject.Parse(expectedJson);

            // Act
            RdashSerializer.SerializeObject(document);
            var json = document.ToJsonString();
            var jObject = JObject.Parse(json);
            var actualJObject = jObject["Widgets"][0]["DataSpec"]["DataSourceItem"];

            // Assert
            JsonAssert.Equal(expectedJObject, actualJObject);
        }
    }
}