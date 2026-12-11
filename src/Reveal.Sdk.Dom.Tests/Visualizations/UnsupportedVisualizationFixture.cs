using System.Diagnostics;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Reveal.Sdk.Dom.Core.Utilities;
using Reveal.Sdk.Dom.Visualizations;
using Xunit;

namespace Reveal.Sdk.Dom.Tests.Visualizations;

[Collection(TraceCollection.Name)]
public class UnsupportedVisualizationFixture
{
    // An old map visualization, which the library doesn't model.
    private static JObject OldMap() => JObject.Parse("""
        {
            "Id": "old-map",
            "Title": "Sales by Region",
            "IsTitleVisible": true,
            "ColumnSpan": 30,
            "RowSpan": 20,
            "VisualizationSettings": { "_type": "MapVisualizationSettingsType", "VisualizationType": "MAP", "MapId": "USA", "Layers": [ { "Id": 7 } ] },
            "DataSpec": { "_type": "TabularDataSpecType", "DataSourceItem": { "_type": "DataSourceItemType", "Id": "sales", "DataSourceId": "ds" }, "Fields": [] }
        }
        """);

    // A chart whose data the library can't read: an unknown data spec type.
    private static JObject UnknownDataSpec() => JObject.Parse("""
        {
            "Id": "unknown-spec",
            "Title": "Logo",
            "IsTitleVisible": false,
            "ColumnSpan": 10,
            "RowSpan": 10,
            "VisualizationSettings": { "_type": "ChartVisualizationSettingsType", "ChartType": "Column" },
            "DataSpec": { "_type": "SomeFutureDataSpecType", "Path": "logo.png" }
        }
        """);

    private static string Dashboard()
    {
        var document = new RdashDocument("Sales");
        document.Visualizations.Add(new TextBoxVisualization("Notes"));
        var json = JObject.Parse(document.ToJsonString());
        var widgets = (JArray)json["Widgets"];
        json["Widgets"] = new JArray(OldMap(), widgets[0], UnknownDataSpec());
        return json.ToString();
    }

    private static JArray SavedWidgets(RdashDocument document) => (JArray)JObject.Parse(document.ToJsonString())["Widgets"];

    [Fact]
    public void Load_LoadsTheRestOfTheDashboard_WhenAVisualizationCantBeRead()
    {
        var document = RdashDocument.LoadFromJson(Dashboard());

        Assert.Equal("Sales", document.Title);
        Assert.Equal(new[] { "Sales by Region", "Notes", "Logo" }, document.Visualizations.Select(v => v.Title));
        Assert.IsType<TextBoxVisualization>(document.Visualizations[1]);
    }

    [Fact]
    public void Save_WritesAVisualizationThatCantBeReadAsItWasRead_InItsPlace()
    {
        var document = RdashDocument.LoadFromJson(Dashboard());

        var widgets = SavedWidgets(document);
        Assert.True(JToken.DeepEquals(OldMap(), widgets[0]), widgets[0].ToString());
        Assert.Equal("Notes", widgets[1]["Title"].Value<string>());
        Assert.True(JToken.DeepEquals(UnknownDataSpec(), widgets[2]), widgets[2].ToString());
    }

    [Fact]
    public void Load_SaysWhyAVisualizationCantBeRead()
    {
        var document = RdashDocument.LoadFromJson(Dashboard());

        var map = Assert.IsType<UnsupportedVisualization>(document.Visualizations[0]);
        Assert.Contains("MapVisualizationSettingsType", map.Reason);
        Assert.Equal(ChartType.Unknown, map.ChartType);
        Assert.Null(map.DataDefinition);
        var chart = Assert.IsType<UnsupportedVisualization>(document.Visualizations[2]);
        Assert.Contains("SomeFutureDataSpecType", chart.Reason);
    }

    [Fact]
    public void Save_KeepsTheNewPositionSizeAndTitle_OfAVisualizationThatCantBeRead()
    {
        var document = RdashDocument.LoadFromJson(Dashboard());
        var map = document.Visualizations[0];
        map.Title = "Regions";
        map.ColumnSpan = 60;
        map.RowSpan = 40;
        document.Visualizations.Reverse();

        var expected = OldMap();
        expected["Title"] = "Regions";
        expected["ColumnSpan"] = 60;
        expected["RowSpan"] = 40;
        var widgets = SavedWidgets(document);
        Assert.True(JToken.DeepEquals(expected, widgets[2]), widgets[2].ToString());
    }

    [Fact]
    public void Save_KeepsTheDatesOfAVisualizationThatCantBeRead_AsTheyWereWritten()
    {
        var json = JObject.Parse(Dashboard());
        var map = (JObject)json["Widgets"][0];
        map["VisualizationSettings"]["From"] = "2024-01-01T10:00:00.000+02:00";
        map["VisualizationSettings"]["To"] = "2024-12-31T00:00:00.000Z";

        var document = RdashDocument.LoadFromJson(json.ToString());

        using var reader = new JsonTextReader(new StringReader(document.ToJsonString())) { DateParseHandling = DateParseHandling.None };
        var widget = JObject.Load(reader)["Widgets"][0];
        Assert.True(JToken.DeepEquals(map, widget), widget.ToString());
    }

