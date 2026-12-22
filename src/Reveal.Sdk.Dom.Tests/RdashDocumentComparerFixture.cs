using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Reveal.Sdk.Dom.Core.Serialization;
using Reveal.Sdk.Dom.Data;
using Reveal.Sdk.Dom.Filters;
using Reveal.Sdk.Dom.Visualizations;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Xunit;

namespace Reveal.Sdk.Dom.Tests
{
    public class RdashDocumentComparerFixture
    {
        // Each fixture is a dashboard written by this library and its Reveal JS 2.3.2 round trips (see Dashboards/RoundTrip/README.md).
        public static TheoryData<string> Fixtures => new TheoryData<string>
        {
            "bar", "column-sort", "global-filter-binding", "grid", "kpis", "line-date", "pie", "pivot", "two-widgets",
        };

        [Theory]
        [MemberData(nameof(Fixtures))]
        public void AreEquivalent_ADashboardAndItsRevealJsRoundTrip_ReturnsTrue(string fixture)
        {
            Assert.Empty(RdashDocumentComparer.FindDifferences(Load(fixture, "dom"), Load(fixture, "revealjs")));
            Assert.True(RdashDocumentComparer.AreEquivalent(Load(fixture, "dom"), Load(fixture, "revealjs")));
        }

        [Theory]
        [MemberData(nameof(Fixtures))]
        public void AreEquivalent_ARevealJsRoundTripAndItsDashboard_ReturnsTrue(string fixture)
        {
            Assert.Empty(RdashDocumentComparer.FindDifferences(Load(fixture, "revealjs"), Load(fixture, "dom")));
            Assert.True(RdashDocumentComparer.AreEquivalent(Load(fixture, "revealjs"), Load(fixture, "dom")));
        }

        [Theory]
        [MemberData(nameof(Fixtures))]
        public void AreEquivalent_ADashboardAndItsSecondRevealJsRoundTrip_ReturnsTrue(string fixture)
        {
            Assert.Empty(RdashDocumentComparer.FindDifferences(Load(fixture, "dom"), Load(fixture, "revealjs2")));
            Assert.True(RdashDocumentComparer.AreEquivalent(Load(fixture, "dom"), Load(fixture, "revealjs2")));
        }

        [Fact]
        public void AreEquivalent_ADocumentAndItself_ReturnsTrue()
        {
            var loaded = Load("global-filter-binding", "revealjs");
            var built = Build();

            Assert.True(RdashDocumentComparer.AreEquivalent(loaded, loaded));
            Assert.True(RdashDocumentComparer.AreEquivalent(built, built));
        }

        [Fact]
        public void AreEquivalent_ADocumentBuiltInCodeAndItsSavedCopy_ReturnsTrue()
        {
            // Until it's saved, a document built in code has its data sources only on its items.
            var built = Build();
            var saved = RdashDocument.LoadFromJson(Build().ToJsonString());

            Assert.Empty(RdashDocumentComparer.FindDifferences(built, saved));
            Assert.True(RdashDocumentComparer.AreEquivalent(saved, built));
        }

        [Fact]
        public void AreEquivalent_ADataSourceItemWithNullProperties_ReturnsTrueForItsSavedCopyAndForEmptyProperties()
        {
            // Null properties aren't written, and an item without them is loaded with empty ones.
            var withNull = BuildWithItemProperties(null);
            var saved = RdashDocument.LoadFromJson(BuildWithItemProperties(null).ToJsonString());
            var withEmpty = BuildWithItemProperties(new Dictionary<string, object>());

            Assert.Empty(RdashDocumentComparer.FindDifferences(withNull, saved));
            Assert.Empty(RdashDocumentComparer.FindDifferences(withNull, withEmpty));
            Assert.True(RdashDocumentComparer.AreEquivalent(withNull, saved));
            Assert.True(RdashDocumentComparer.AreEquivalent(withNull, withEmpty));
        }

        [Fact]
        public void AreEquivalent_ALegendSetToWhatRevealUsesWhenItIsNotSet_ReturnsTrue()
        {
            var unset = Build();
            var set = Build();
            var column = (ColumnChartVisualization)set.Visualizations[0];
            column.Settings.LegendLocation = LegendLocation.Top;
            column.Settings.LegendAlignment = LegendAlignment.Left;
            var pie = (PieChartVisualization)set.Visualizations[1];
            pie.Settings.LegendLocation = LegendLocation.Top;
            pie.Settings.LegendAlignment = LegendAlignment.Left;

            Assert.Empty(RdashDocumentComparer.FindDifferences(unset, set));
            Assert.True(RdashDocumentComparer.AreEquivalent(set, unset));
        }

