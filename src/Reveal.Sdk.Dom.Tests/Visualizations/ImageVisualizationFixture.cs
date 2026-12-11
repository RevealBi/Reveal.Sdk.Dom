using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Reveal.Sdk.Dom.Data;
using Reveal.Sdk.Dom.Visualizations;
using Xunit;

namespace Reveal.Sdk.Dom.Tests.Visualizations;

public class ImageVisualizationFixture
{
    [Fact]
    public void Constructor_FieldsHaveDefaultValues_WhenInstanceIsCreated()
    {
        // Act
        var visualization = new ImageVisualization();

        // Assert
        Assert.Null(visualization.Title);
        Assert.Null(visualization.DataDefinition);
        Assert.Equal(ChartType.Image, visualization.ChartType);
        Assert.Null(visualization.Url);
    }

    [Fact]
    public void Constructor_SetsDataSourceItem_WhenOnlyDataSourceItemProvided()
    {
        // Arrange
        var dataSourceItem = new DataSourceItem();

        // Act
        var visualization = new ImageVisualization(dataSourceItem);

        // Assert
        Assert.Equal(dataSourceItem, visualization.DataDefinition.DataSourceItem);
        Assert.Equal(ChartType.Image, visualization.ChartType);
    }

    [Fact]
    public void Constructor_SetsTitleAndDataSourceItem_WhenBothArgumentsAreProvided()
    {
        // Arrange
        var title = "Image Visualization";
        var dataSourceItem = new DataSourceItem();

        // Act
        var visualization = new ImageVisualization(title, dataSourceItem);

        // Assert
        Assert.Equal(title, visualization.Title);
        Assert.Equal(dataSourceItem, visualization.DataDefinition.DataSourceItem);
        Assert.Equal(ChartType.Image, visualization.ChartType);
    }

    [Fact]
    public void Url_ReturnsCorrectValue_WhenCalled()
    {
        // Arrange
        var expectedUrlColumn = new TabularColumn();
        var visualization = new ImageVisualization();

        // Act
        visualization.Url = expectedUrlColumn;

        // Assert
        Assert.Equal(expectedUrlColumn, visualization.Url);
        Assert.Equal(expectedUrlColumn, visualization.VisualizationDataSpec.UrlColumn);
    }