    [Fact]
    public void Save_LeavesOutATitleSetToNull_OfAVisualizationThatCantBeRead()
    {
        var document = RdashDocument.LoadFromJson(Dashboard());

        document.Visualizations[0].Title = null;
        document.Visualizations[0].Description = null;

        Assert.Null(SavedWidgets(document)[0]["Title"]);
        Assert.Null(SavedWidgets(document)[0]["Description"]);
    }

    [Fact]
    public void ToGrid_DoesntConvertAVisualizationThatCantBeRead()
    {
        var map = RdashDocument.LoadFromJson(Dashboard()).Visualizations[0];

        Assert.False(VisualizationConverter.CanConvertToGrid(map));
        Assert.Null(map.ToGrid());
    }

    [Fact]
    public void Import_LeavesOutAVisualizationThatCantBeRead_WithAWarningThatNamesIt()
    {
        var source = RdashDocument.LoadFromJson(Dashboard());
        var warnings = new StringWriter();
        var listener = new TextWriterTraceListener(warnings);
        Trace.Listeners.Add(listener);
        try
        {
            var target = new RdashDocument("Target");

            target.Import(source);

            Trace.Flush();
            Assert.Equal(new[] { "Notes" }, target.Visualizations.Select(v => v.Title));
            Assert.Contains("Sales by Region", warnings.ToString());
            Assert.Contains("Logo", warnings.ToString());
        }
        finally
        {
            Trace.Listeners.Remove(listener);
        }
    }

    [Fact]
    public void Load_WarnsOfEachVisualizationThatCantBeRead()
    {
        var warnings = new StringWriter();
        var listener = new TextWriterTraceListener(warnings);
        Trace.Listeners.Add(listener);
        try
        {
            RdashDocument.LoadFromJson(Dashboard());

            Trace.Flush();
            Assert.Contains("Sales by Region", warnings.ToString());
            Assert.Contains("Logo", warnings.ToString());
            Assert.DoesNotContain("Notes", warnings.ToString());
        }
        finally
        {
            Trace.Listeners.Remove(listener);
        }
    }

    [Fact]
    public void Load_KeepsAVisualizationThatCantBeRead_WhoseTitleAndIdArentText()
    {
        var json = JObject.Parse(Dashboard());
        var map = (JObject)json["Widgets"][0];
        map["Title"] = new JObject { ["Text"] = "Sales by Region" };
        map["Id"] = new JArray(7);
        map["Description"] = new JArray();
        map["CustomBackgroundColor"] = new JObject();

        var document = RdashDocument.LoadFromJson(json.ToString());

        var unsupported = Assert.IsType<UnsupportedVisualization>(document.Visualizations[0]);
        Assert.Null(unsupported.Title);
        Assert.Null(unsupported.Id);
        Assert.Null(unsupported.Description);
        Assert.Null(unsupported.BackgroundColor);
        Assert.True(JToken.DeepEquals(map, SavedWidgets(document)[0]));
    }

    [Fact]
    public void Import_LeavesOutAVisualizationThatCantBeRead_WhoseTitleIsntText()
    {
        var json = JObject.Parse(Dashboard());
        json["Widgets"][0]["Title"] = new JObject();
        var source = RdashDocument.LoadFromJson(json.ToString());
        var target = new RdashDocument("Target");

        target.Import(source, source.Visualizations[0]);

        Assert.Empty(target.Visualizations);
    }

    [Fact]
    public void Load_SaysAVisualizationHasNoSettings()
    {
        var json = JObject.Parse(Dashboard());
        ((JObject)json["Widgets"][0]).Remove("VisualizationSettings");

        var document = RdashDocument.LoadFromJson(json.ToString());

        var map = Assert.IsType<UnsupportedVisualization>(document.Visualizations[0]);
        Assert.Contains("VisualizationSettings", map.Reason);
    }

    [Fact]
    public void Save_DoesntUpdateTheDataOfAVisualizationThatCantBeRead()
    {
        // Data that saving a visualization the library reads would bring up to date: a date filter without settings,
        // and a format 0 spec whose date label gets its levels written out.
        var json = JObject.Parse(Dashboard());
        var map = (JObject)json["Widgets"][0];
        map["DataSpec"]["Fields"] = JArray.Parse("""
            [ { "FieldName": "Date", "FieldType": "Date", "Filter": { "_type": "DateTimeFilterType", "DateFiscalYearStartMonth": 4 } } ]
            """);
        map["VisualizationDataSpec"] = JObject.Parse("""
            { "_type": "SomeFutureVisualizationDataSpecType", "FormatVersion": 0,
              "Rows": [ { "SummarizationField": { "_type": "SummarizationDateFieldType", "FieldName": "Date", "DateAggregationType": "Year" } } ] }
            """);

        var document = RdashDocument.LoadFromJson(json.ToString());

        var widget = SavedWidgets(document)[0];
        Assert.True(JToken.DeepEquals(map, widget), widget.ToString());
    }
}