        [Fact]
        public void AreEquivalent_AChangedFilterSelection_ReturnsFalse()
        {
            var changed = LoadEdited("global-filter-binding", "revealjs", json => json["GlobalFilters"][0]["SelectedItems"] = SelectedItems("country", "Spain"));

            AssertDifferent(Load("global-filter-binding", "dom"), changed, "$.GlobalFilters[0].SelectedItems[0]");
        }

        [Fact]
        public void AreEquivalent_ARemovedFilter_ReturnsFalse()
        {
            var changed = LoadEdited("global-filter-binding", "revealjs", json =>
            {
                json["GlobalFilters"] = new JArray();
                json["Widgets"][0]["DataSpec"]["Bindings"]["Bindings"] = new JArray();
            });

            AssertDifferent(Load("global-filter-binding", "dom"), changed,
                "$.GlobalFilters[0]", "$.Widgets[0].DataSpec.Bindings.Bindings[0]");
        }

        [Fact]
        public void AreEquivalent_AChangedVisualizationTitle_ReturnsFalse()
        {
            var changed = LoadEdited("bar", "revealjs", json => json["Widgets"][0]["Title"] = "Amount by region");

            AssertDifferent(Load("bar", "dom"), changed, "$.Widgets[0].Title");
        }

        [Theory]
        [InlineData("ColumnSpan")]
        [InlineData("RowSpan")]
        public void AreEquivalent_AChangedVisualizationLayout_ReturnsFalse(string property)
        {
            var changed = LoadEdited("bar", "revealjs", json => json["Widgets"][0][property] = 12);

            AssertDifferent(Load("bar", "dom"), changed, "$.Widgets[0]." + property);
        }

        [Fact]
        public void AreEquivalent_ChangedVisualizationOrder_ReturnsFalse()
        {
            var changed = LoadEdited("two-widgets", "revealjs", json =>
            {
                var widgets = (JArray)json["Widgets"];
                widgets.Add(widgets[0]);
                widgets.RemoveAt(0);
            });

            var differences = RdashDocumentComparer.FindDifferences(Load("two-widgets", "dom"), changed);
            Assert.Contains("$.Widgets[0].Id", differences);
            Assert.Contains("$.Widgets[1].Id", differences);
            Assert.False(RdashDocumentComparer.AreEquivalent(Load("two-widgets", "dom"), changed));
        }

        [Fact]
        public void AreEquivalent_ARemovedVisualization_ReturnsFalse()
        {
            var changed = LoadEdited("two-widgets", "revealjs", json => ((JArray)json["Widgets"]).RemoveAt(1));

            AssertDifferent(Load("two-widgets", "dom"), changed, "$.Widgets[1]");
        }

        [Fact]
        public void AreEquivalent_AChangedVisualizationSetting_ReturnsFalse()
        {
            var changed = LoadEdited("bar", "revealjs", json => json["Widgets"][0]["VisualizationSettings"]["ShowLegends"] = false);

            AssertDifferent(Load("bar", "dom"), changed, "$.Widgets[0].VisualizationSettings.ShowLegends");
        }

        [Fact]
        public void AreEquivalent_AChangedDashboardTitle_ReturnsFalse()
        {
            var changed = LoadEdited("grid", "revealjs", json => json["Title"] = "Sales 2025");

            AssertDifferent(Load("grid", "dom"), changed, "$.Title");
        }

        [Fact]
        public void AreEquivalent_AChangedDataSourceProperty_ReturnsFalse()
        {
            var changed = LoadEdited("grid", "revealjs", json => json["DataSources"][0]["Properties"]["Database"] = "warehouse");

            AssertDifferent(Load("grid", "dom"), changed, "$.DataSources[0].Properties.Database");
        }

