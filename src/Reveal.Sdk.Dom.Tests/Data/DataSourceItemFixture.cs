using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Newtonsoft.Json.Serialization;
using Reveal.Sdk.Dom.Core.Constants;
using Reveal.Sdk.Dom.Data;
using Reveal.Sdk.Dom.Visualizations;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Xunit;

namespace Reveal.Sdk.Dom.Tests.Data
{
    public class DataSourceItemFixture
    {
        [Fact]
        public void ToJsonString_PreservesPropertyOrder_RegardlessOfReflectionOrder()
        {
            var item = new DataSourceItem
            {
                Settings = new Dictionary<string, object>(),
                ResourceItem = new DataSourceItem()
            };
            var settings = new JsonSerializerSettings
            {
                ContractResolver = new ReversedMemberContractResolver()
            };

            var json = JObject.Parse(JsonConvert.SerializeObject(item, settings));
            var expected = new[]
            {
                "_type", "Id", "Title", "Subtitle", "DataSourceId", "HasTabularData",
                "HasAsset", "Properties", "Settings", "Parameters", "ResourceItem"
            };

            Assert.Equal(expected, json.Properties().Select(property => property.Name));
            Assert.Equal(expected, ((JObject)json["ResourceItem"]).Properties().Select(property => property.Name));
        }

        private sealed class ReversedMemberContractResolver : DefaultContractResolver
        {
            protected override List<MemberInfo> GetSerializableMembers(Type objectType)
            {
                var members = base.GetSerializableMembers(objectType);
                members.Reverse();
                return members;
            }
        }

        [Fact]
        public void Constructor_GeneratesNotNullObject_WithoutArguments()
        {
            // Arrange

            // Act
            var dataSourceItem = new DataSourceItem();

            // Assert
            Assert.NotNull(dataSourceItem);
        }

        [Fact]
        public void Constructor_CreatesDefaultSchemaTypeName_WithoutArguments()
        {
            // Arrange

            // Act
            var dataSourceItem = new DataSourceItem();

            // Assert
            Assert.Equal(SchemaTypeNames.DataSourceItemType, dataSourceItem.SchemaTypeName);
        }

        [Fact]
        public void Constructor_GeneratesUniqueNotEmptyId_WithoutArguments()
        {
            // Arrange

            // Act
            var dataSourceItem1 = new DataSourceItem();
            var dataSourceItem2 = new DataSourceItem();

            // Assert
            Assert.NotEmpty(dataSourceItem1.Id);
            Assert.NotEmpty(dataSourceItem2.Id);
            Assert.NotEqual(dataSourceItem1.Id, dataSourceItem2.Id);
        }

        [Fact]
        public void Constructor_GeneratesUniqueNotEmptyId_WithDataSourceAndTitle()
        {
            // Arrange
            var dataSource1 = new DataSource();
            var dataSource2 = new DataSource();

            // Act
            var dataSourceItem1 = new DataSourceItem("Title 1", dataSource1);
            var dataSourceItem2 = new DataSourceItem("Title 2", dataSource2);

            // Assert
            Assert.NotEmpty(dataSourceItem1.Id);
            Assert.NotEmpty(dataSourceItem2.Id);
            Assert.NotEqual(dataSourceItem1.Id, dataSourceItem2.Id);
        }

        [Theory]
        [InlineData("DS Title", "DS Item Title", "DS Title", "DS Item Title")] // If Data Source has the title, when it's used to create DS Item, its title is not updated
        [InlineData(null, "DS Item Title", "DS Item Title", "DS Item Title")] // If Data Source has null title, when it's used to create DS Item, its title is updated to be the same as DS Item's title
        public void Constructor_CreatesDataSourceItem_WithDataSourceAndTitle(string dsTitle, string dsItemTitle, string expectedDSTitle, string expectedDSItemTitle)
        {
            // Arrange
            var dataSource = new DataSource { Title = dsTitle };

            // Act
            var dataSourceItem = new DataSourceItem(dsItemTitle, dataSource);

            // Assert
            Assert.Equal(dataSource, dataSourceItem.DataSource);
            Assert.Equal(dataSource.Id, dataSourceItem.DataSourceId);
            Assert.Equal(expectedDSTitle, dataSourceItem.DataSource.Title);
            Assert.Equal(expectedDSItemTitle, dataSourceItem.Title);
        }