    [Fact]
    public void ToJsonString_GeneratesCorrectJson_WhenSerialized()
    {
        // Arrange
        var expectedJson =
            """
            [ {
              "Id" : "5f32aab5-1234-4a56-bc78-9f10edc9a321",
              "Title" : "Image Visualization",
              "IsTitleVisible" : true,
              "ColumnSpan" : 10,
              "RowSpan" : 20,
              "VisualizationSettings" : {
                "_type" : "AssetVisualizationSettingsType",
                "ContentMode" : "AspectFit",
                "ZoomEnabled" : false,
                "VisualizationType" : "IMAGE"
              },
              "DataSpec" : {
                "_type" : "TabularDataSpecType",
                "IsTransposed" : false,
                "Fields" : [ {
                  "FieldName" : "Date",
                  "FieldLabel" : "Date",
                  "UserCaption" : "Date",
                  "IsCalculated" : false,
                  "Properties" : { },
                  "Sorting" : "None",
                  "FieldType" : "Date"
                }, {
                  "FieldName" : "Territory",
                  "FieldLabel" : "Territory",
                  "UserCaption" : "Territory",
                  "IsCalculated" : false,
                  "Properties" : { },
                  "Sorting" : "None",
                  "FieldType" : "Number"
                }, {
                  "FieldName" : "Spend",
                  "FieldLabel" : "Spend",
                  "UserCaption" : "Spend",
                  "IsCalculated" : false,
                  "Properties" : { },
                  "Sorting" : "None",
                  "FieldType" : "Number"
                } ],
                "TransposedFields" : [ ],
                "QuickFilters" : [ ],
                "AdditionalTables" : [ ],
                "ServiceAdditionalTables" : [ ],
                "FieldListSorting" : "Asc",
                "DataSourceItem" : {
                  "_type" : "DataSourceItemType",
                  "Id" : "080cc17d-4a0a-4837-aa3f-ef2571ea443a",
                  "Title" : "Marketing Sheet",
                  "Subtitle" : "Excel Data Source Item",
                  "DataSourceId" : "__EXCEL",
                  "HasTabularData" : true,
                  "HasAsset" : false,
                  "Properties" : {
                    "Sheet" : "Marketing"
                  },
                  "Parameters" : { },
                  "ResourceItem" : {
                    "_type" : "DataSourceItemType",
                    "Id" : "d593dd79-7161-4929-afc9-c26393f5b650",
                    "Title" : "Marketing Sheet",
                    "Subtitle" : "Excel Data Source Item",
                    "DataSourceId" : "33077d1e-19c5-44fe-b981-6765af3156a6",
                    "HasTabularData" : true,
                    "HasAsset" : false,
                    "Properties" : {
                      "Url" : "http://dl.infragistics.com/reportplus/reveal/samples/Samples.xlsx"
                    },
                    "Parameters" : { }
                  }
                },
                "Expiration" : 1440,
                "Bindings" : {
                  "Bindings" : [ ]
                }
              },
              "VisualizationDataSpec" : {
                "_type" : "AssetVisualizationDataSpecType",
                "UrlColumn" : {
                  "_type" : "TabularColumnSpecType",
                  "FieldName" : "Territory",
                  "IsHidden" : false,
                  "Sorting" : "None"
                }
              }
            } ]
            """;

        var document = new RdashDocument("Image Dashboard");
        var excelDataSourceItem = new RestDataSourceItem("Marketing Sheet")
        {
            Id = "080cc17d-4a0a-4837-aa3f-ef2571ea443a",
            Subtitle = "Excel Data Source Item",
            Url = "http://dl.infragistics.com/reportplus/reveal/samples/Samples.xlsx",
            IsAnonymous = true,
            ResourceItem = new DataSourceItem
            {
                Id = "d593dd79-7161-4929-afc9-c26393f5b650",
                DataSourceId = "33077d1e-19c5-44fe-b981-6765af3156a6",
                Title = "Marketing Sheet",
                Subtitle = "Excel Data Source Item",
                HasTabularData = true,
                HasAsset = false,
                Properties = new Dictionary<string, object>
                {
                    { "Url", "http://dl.infragistics.com/reportplus/reveal/samples/Samples.xlsx" }
                }
            },
            Fields = new List<IField>
            {
                new DateField("Date"),
                new NumberField("Territory"),
                new NumberField("Spend"),
            }
        };
        excelDataSourceItem.UseExcel("Marketing");

        document.Visualizations.Add(new ImageVisualization("Image Visualization", excelDataSourceItem)
        {
            Id = "5f32aab5-1234-4a56-bc78-9f10edc9a321",
        }
        .SetUrl("Territory"));
        // Act
        var json = document.ToJsonString();
        var actualJson = JObject.Parse(json)["Widgets"];
        var actualNormalized = JsonConvert.SerializeObject(actualJson, Formatting.Indented);
        var expectedNormalized = JArray.Parse(expectedJson).ToString(Formatting.Indented);

        // Assert
        Assert.Equal(expectedNormalized.Trim(), actualNormalized.Trim());
    }

    [Fact]
    public void LoadFromJson_KeepsContentModeAndZoom_WhenImageHasThem()
    {
        // Arrange
        var source = new DataSourceItemFactory().Create(DataSourceType.REST, "", "")
            .SetFields(new List<IField> { new TextField("Url") });
        var document = new RdashDocument();
        document.Visualizations.Add(new ImageVisualization(source).SetUrl("Url"));
        var json = JObject.Parse(document.ToJsonString());
        json["Widgets"][0]["VisualizationSettings"]["ContentMode"] = "AspectFill";
        json["Widgets"][0]["VisualizationSettings"]["ZoomEnabled"] = true;

        // Act
        var loaded = RdashDocument.LoadFromJson(json.ToString());
        var saved = JObject.Parse(loaded.ToJsonString());

        // Assert
        var settings = Assert.IsType<ImageVisualization>(Assert.Single(loaded.Visualizations)).Settings;
        Assert.Equal(ContentMode.AspectFill, settings.ContentMode);
        Assert.True(settings.ZoomEnabled);
        Assert.Equal("AspectFill", (string)saved["Widgets"][0]["VisualizationSettings"]["ContentMode"]);
        Assert.True((bool)saved["Widgets"][0]["VisualizationSettings"]["ZoomEnabled"]);
    }
}