        [Theory]
        [InlineData("Country")]
        [InlineData("")]
        public void AreEquivalent_AColumnAxisWithATitle_ReturnsFalse(string title)
        {
            var changed = LoadEdited("bar", "revealjs", json => json["Widgets"][0]["VisualizationDataSpec"]["Rows"][0]["Axis"] = new JObject { ["Title"] = title });

            AssertDifferent(Load("bar", "dom"), changed, "$.Widgets[0].VisualizationDataSpec.Rows[0].Axis");
        }

        [Theory]
        [InlineData("bar", "LegendLocation", "Bottom")]
        [InlineData("pie", "LegendLocation", "Bottom")]
        [InlineData("bar", "LegendHorizontalAlignment", "Center")]
        [InlineData("pie", "LegendHorizontalAlignment", "Right")]
        public void AreEquivalent_ALegendSetToAnotherValue_ReturnsFalse(string fixture, string property, string value)
        {
            var changed = LoadEdited(fixture, "revealjs", json => json["Widgets"][0]["VisualizationSettings"][property] = value);

            AssertDifferent(Load(fixture, "dom"), changed, "$.Widgets[0].VisualizationSettings." + property);
        }

        [Fact]
        public void AreEquivalent_AFilterSelectionOnAFieldNamedFormatVersion_ReturnsFalse()
        {
            var spain = LoadEdited("global-filter-binding", "dom", json => json["GlobalFilters"][0]["SelectedItems"] = SelectedItems("FormatVersion", "Spain"));
            var france = LoadEdited("global-filter-binding", "revealjs", json => json["GlobalFilters"][0]["SelectedItems"] = SelectedItems("FormatVersion", "France"));

            AssertDifferent(spain, france, "$.GlobalFilters[0].SelectedItems[0].FieldValues.FormatVersion");
        }

        [Fact]
        public void AreEquivalent_ADifferentFormatVersionKeyInItemProperties_ReturnsFalse()
        {
            var one = LoadEdited("bar", "dom", json => json["Widgets"][0]["DataSpec"]["DataSourceItem"]["Properties"]["FormatVersion"] = 1);
            var two = LoadEdited("bar", "revealjs", json => json["Widgets"][0]["DataSpec"]["DataSourceItem"]["Properties"]["FormatVersion"] = 2);

            AssertDifferent(one, two, "$.Widgets[0].DataSpec.DataSourceItem.Properties.FormatVersion");
        }

        [Fact]
        public void AreEquivalent_AnEmptyAxisKeyInItemPropertiesOnOneSide_ReturnsFalse()
        {
            var changed = LoadEdited("bar", "revealjs", json => json["Widgets"][0]["DataSpec"]["DataSourceItem"]["Properties"]["Axis"] = new JObject());

            AssertDifferent(Load("bar", "dom"), changed, "$.Widgets[0].DataSpec.DataSourceItem.Properties.Axis");
        }

        [Fact]
        public void AreEquivalent_AWholeNumberAndTheSameDecimalNumber_ReturnsFalse()
        {
            var whole = LoadEdited("kpis", "dom", json => json["DataSources"][0]["Properties"]["Port"] = 1433);
            var sameWhole = LoadEdited("kpis", "revealjs", json => json["DataSources"][0]["Properties"]["Port"] = 1433);
            var decimalNumber = LoadEdited("kpis", "revealjs", json => json["DataSources"][0]["Properties"]["Port"] = 1433.0);

            Assert.True(RdashDocumentComparer.AreEquivalent(whole, sameWhole));
            AssertDifferent(whole, decimalNumber, "$.DataSources[0].Properties.Port");
        }

        [Theory]
        [InlineData("$type", "data source")]
        [InlineData("$type", "item")]
        [InlineData("$id", "data source")]
        [InlineData("$id", "item")]
        [InlineData("$ref", "data source")]
        [InlineData("$ref", "item")]
        public void AreEquivalent_AFreeFormObjectWithAnotherValueForAKeyThatJsonNetReadsAsMetadata_ReturnsFalse(string key, string owner)
        {
            var a = WithOptions(owner, new JObject { [key] = "A", ["Value"] = 1 });
            var b = WithOptions(owner, new JObject { [key] = "B", ["Value"] = 1 });

            AssertDifferent(a, b, OptionsPath(owner) + "['" + key + "']");
        }