        [Fact]
        public void SetId_GeneratesUniqueNotEmptyId_WithNullValue()
        {
            // Arrange
            var dataSourceItem1 = new DataSourceItem();
            var dataSourceItem2 = new DataSourceItem();

            // Act
            dataSourceItem1.Id = null;
            dataSourceItem2.Id = null;

            // Assert
            Assert.NotEmpty(dataSourceItem1.Id);
            Assert.NotEmpty(dataSourceItem2.Id);
            Assert.NotEqual(dataSourceItem1.Id, dataSourceItem2.Id);
        }

        [Fact]
        public void SetId_UpdatesResourceId_WhenResourceNotNull()
        {
            // Arrange
            var dataSourceItem = new DataSourceItem();
            dataSourceItem.ResourceItem = new DataSourceItem();
            var newId = "updated-id";

            // Act
            dataSourceItem.Id = newId;

            // Assert
            Assert.Equal(dataSourceItem.Id, dataSourceItem.ResourceItem.Id);
        }

        [Fact]
        public void GetId_ReturnsSameValue_AfterSetId()
        {
            // Arrange
            var dataSourceItem = new DataSourceItem();
            var newId = "updated-id";

            // Act
            dataSourceItem.Id = newId;

            // Assert
            Assert.Equal(newId, dataSourceItem.Id);
        }

        [Fact]
        public void GetSubtitle_ReturnsSameValue_AfterSetSubtitle()
        {
            // Arrange
            var dataSourceItem = new DataSourceItem();
            var subTitle = "subtitle";

            // Act
            dataSourceItem.Subtitle = subTitle;

            // Assert
            Assert.Equal(subTitle, dataSourceItem.Subtitle);
        }

        [Fact]
        public void SetSubtitle_UpdateResourceItemSubTitle_ResourceItemNotnull()
        {
            // Arrange
            var dataSourceItem = new DataSourceItem();
            dataSourceItem.ResourceItem = new DataSourceItem();
            var subTitle = "subtitle";

            // Act
            dataSourceItem.Subtitle = subTitle;

            // Assert
            Assert.Equal(subTitle, dataSourceItem.ResourceItem.Subtitle);
        }

        [Fact]
        public void Constructor_SetDefaultValue_ForHasTabularData()
        {
            // Arrange

            // Act
            var dataSourceItem = new DataSourceItem();

            // Assert
            Assert.True(dataSourceItem.HasTabularData);
        }

        [Fact]
        public void Constructor_SetDefaultValue_ForHasAsset()
        {
            // Arrange

            // Act
            var dataSourceItem = new DataSourceItem();

            // Assert
            Assert.False(dataSourceItem.HasAsset);
        }

        [Fact]
        public void Constructor_SetDefaultValue_ForProperties()
        {
            // Arrange

            // Act
            var dataSourceItem = new DataSourceItem();

            // Assert
            Assert.NotNull(dataSourceItem.Properties);
            Assert.Empty(dataSourceItem.Properties);
        }

        [Fact]
        public void Constructor_SetDefaultValue_ForParameters()
        {
            // Arrange

            // Act
            var dataSourceItem = new DataSourceItem();

            // Assert
            Assert.NotNull(dataSourceItem.Parameters);
            Assert.Empty(dataSourceItem.Parameters);
        }

        [Fact]
        public void Constructor_SetDefaultValue_ForFields()
        {
            // Arrange

            // Act
            var dataSourceItem = new DataSourceItem();

            // Assert
            Assert.NotNull(dataSourceItem.Fields);
            Assert.Empty(dataSourceItem.Fields);
        }

        [Fact]
        public void GetFields_ReturnSameValue_AfterSetFields()
        {
            // Arrange
            var dataSourceItem = new DataSourceItem();
            var fields = new List<IField> { new TextField() };

            // Act
            dataSourceItem.Fields = fields;

            // Assert
            Assert.Equal(fields, dataSourceItem.Fields);
        }

