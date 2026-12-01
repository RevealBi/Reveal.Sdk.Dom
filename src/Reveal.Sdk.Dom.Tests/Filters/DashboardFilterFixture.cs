using Newtonsoft.Json.Linq;
using Reveal.Sdk.Dom.Data;
using Reveal.Sdk.Dom.Filters;
using Reveal.Sdk.Dom.Visualizations;
using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace Reveal.Sdk.Dom.Tests
{
    public class DashboardFilterFixture
    {
        [Fact]
        public void IsHidden_IsFalseAndWritten_ByDefault()
        {
            // Arrange
            var filter = new DashboardDateFilter();

            // Act
            var json = JObject.Parse(filter.ToJsonString());

            // Assert
            Assert.False(filter.IsHidden);
            Assert.False((bool)json["IsHidden"]);
        }

        [Fact]
        public void LoadFromJson_KeepsIsHidden_WhenFiltersAreHidden()
        {
            // Arrange: dashboard filters hidden in the Reveal editor
            var source = new DataSourceItemFactory().Create(DataSourceType.REST, "", "")
                .SetFields(new List<IField> { new DateField("Date"), new TextField("City"), new NumberField("Sales") });
            var document = new RdashDocument();
            document.Visualizations.Add(new GridVisualization(source).SetColumns("City", "Sales"));
            document.Filters.Add(new DashboardDateFilter());
            document.Filters.Add(new DashboardDataFilter("City", source));
            var json = JObject.Parse(document.ToJsonString());
            foreach (var filter in json["GlobalFilters"])
                filter["IsHidden"] = true;

            // Act
            var loaded = RdashDocument.LoadFromJson(json.ToString());
            var saved = JObject.Parse(loaded.ToJsonString());

            // Assert
            Assert.Equal(2, loaded.Filters.Count);
            Assert.All(loaded.Filters, filter => Assert.True(filter.IsHidden));
            Assert.All(saved["GlobalFilters"], filter => Assert.True((bool)filter["IsHidden"]));
        }

        // Every dashboard filter type; IsReadOnly is on their common base.
        public static IEnumerable<object[]> FilterTypes => new List<object[]>
        {
            new object[] { "DateGlobalFilterType", typeof(DashboardDateFilter) },
            new object[] { "TabularGlobalFilterType", typeof(DashboardDataFilter) },
            new object[] { "XmlaGlobalFilterType", typeof(DashboardXmlaFilter) },
        };

        [Theory]
        [MemberData(nameof(FilterTypes))]
        public void IsReadOnly_IsFalseAndWritten_ByDefault(string _, Type filterType)
        {
            // Arrange
            var filter = (DashboardFilter)Activator.CreateInstance(filterType, nonPublic: true);

            // Act
            var json = JObject.Parse(filter.ToJsonString());

            // Assert
            Assert.False(filter.IsReadOnly);
            Assert.False((bool)json["IsReadOnly"]);
        }

        [Theory]
        [MemberData(nameof(FilterTypes))]
        public void IsReadOnly_IsWrittenAndLoaded_WhenSet(string typeName, Type filterType)
        {
            // Arrange
            var filter = (DashboardFilter)Activator.CreateInstance(filterType, nonPublic: true);
            filter.IsReadOnly = true;

            // Act
            var json = JObject.Parse(filter.ToJsonString());
            var loaded = RdashDocument.LoadFromJson(new JObject { ["GlobalFilters"] = new JArray(json) }.ToString()).Filters[0];

            // Assert
            Assert.Equal(typeName, (string)json["_type"]);
            Assert.True((bool)json["IsReadOnly"]);
            Assert.IsType(filterType, loaded);
            Assert.True(loaded.IsReadOnly);
        }

        [Fact]
        public void LoadFromJson_KeepsIsReadOnly_WhenEditorMadeFiltersReadOnly()
        {
            // Arrange: dashboard filters as the Reveal editor saves them, some marked read-only (#453)
            var filters = new JArray
            {
                new JObject { ["_type"] = "DateGlobalFilterType", ["Id"] = "_date", ["Title"] = "Date Filter", ["IsReadOnly"] = false, ["RuleType"] = "AllTime", ["IncludeToday"] = true },
                new JObject { ["_type"] = "TabularGlobalFilterType", ["Id"] = "country", ["Title"] = "Country", ["IsReadOnly"] = true, ["SelectedFieldName"] = "Country", ["SelectedItems"] = new JArray() },
                new JObject { ["_type"] = "XmlaGlobalFilterType", ["Id"] = "region", ["Title"] = "Region", ["IsReadOnly"] = true, ["HierarchyUniqueName"] = "[Geography].[Region]", ["SelectedItems"] = new JArray() },
            };
            var json = new JObject { ["Title"] = "Filters", ["FormatVersion"] = 9, ["GlobalFilters"] = filters };

            // Act
            var loaded = RdashDocument.LoadFromJson(json.ToString());
            var saved = JObject.Parse(loaded.ToJsonString());

            // Assert
            Assert.Equal(new[] { false, true, true }, loaded.Filters.Select(filter => filter.IsReadOnly));
            Assert.Equal(new[] { "_date", "country", "region" }, saved["GlobalFilters"].Select(filter => (string)filter["Id"]));
            Assert.Equal(new[] { false, true, true }, saved["GlobalFilters"].Select(filter => (bool)filter["IsReadOnly"]));
        }

        [Fact]
        public void LoadFromJson_LoadsFilterAsEditable_WhenIsReadOnlyIsMissing()
        {
            // Arrange: dashboards saved by older editors don't write IsReadOnly
            var filter = new JObject { ["_type"] = "TabularGlobalFilterType", ["Id"] = "country", ["Title"] = "Country", ["SelectedFieldName"] = "Country", ["SelectedItems"] = new JArray() };

            // Act
            var loaded = RdashDocument.LoadFromJson(new JObject { ["GlobalFilters"] = new JArray(filter) }.ToString());

            // Assert
            Assert.False(loaded.Filters[0].IsReadOnly);
        }

        [Fact]
        public void FieldListSorting_IsAscAndWritten_ByDefault()
        {
            // Arrange
            var filter = new DashboardDataFilter("City", CitySource());

            // Act
            var json = JObject.Parse(filter.ToJsonString());

            // Assert
            Assert.Equal(SortingType.Asc, filter.DataDefinition.FieldListSorting);
            Assert.Equal("Asc", (string)json["DataSpec"]["FieldListSorting"]);
        }

        [Theory]
        [InlineData("Asc")]
        [InlineData("Desc")]
        [InlineData("None")]
        public void LoadFromJson_KeepsFieldListSorting_WhenDashboardFilterHasIt(string fieldListSorting)
        {
            // Arrange: the field list order the Reveal editor saves with a dashboard filter
            var json = DocumentWithCityFilter();
            json["GlobalFilters"][0]["DataSpec"]["FieldListSorting"] = fieldListSorting;

            // Act
            var saved = JObject.Parse(RdashDocument.LoadFromJson(json.ToString()).ToJsonString());

            // Assert
            Assert.Equal(fieldListSorting, (string)saved["GlobalFilters"][0]["DataSpec"]["FieldListSorting"]);
        }

        [Fact]
        public void LoadFromJson_ReadsMissingFieldListSortingAsNone_LikeReveal()
        {
            // Arrange
            var json = DocumentWithCityFilter();
            ((JObject)json["GlobalFilters"][0]["DataSpec"]).Remove("FieldListSorting");

            // Act
            var saved = JObject.Parse(RdashDocument.LoadFromJson(json.ToString()).ToJsonString());

            // Assert
            Assert.Equal("None", (string)saved["GlobalFilters"][0]["DataSpec"]["FieldListSorting"]);
        }

        private static DataSourceItem CitySource()
        {
            return new DataSourceItemFactory().Create(DataSourceType.REST, "", "").SetFields(new List<IField> { new TextField("City"), new NumberField("Sales") });
        }

        private static JObject DocumentWithCityFilter()
        {
            var source = CitySource();
            var document = new RdashDocument();
            document.Visualizations.Add(new GridVisualization(source).SetColumns("City", "Sales"));
            document.Filters.Add(new DashboardDataFilter("City", source));
            return JObject.Parse(document.ToJsonString());
        }
    }
}