        [Theory]
        [InlineData("$type", "data source")]
        [InlineData("$type", "item")]
        [InlineData("$id", "data source")]
        [InlineData("$id", "item")]
        [InlineData("$ref", "data source")]
        [InlineData("$ref", "item")]
        public void AreEquivalent_AFreeFormObjectWithTheSameKeysInAnotherOrder_ReturnsTrue(string key, string owner)
        {
            var first = WithOptions(owner, new JObject { [key] = "A", ["Value"] = 1 });
            var last = WithOptions(owner, new JObject { ["Value"] = 1, [key] = "A" });

            Assert.Empty(RdashDocumentComparer.FindDifferences(first, last));
            Assert.True(RdashDocumentComparer.AreEquivalent(last, first));
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void AreEquivalent_DecimalNumbersThatDifferOnlyBeyondADoublesPrecision_ReturnsFalse(bool olderFormat)
        {
            var one = WithScale(olderFormat, 1.000000000000000000000000001m);
            var two = WithScale(olderFormat, 1.000000000000000000000000002m);

            Assert.True(RdashDocumentComparer.AreEquivalent(one, WithScale(olderFormat, 1.000000000000000000000000001m)));
            AssertDifferent(one, two, "$.DataSources[0].Properties.Scale");
        }

        [Fact]
        public void AreEquivalent_ValuesSetInCodeAndTheSameValuesLoadedBack_ReturnsTrue()
        {
            // Loaded back, the whole number is a long, the decimal number a double and the date text; all are written the same.
            RdashDocument BuildWithValues()
            {
                var document = Build();
                var properties = ((DataDefinitionBase)document.Visualizations[0].DataDefinition).DataSourceItem.Properties;
                properties["Port"] = 1433;
                properties["Scale"] = 0.5m;
                properties["Since"] = new DateTime(2024, 1, 2);
                return document;
            }
            var saved = RdashDocument.LoadFromJson(BuildWithValues().ToJsonString());

            Assert.Empty(RdashDocumentComparer.FindDifferences(BuildWithValues(), saved));
            Assert.True(RdashDocumentComparer.AreEquivalent(saved, BuildWithValues()));
        }

        [Fact]
        public void AreEquivalent_DateAndDataFiltersInAnotherOrder_ReturnsFalse()
        {
            var differences = RdashDocumentComparer.FindDifferences(Build(dateFilterFirst: true), Build(dateFilterFirst: false));

            Assert.Contains("$.GlobalFilters[0].Id", differences);
            Assert.Contains("$.GlobalFilters[1].Id", differences);
            Assert.False(RdashDocumentComparer.AreEquivalent(Build(dateFilterFirst: true), Build(dateFilterFirst: false)));
        }

        [Fact]
        public void AreEquivalent_ADifferentSecondJoinWithTheSameAlias_ReturnsFalse()
        {
            AssertDifferent(Build(secondJoinField: "id"), Build(secondJoinField: "code"),
                "$.Widgets[0].DataSpec.AdditionalTables[1].JoinConditions[0].RightFieldName",
                "$.Widgets[1].DataSpec.AdditionalTables[1].JoinConditions[0].RightFieldName");
        }

        [Fact]
        public void AreEquivalent_ADifferentSecondFieldWithTheSameName_ReturnsFalse()
        {
            var region = Build();
            var area = Build();
            ((TabularDataDefinition)region.Visualizations[0].DataDefinition).Fields.Add(new TextField("region") { FieldLabel = "Region" });
            ((TabularDataDefinition)area.Visualizations[0].DataDefinition).Fields.Add(new TextField("region") { FieldLabel = "Area" });

            AssertDifferent(region, area, "$.Widgets[0].DataSpec.Fields[3].FieldLabel", "$.Widgets[0].DataSpec.Fields[3].UserCaption");
        }

        [Fact]
        public void AreEquivalent_ADuplicateDataSource_ReturnsFalse()
        {
            var duplicated = Load("grid", "dom");
            duplicated.DataSources.Add(Load("grid", "dom").DataSources[0]);

            AssertDifferent(Load("grid", "dom"), duplicated, "$.DataSources[1]");
        }

        [Theory]
        [InlineData("title")]
        [InlineData("host")]
        public void AreEquivalent_AnItemWithAnotherDataSourceWithTheIdOfADeclaredOne_ReturnsFalse(string change)
        {
            var same = BuildWithDeclaredDataSource(out _);
            var changed = BuildWithDeclaredDataSource(out var itemDataSource);
            if (change == "title")
                itemDataSource.Title = "Archive";
            else
                itemDataSource.Host = "archive";

            AssertDifferent(same, changed, "$.DataSources[1]");
        }

        [Theory]
        [InlineData("Sales", 1)]
        [InlineData("Archive", 2)]
        public void AreEquivalent_ADocumentWithADeclaredDataSourceAndItsSavedCopy_ReturnsTrue(string itemDataSourceTitle, int savedDataSources)
        {
            var built = BuildWithDeclaredDataSource(out var itemDataSource);
            var toSave = BuildWithDeclaredDataSource(out var itemDataSourceToSave);
            itemDataSource.Title = itemDataSourceToSave.Title = itemDataSourceTitle;
            var saved = RdashDocument.LoadFromJson(toSave.ToJsonString());

            Assert.Equal(savedDataSources, saved.DataSources.Count);
            Assert.Empty(RdashDocumentComparer.FindDifferences(built, saved));
        }

        [Fact]
        public void AreEquivalent_ADocumentWithTwoItemsOfARestDataSourceAndItsSavedCopy_ReturnsTrue()
        {
            // Each item has its own copy of the data source, with its own URL. They're saved as one data source.
            var api = new RestDataSource { Id = "api", Title = "API" };
            var built = new RdashDocument("Orders");
            foreach (var name in new[] { "orders", "customers" })
            {
                var item = new RestDataSourceItem(name, "https://example.com/" + name, api) { Fields = new List<IField> { new TextField("id") } };
                built.Visualizations.Add(new GridVisualization(name, item).SetColumns("id"));
            }
            var saved = RdashDocument.LoadFromJson(built.ToJsonString());

            Assert.Empty(RdashDocumentComparer.FindDifferences(built, saved));
        }

        [Fact]
        public void AreEquivalent_AChangedColumnOfAChartInAnOlderFormat_ReturnsFalse()
        {
            // In a newer format, the library writes both of these the same way.
            const string usa = "[Geography].[Country].[USA]";
            var names = LoadEdited("bar", "dom", json => ToOlderPivotSpec(json, new JArray(usa), new JArray()));
            var members = LoadEdited("bar", "dom", json => ToOlderPivotSpec(json, new JArray(), new JArray(new JObject { ["UniqueName"] = usa, ["Caption"] = "USA" })));

            AssertDifferent(names, members,
                "$.Widgets[0].VisualizationDataSpec.Columns[0].XmlaElement.DrillDownElements[0]",
                "$.Widgets[0].VisualizationDataSpec.Columns[0].XmlaElement.DrillDownMembers[0]");
        }

        [Fact]
        public void AreEquivalent_AnUnknownSettingOfAVisualizationTheLibraryCannotRead_ReturnsFalse()
        {
            // The library keeps all the JSON of a visualization it can't read, such as this one.
            RdashDocument LoadWithSetting(int value) => LoadEdited("bar", "dom", json =>
            {
                json["Widgets"][0]["DataSpec"]["DataSourceItem"]["Properties"]["Options"] = new JObject { ["$ref"] = "A", ["Value"] = 1 };
                json["Widgets"][0]["Unknown"] = value;
            });

            Assert.IsType<UnsupportedVisualization>(LoadWithSetting(1).Visualizations[0]);
            AssertDifferent(LoadWithSetting(1), LoadWithSetting(2), "$.Widgets[0].Unknown");
        }

        [Fact]
        public void AreEquivalent_AVisualizationTheLibraryCannotRead_ComparesItAsItWasRead()
        {
            // "Auto" isn't a number of columns, so the library can't read the visualization and keeps its JSON.
            var auto = LoadEdited("bar", "revealjs", json => json["Widgets"][0]["ColumnSpan"] = "Auto");
            var saved = RdashDocument.LoadFromJson(LoadEdited("bar", "revealjs", json => json["Widgets"][0]["ColumnSpan"] = "Auto").ToJsonString());
            var retitled = LoadEdited("bar", "revealjs", json =>
            {
                json["Widgets"][0]["ColumnSpan"] = "Auto";
                json["Widgets"][0]["Title"] = "Amount by region";
            });

            Assert.IsType<UnsupportedVisualization>(auto.Visualizations[0]);
            Assert.True(RdashDocumentComparer.AreEquivalent(auto, auto));
            Assert.Empty(RdashDocumentComparer.FindDifferences(auto, saved));
            AssertDifferent(auto, retitled, "$.Widgets[0].Title");
        }

        [Fact]
        public void AreEquivalent_AnEmptyAxisInTheColumnsOfAChartSavedWithAPivotSpec_ReturnsFalse()
        {
            // The library keeps these columns as JSON, so what Reveal JS rewrites in them counts.
            AssertDifferent(LoadEdited("bar", "dom", ToPivotSpec), LoadEdited("bar", "revealjs", ToPivotSpec),
                "$.Widgets[0].VisualizationDataSpec.Columns[0].Axis",
                "$.Widgets[0].VisualizationDataSpec.Columns[0].SummarizationField.ExpandedItems");
        }

        [Fact]
        public void AreEquivalent_NullArguments_Throw()
        {
            var document = Build();

            Assert.Throws<ArgumentNullException>("a", () => RdashDocumentComparer.AreEquivalent(null, document));
            Assert.Throws<ArgumentNullException>("b", () => RdashDocumentComparer.AreEquivalent(document, null));
        }

        [Fact]
        public void AreEquivalent_LeavesBothDocumentsAsTheyWere()
        {
            // Both have content that validation would change: the date filter isn't first, and two joined tables have the same
            // alias. Their state is taken before anything else reads them.
            var built = Build(dateFilterFirst: false, secondJoinField: "code");
            var loaded = RdashDocument.LoadFromJson(RdashSerializer.SerializeObject(Build(dateFilterFirst: false, secondJoinField: "id")));
            var builtState = State(built);
            var loadedState = State(loaded);

            RdashDocumentComparer.AreEquivalent(built, loaded);
            RdashDocumentComparer.FindDifferences(loaded, built);

            AssertSameState(builtState, State(built));
            AssertSameState(loadedState, State(loaded));
        }

        static void AssertDifferent(RdashDocument a, RdashDocument b, params string[] paths)
        {
            Assert.Equal(paths, RdashDocumentComparer.FindDifferences(a, b));
            Assert.False(RdashDocumentComparer.AreEquivalent(a, b));
        }

        static JArray SelectedItems(string fieldName, string value)
        {
            return new JArray(new JObject { ["FieldValues"] = new JObject { [fieldName] = value }, ["ExpansionPath"] = new JArray() });
        }

        static string Read(string fixture, string side)
        {
            return File.ReadAllText(Path.Combine(Environment.CurrentDirectory, "Dashboards", "RoundTrip", $"{fixture}.{side}.json"));
        }

        static RdashDocument Load(string fixture, string side)
        {
            return RdashDocument.LoadFromJson(Read(fixture, side));
        }

        static RdashDocument LoadEdited(string fixture, string side, Action<JObject> edit)
        {
            var json = JsonConvert.DeserializeObject<JObject>(Read(fixture, side), new JsonSerializerSettings { DateParseHandling = DateParseHandling.None });
            edit(json);
            return RdashDocument.LoadFromJson(json.ToString());
        }

        // Set in code, so that the document holds the keys exactly as given.
        static RdashDocument WithOptions(string owner, JObject options)
        {
            var document = Load("bar", "dom");
            var properties = owner == "data source"
                ? document.DataSources[0].Properties
                : ((DataDefinitionBase)document.Visualizations[0].DataDefinition).DataSourceItem.Properties;
            properties["Options"] = options;
            return document;
        }

        static string OptionsPath(string owner)
        {
            return owner == "data source" ? "$.DataSources[0].Properties.Options" : "$.Widgets[0].DataSpec.DataSourceItem.Properties.Options";
        }

        // Set in code, so that the document holds a decimal. A document without a FormatVersion is in an older format.
        static RdashDocument WithScale(bool olderFormat, decimal scale)
        {
            var document = LoadEdited("bar", "dom", json =>
            {
                if (olderFormat)
                    json.Remove("FormatVersion");
            });
            document.DataSources[0].Properties["Scale"] = scale;
            return document;
        }

        // As Reveal saves a chart with only values: with a pivot spec, whose only column is the category.
        static void ToPivotSpec(JObject json)
        {
            var spec = json["Widgets"][0]["VisualizationDataSpec"];
            spec["_type"] = "PivotVisualizationDataSpecType";
            spec["Columns"] = new JArray(spec["Rows"][0].DeepClone());
            spec["Rows"] = new JArray();
        }

        // The same in a document of an older format, whose column is a dimension with a drill down.
        static void ToOlderPivotSpec(JObject json, JArray drillDownElements, JArray drillDownMembers)
        {
            ToPivotSpec(json);
            json["FormatVersion"] = 6;
            json["Widgets"][0]["VisualizationDataSpec"]["Columns"][0]["XmlaElement"] = new JObject
            {
                ["_type"] = "XmlaHierarchyType",
                ["DrillDownElements"] = drillDownElements,
                ["DrillDownMembers"] = drillDownMembers,
            };
        }

        // The document's JSON, written without validation, and its lists and objects, in order.
        static List<object> State(RdashDocument document)
        {
            var state = new List<object> { RdashSerializer.SerializeObject(document), document.DataSources, document.Filters };
            state.AddRange(document.DataSources);
            state.AddRange(document.Filters);
            foreach (var data in document.Visualizations.Select(v => v.DataDefinition).OfType<TabularDataDefinition>())
            {
                state.AddRange(new object[] { data, data.Fields, data.JoinTables, data.DataSourceItem, data.DataSourceItem.DataSource });
                state.AddRange(data.Fields);
                state.AddRange(data.JoinTables);
            }
            return state;
        }

        static void AssertSameState(List<object> expected, List<object> actual)
        {
            Assert.Equal(expected.Count, actual.Count);
            Assert.Equal((string)expected[0], (string)actual[0]);
            for (var i = 1; i < expected.Count; i++)
                Assert.Same(expected[i], actual[i]);
        }

        // The same document on every call. With a secondJoinField, its item has two joined tables with the same alias.
        static RdashDocument Build(bool dateFilterFirst = true, string secondJoinField = null)
        {
            var dataSource = new MicrosoftSqlServerDataSource { Id = "sales-db", Title = "Sales", Host = "db", Database = "Sales" };
            var item = new MicrosoftSqlServerDataSourceItem("Orders", "orders", dataSource)
            {
                Id = "orders",
                Fields = new List<IField> { new TextField("region"), new DateField("order_date"), new NumberField("total") },
            };
            if (secondJoinField != null)
            {
                item.Join("C", "customer_id", "id", Customers(dataSource));
                item.Join("C", "customer_id", secondJoinField, Customers(dataSource));
            }
            var region = new DashboardDataFilter("region", item) { Id = "region" };
            var orderDate = new DashboardDateFilter("Order date") { Id = "order-date" };
            var document = new RdashDocument("Orders");
            document.Filters.AddRange(dateFilterFirst ? new DashboardFilter[] { orderDate, region } : new DashboardFilter[] { region, orderDate });
            document.Visualizations.Add(new ColumnChartVisualization("Total by region", item) { Id = "by-region" }
                .SetLabel("region").SetValue("total").ConnectDashboardFilter(region));
            document.Visualizations.Add(new PieChartVisualization("Share by region", item) { Id = "share" }
                .SetLabel("region").SetValue("total"));
            return document;
        }

        // As Build, with other properties in the data source item of its visualizations.
        static RdashDocument BuildWithItemProperties(Dictionary<string, object> properties)
        {
            var document = Build();
            foreach (var visualization in document.Visualizations)
                ((DataDefinitionBase)visualization.DataDefinition).DataSourceItem.Properties = properties;
            return document;
        }

        // As Build, with the data source also added to the document, as another object.
        static RdashDocument BuildWithDeclaredDataSource(out MicrosoftSqlServerDataSource itemDataSource)
        {
            var document = Build();
            document.DataSources.Add(new MicrosoftSqlServerDataSource { Id = "sales-db", Title = "Sales", Host = "db", Database = "Sales" });
            itemDataSource = (MicrosoftSqlServerDataSource)((DataDefinitionBase)document.Visualizations[0].DataDefinition).DataSourceItem.DataSource;
            return document;
        }

        static DataSourceItem Customers(MicrosoftSqlServerDataSource dataSource)
        {
            return new MicrosoftSqlServerDataSourceItem("Customers", "customers", dataSource)
            {
                Id = "customers",
                Fields = new List<IField> { new TextField("id"), new TextField("code") },
            };
        }
    }
}