        [Fact]
        public void GetDataSource_ReturnSameValue_AfterSetDataSource()
        {
            // Arrange
            var dataSourceItem = new DataSourceItem();
            var dataSource = new DataSource();

            // Act
            dataSourceItem.DataSource = dataSource;

            // Assert
            Assert.Equal(dataSource, dataSourceItem.DataSource);
            Assert.Equal(dataSource.Id, dataSourceItem.DataSourceId);
        }

        [Fact]
        public void Constructor_SetDefaultValue_ForJoinTables()
        {
            // Arrange

            // Act
            var dataSourceItem = new DataSourceItem();

            // Assert
            Assert.NotNull(dataSourceItem.JoinTables);
            Assert.Empty(dataSourceItem.JoinTables);
        }

        [Fact]
        public void Join_AddsJoinTable_UsingJoinConditions()
        {
            // Arrange
            var dataSourceItem = new DataSourceItem();
            var joinConditions = new List<JoinCondition> { new JoinCondition("left", "right") };
            var dataSourceItemToJoin = new DataSourceItem();

            // Act
            dataSourceItem.Join("Alias", joinConditions, dataSourceItemToJoin);

            // Assert
            Assert.Single(dataSourceItem.JoinTables);
            Assert.Equal("Alias", dataSourceItem.JoinTables[0].Alias);
            Assert.Equal(dataSourceItemToJoin, dataSourceItem.JoinTables[0].DataDefinition.DataSourceItem);
            Assert.Single(dataSourceItem.JoinTables[0].JoinConditions);
            Assert.Equal("[left]", dataSourceItem.JoinTables[0].JoinConditions[0].LeftFieldName);
            Assert.Equal("Alias.[right]", dataSourceItem.JoinTables[0].JoinConditions[0].RightFieldName);
        }

        [Fact]
        public void Join_AddsJoinTable_UsingLeftAndRightFieldNames()
        {
            // Arrange
            var leftJoinFieldName = "left";
            var rightJoinFieldName = "right";
            var aliasName = "Alias";
            var dataSourceItem = new DataSourceItem();
            var joinConditions = new List<JoinCondition> { new JoinCondition(leftJoinFieldName, rightJoinFieldName) };
            var dataSourceItemToJoin = new DataSourceItem();

            // Act
            dataSourceItem.Join(aliasName, leftJoinFieldName, rightJoinFieldName, dataSourceItemToJoin);

            // Assert
            Assert.Single(dataSourceItem.JoinTables);
            Assert.Equal(aliasName, dataSourceItem.JoinTables[0].Alias);
            Assert.Equal(dataSourceItemToJoin, dataSourceItem.JoinTables[0].DataDefinition.DataSourceItem);
            Assert.Single(dataSourceItem.JoinTables[0].JoinConditions);
            Assert.Equal($"[{leftJoinFieldName}]", dataSourceItem.JoinTables[0].JoinConditions[0].LeftFieldName);
            Assert.Equal($"{aliasName}.[{rightJoinFieldName}]", dataSourceItem.JoinTables[0].JoinConditions[0].RightFieldName);
        }

        [Theory]
        [InlineData("FieldName", "[FieldName]")]
        [InlineData("[FieldName]", "[FieldName]")]
        [InlineData("dim.CustKey", "[dim.CustKey]")]
        [InlineData("[dim.CustKey]", "[dim.CustKey]")]
        [InlineData("A.FieldName", "A.[FieldName]")]
        [InlineData("A.[FieldName]", "A.[FieldName]")]
        [InlineData("A.dim.CustKey", "A.[dim.CustKey]")]
        [InlineData("A.[dim.CustKey]", "A.[dim.CustKey]")]
        public void Join_FormatsLeftFieldName_WithLeftFieldName(string fieldName, string expected)
        {
            // Arrange
            var dataSourceItem = new DataSourceItem();
            dataSourceItem.Join("A", "FieldName", "FieldName", new DataSourceItem());
            var joinConditions = new List<JoinCondition> { new JoinCondition(fieldName, "") };
            var dataSourceItemToJoin = new DataSourceItem();

            // Act
            dataSourceItem.Join("Alias", joinConditions, dataSourceItemToJoin);

            // Assert
            Assert.Equal(expected, dataSourceItem.JoinTables[1].JoinConditions[0].LeftFieldName);
        }

