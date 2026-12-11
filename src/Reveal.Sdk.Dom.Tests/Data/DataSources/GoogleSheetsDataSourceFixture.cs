using Reveal.Sdk.Dom.Core.Constants;
using Reveal.Sdk.Dom.Core.Extensions;
using Reveal.Sdk.Dom.Data;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using Reveal.Sdk.Dom.Visualizations;
using Xunit;

namespace Reveal.Sdk.Dom.Tests.Data.DataSources
{
    public class GoogleSheetsDataSourceFixture
    {

        [Fact]
        public void Constructor_SetProviderToGoogleSheets_WhenConstructed()
        {
            // Act
            var dataSource = new GoogleSheetsDataSource();

            // Assert
            Assert.Equal(DataSourceProvider.GoogleSheets, dataSource.Provider);
        }

        [Fact]
        public void Constructor_SetIdToGSheet_WhenConstructed()
        {
            // Act
            var dataSource = new GoogleSheetsDataSource();

            // Assert
            Assert.Equal("__GSheet", dataSource.Id);
        }

        [Fact]
        public void ToJsonString_WritesRevealsGoogleSheetsId()
        {
            // Arrange
            var item = new GoogleSheetsDataSourceItem("Sales", "sheet-id") { Fields = new List<IField> { new TextField("Region") } };
            var document = new RdashDocument("Sales");
            document.Visualizations.Add(new GridVisualization("Sales", item).SetColumns("Region"));

            // Act
            var json = JObject.Parse(document.ToJsonString());

            // Assert
            Assert.Equal("__GSheet", (string)json["Widgets"][0]["DataSpec"]["DataSourceItem"]["DataSourceId"]);
            Assert.Contains("__GSheet", json["DataSources"].Select(d => (string)d["Id"]));
        }

        [Fact]
        public void LoadFromJson_KeepsTheIdOfAGoogleSheetsDataSourceSavedWithTheOldId()
        {
            // Arrange
            var item = new GoogleSheetsDataSourceItem("Sales", "sheet-id") { Fields = new List<IField> { new TextField("Region") } };
            var document = new RdashDocument("Sales");
            document.Visualizations.Add(new GridVisualization("Sales", item).SetColumns("Region"));
            var json = document.ToJsonString().Replace("\"__GSheet\"", "\"__Gsheet\"");

            // Act
            var loaded = RdashDocument.LoadFromJson(json);

            // Assert
            Assert.Equal("__Gsheet", Assert.Single(loaded.DataSources.OfType<GoogleSheetsDataSource>()).Id);
            Assert.Equal(json, loaded.ToJsonString());
        }
    }
}