        [Theory]
        [InlineData("FieldName", "Alias.[FieldName]")]
        [InlineData("[FieldName]", "Alias.[FieldName]")]
        [InlineData("Alias.FieldName", "Alias.[FieldName]")]
        [InlineData("Alias.[FieldName]", "Alias.[FieldName]")]
        [InlineData("[Alias.FieldName]", "Alias.[Alias.FieldName]")]
        [InlineData("FieldName.Alias", "Alias.[FieldName.Alias]")]
        [InlineData("[FieldName.Alias]", "Alias.[FieldName.Alias]")]
        [InlineData("Alias.FieldName.FieldName1", "Alias.[FieldName.FieldName1]")]
        [InlineData("[dim.CustKey]", "Alias.[dim.CustKey]")]
        [InlineData("Alias.[dim.CustKey]", "Alias.[dim.CustKey]")]
        public void Join_FormatsRightFieldName_WithRightFieldName(string fieldName, string expected)
        {
            // Arrange
            var dataSourceItem = new DataSourceItem();
            var joinConditions = new List<JoinCondition> { new JoinCondition("", fieldName) };
            var dataSourceItemToJoin = new DataSourceItem();

            // Act
            dataSourceItem.Join("Alias", joinConditions, dataSourceItemToJoin);

            // Assert
            Assert.Equal(expected, dataSourceItem.JoinTables[0].JoinConditions[0].RightFieldName);
        }

        [Fact]
        public void Join_KeepsBracketedFieldNamesWithDots_AsWritten()
        {
            // Arrange
            var dataSourceItem = new DataSourceItem();
            dataSourceItem.Join("A", new List<JoinCondition> { new JoinCondition("[dim.CustKey]", "[dim.CustKey]") }, new DataSourceItem());

            // Act
            dataSourceItem.Join("B", new List<JoinCondition> { new JoinCondition("A.[dim.CustKey]", "[dim.CustKey]") }, new DataSourceItem());

            // Assert
            Assert.Equal("[dim.CustKey]", dataSourceItem.JoinTables[0].JoinConditions[0].LeftFieldName);
            Assert.Equal("A.[dim.CustKey]", dataSourceItem.JoinTables[0].JoinConditions[0].RightFieldName);
            Assert.Equal("A.[dim.CustKey]", dataSourceItem.JoinTables[1].JoinConditions[0].LeftFieldName);
            Assert.Equal("B.[dim.CustKey]", dataSourceItem.JoinTables[1].JoinConditions[0].RightFieldName);
        }

        [Fact]
        public void Join_KeepsAliasQualifiedLeftFieldName_WhenTheAliasIsNotJoinedOnThisItem()
        {
            // Arrange: a loaded dashboard keeps its joins in the visualization's data definition, not in the item's JoinTables.
            var dataSourceItem = new DataSourceItem();

            // Act
            dataSourceItem.Join("B", new List<JoinCondition> { new JoinCondition("A.[CustomerId]", "[CustomerId]") }, new DataSourceItem());

            // Assert
            Assert.Equal("A.[CustomerId]", dataSourceItem.JoinTables[0].JoinConditions[0].LeftFieldName);
        }

        [Theory]
        [InlineData("A.B.[dim.CustKey]", "A.B.[dim.CustKey]")]
        [InlineData("A.B.CustKey", "A.B.[CustKey]")]
        [InlineData("A.CustKey", "A.[CustKey]")]
        public void Join_FormatsLeftFieldName_WithTheLongestMatchingAlias(string fieldName, string expected)
        {
            // Arrange: "A" and "A.B" are both joined, so "A.B.x" could start with either alias.
            var dataSourceItem = new DataSourceItem();
            dataSourceItem.Join("A", "Id", "Id", new DataSourceItem());
            dataSourceItem.Join("A.B", "Id", "Id", new DataSourceItem());

            // Act
            dataSourceItem.Join("C", new List<JoinCondition> { new JoinCondition(fieldName, "CustKey") }, new DataSourceItem());

            // Assert
            Assert.Equal(expected, dataSourceItem.JoinTables[2].JoinConditions[0].LeftFieldName);
        }

        [Fact]
        public void Join_ReadsAnUnbracketedLeftFieldName_AsAFieldOfThisItem_WhenItsPrefixIsNotAJoinedAlias()
        {
            // Arrange: no table "X" is joined, so "X.name" is the whole name of a field of this item.
            var dataSourceItem = new DataSourceItem();
            dataSourceItem.Join("A", "Id", "Id", new DataSourceItem());

            // Act
            dataSourceItem.Join("B", "X.name", "name", new DataSourceItem());

            // Assert
            Assert.Equal("[X.name]", dataSourceItem.JoinTables[1].JoinConditions[0].LeftFieldName);
        }

        [Fact]
        public void Join_MatchesTheJoinedAlias_Ordinally()
        {
            // Arrange: a culture-sensitive comparison ignores the soft hyphen, so "A\u00AD.x" would start with "A.".
            var dataSourceItem = new DataSourceItem();
            dataSourceItem.Join("A", "Id", "Id", new DataSourceItem());

            // Act
            dataSourceItem.Join("B", "A\u00AD.x", "x", new DataSourceItem());

            // Assert
            Assert.Equal("[A\u00AD.x]", dataSourceItem.JoinTables[1].JoinConditions[0].LeftFieldName);
        }

        [Theory]
        [InlineData("B.[Id]")]
        [InlineData("B.[dim.CustKey]")]
        public void Join_ThrowsException_WithARightFieldNameQualifiedByAnotherAlias(string fieldName)
        {
            // Arrange
            var dataSourceItem = new DataSourceItem();

            // Act
            Action act = () => dataSourceItem.Join("A", "Id", fieldName, new DataSourceItem());

            // Assert
            var exception = Assert.Throws<ArgumentException>(act);
            Assert.Equal($"Invalid right field name format: {fieldName}", exception.Message);
        }

        [Fact]
        public void Join_KeepsProcessDataOnServer_WhenTheJoinIsRejected()
        {
            // Arrange
            var dataSource = new MySqlDataSource();
            var dataSourceItem = new MySqlDataSourceItem("Left", dataSource) { ProcessDataOnServer = true };
            var joinedItem = new MySqlDataSourceItem("Right", dataSource) { ProcessDataOnServer = true };

            // Act
            Assert.Throws<ArgumentException>(() => dataSourceItem.Join("A", "Id", "B.[Id]", joinedItem));

            // Assert
            Assert.True(dataSourceItem.ProcessDataOnServer);
            Assert.True(joinedItem.ProcessDataOnServer);
        }

        [Fact]
        public void Join_ProcessesDataOnClient_ForItemsThatProcessDataOnServerByDefault()
        {
            // Arrange
            var dataSource = new MySqlDataSource();
            var dataSourceItem = new MySqlDataSourceItem("Left", dataSource);
            var joinedItem = new MySqlDataSourceItem("Right", dataSource);

            // Act
            dataSourceItem.Join("B", "Id", "Id", joinedItem);

            // Assert
            Assert.False(dataSourceItem.ProcessDataOnServer);
            Assert.False(joinedItem.ProcessDataOnServer);
        }

        [Theory]
        [InlineData(typeof(AmazonAthenaDataSourceItem), false)]
        [InlineData(typeof(AmazonRedshiftDataSourceItem), false)]
        [InlineData(typeof(AmazonS3DataSourceItem), false)]
        [InlineData(typeof(BoxDataSourceItem), false)]
        [InlineData(typeof(DropboxDataSourceItem), false)]
        [InlineData(typeof(ExcelFileDataSourceItem), false)]
        [InlineData(typeof(GoogleAnalytics4DataSourceItem), false)]
        [InlineData(typeof(GoogleBigQueryDataSourceItem), false)]
        [InlineData(typeof(GoogleDriveDataSourceItem), false)]
        [InlineData(typeof(GoogleSheetsDataSourceItem), false)]
        [InlineData(typeof(MicrosoftAnalysisServicesDataSourceItem), true)]
        [InlineData(typeof(MicrosoftAzureAnalysisServicesDataSourceItem), true)]
        [InlineData(typeof(MicrosoftAzureSqlServerDataSourceItem), false)]
        [InlineData(typeof(MicrosoftAzureSynapseAnalyticsDataSourceItem), false)]
        [InlineData(typeof(MicrosoftOneDriveDataSourceItem), false)]
        [InlineData(typeof(MicrosoftSharePointDataSourceItem), false)]
        [InlineData(typeof(MicrosoftSqlServerDataSourceItem), false)]
        [InlineData(typeof(MongoDbDataSourceItem), false)]
        [InlineData(typeof(MySqlDataSourceItem), false)]
        [InlineData(typeof(ODataDataSourceItem), false)]
        [InlineData(typeof(OracleDataSourceItem), false)]
        [InlineData(typeof(PostgreSqlDataSourceItem), false)]
        [InlineData(typeof(RestDataSourceItem), false)]
        [InlineData(typeof(SnowflakeDataSourceItem), false)]
        [InlineData(typeof(WebServiceDataSourceItem), false)]
        public void IsXmla_ReturnsExpectedBoolean_ForGivenDataSourceItemType(Type dataSourceItemType, bool expectedIsXmla)
        {
            // Arrange
            var constructor = dataSourceItemType.GetConstructor(new[] { typeof(string), typeof(DataSource) });
            var dataSourceItem = (DataSourceItem)constructor.Invoke(new object[] { null, null });

            // Act
            var isXmla = dataSourceItem.IsXmla;

            // Assert
            Assert.Equal(expectedIsXmla, isXmla);
        }

        [Fact]
        public void LoadFromJson_KeepsSettings_WhenItemHasThem()
        {
            // Arrange: the item's refresh rate, as the Reveal editor writes it
            var source = new DataSourceItemFactory().Create(DataSourceType.REST, "", "")
                .SetFields(new List<IField> { new TextField("City"), new NumberField("Sales") });
            var document = new RdashDocument();
            document.Visualizations.Add(new GridVisualization(source).SetColumns("City", "Sales"));
            var json = JObject.Parse(document.ToJsonString());
            json["Widgets"][0]["DataSpec"]["DataSourceItem"]["Settings"] = JObject.Parse("""{"DefaultRefreshRate":60}""");

            // Act
            var saved = JObject.Parse(RdashDocument.LoadFromJson(json.ToString()).ToJsonString());

            // Assert
            Assert.Equal(60, (int)saved["Widgets"][0]["DataSpec"]["DataSourceItem"]["Settings"]["DefaultRefreshRate"]);
        }

        [Fact]
        public void Properties_IsPublic()
        {
            var property = typeof(DataSourceItem).GetProperty(nameof(DataSourceItem.Properties));

            Assert.True(property.GetMethod.IsPublic);
            Assert.True(property.SetMethod.IsPublic);
        }

        [Fact]
        public void Properties_ChangesTableSchemaAndDatabase_OfLoadedItem()
        {
            // Arrange: an item loaded as the base DataSourceItem, as for a provider without a connector class
            var dataSource = new MicrosoftSqlServerDataSource { Title = "SQL", Host = "db", Database = "Sales" };
            var source = new MicrosoftSqlServerDataSourceItem("Orders", "orders", dataSource)
                .SetFields(new List<IField> { new TextField("City") });
            var document = new RdashDocument();
            document.Visualizations.Add(new GridVisualization(source).SetColumns("City"));
            var json = JObject.Parse(document.ToJsonString());
            json["DataSources"][0]["Provider"] = "SOME_FUTURE_PROVIDER";
            var loaded = RdashDocument.LoadFromJson(json.ToString());
            var item = loaded.Visualizations[0].DataDefinition.DataSourceItem;
            Assert.Equal(typeof(DataSourceItem), item.GetType());

            // Act
            item.Properties["Table"] = "orders_v2";
            item.Properties["Schema"] = "sales";
            item.Properties["Database"] = "Sales_v2";

            // Assert
            var saved = JObject.Parse(loaded.ToJsonString())["Widgets"][0]["DataSpec"]["DataSourceItem"]["Properties"];
            Assert.Equal("orders_v2", (string)saved["Table"]);
            Assert.Equal("sales", (string)saved["Schema"]);
            Assert.Equal("Sales_v2", (string)saved["Database"]);
        }
    }
}
