[![Reveal.Sdk.Dom Build](https://github.com/RevealBi/Reveal.Sdk.Dom/actions/workflows/build-dom.yml/badge.svg?branch=main)](https://github.com/RevealBi/Reveal.Sdk.Dom/actions/workflows/build-dom.yml)

# Reveal.Sdk.Dom
The Reveal.Sdk.Dom is a Document Object Model (DOM) for the [Reveal](https://www.revealbi.io/) **.rdash** file format. It allows developer using the [Reveal SDK](https://www.revealbi.io/) to load, edit, and create dashboards using .NET.

The Reveal.Sdk.Dom is currently **BETA** so expect things to not work, or to possibly break in a future release.

Check out the [Samples](https://github.com/RevealBi/Reveal.Sdk.Dom/tree/main/e2e/Sandbox/Factories) in the Sandbox application I am using to develop and test the API.

## Quick Start Guide

Install the Reveal.Sdk.Dom NuGet package:

[![Nuget (with prereleases)](https://img.shields.io/nuget/vpre/Reveal.Sdk.Dom)](https://www.nuget.org/packages/Reveal.Sdk.Dom/)

### Load Dashboard

```cs
string filePath = Path.Combine(Environment.CurrentDirectory, "Sales.rdash");
var document = RdashDocument.Load(filePath);
```

A visualization the library can't read, such as the old map visualization, doesn't stop the dashboard from loading: it
becomes an `UnsupportedVisualization`, whose `Reason` says why, and is saved as it was read. Its title, position and
size can still be changed, and `Import` skips it with a warning.

### Create Dashboard

```cs
//create the dashboard document
var document = new RdashDocument("My Dashboard");

//create a data source item using a REST service
var jsonDataSourceItem = new RestServiceBuilder("https://excel2json.io/api/share/6e0f06b3-72d3-4fec-7984-08da43f56bb9")
    .SetTitle("JSON Data Source")
    .SetSubtitle("Sales by Category")
    .SetFields(new List<Field>() //must define the fields returned from the data set
    {
        new NumberField("CategoryID"),
        new TextField("CategoryName"),
        new TextField("ProductName"),
        new NumberField("ProductSales"),
    })
    .Build();

//add a Pie Chart to the dashboard using the REST service as the data source
document.Visualizations.Add(new PieChartVisualization("My Pie Chart", jsonDataSourceItem)
    .SetLabel("CategoryName")
    .SetValue("ProductSales"));

//save the document as an .rdash file
document.Save(filePath);

//optionally load the document into a RevealView
var json = document.ToJsonString();
_revealView.Dashboard = await RVDashboard.LoadFromJsonAsync(json);
```

### Compare Dashboards

`RdashDocumentComparer.AreEquivalent` tells whether two documents describe the same dashboard, for example to find out
whether a dashboard changed after Reveal saved it:

```cs
var original = RdashDocument.LoadFromJson(originalJson);
var saved = RdashDocument.LoadFromJson(savedJson);
bool unchanged = RdashDocumentComparer.AreEquivalent(original, saved);
```

It ignores what Reveal rewrites when it saves a dashboard that didn't change: format versions, empty column axes, default
legend positions that one of the documents doesn't set, and the order of JSON properties. Any other difference counts,
including the order of visualizations.

Loading a dashboard doesn't keep everything in its JSON, such as settings this library doesn't model, so a difference
there isn't detected. Free-form values, such as those in a data source's `Properties`, are compared exactly, so the same
value in another form, such as `1` and `1.0`, can count as different. Parts of a dashboard that this library keeps as JSON
are compared as they are, so what Reveal rewrites there counts as a difference.

### Date Filters

New date filters default to AllTime when no rule is supplied, including title-only dashboard filters. Supply a `DateFilterRule` to choose a selection, then replace it through the public `Rule` property:

```cs
var allDates = new DashboardDateFilter();
var titledDates = new DashboardDateFilter("All Dates");
var allFieldDates = new DateTimeFilter();
var allXmlaDates = new XmlaDateFilter();

var salesDate = new DashboardDateFilter("Sales Date",
    DateFilterRule.Last(90, PeriodType.Day, includeToday: false));
document.Filters.Add(salesDate);

salesDate.Rule = DateFilterRule.This(PeriodType.Quarter);
salesDate.Rule = DateFilterRule.Next(7, PeriodType.Day);

var orderDate = new DateTimeFilter(DateFilterRule.Next(7, PeriodType.Day));
visualization.AddDataFilter("OrderDate", orderDate)
    .ConnectDashboardFilter(salesDate, "OrderDate");

var xmlaDate = new XmlaDateFilter(DateFilterRule.ToDate(PeriodType.Year));
var customDate = new DashboardDateFilter(
    DateFilterRule.Custom(new DateTime(2026, 1, 1), new DateTime(2026, 3, 31)));
```

`Last` selects a rolling window; `Previous` selects complete preceding periods. `Next` begins at the start of the next period (tomorrow for days, next month for months). For days, `includeToday: true` starts it today instead: `DateFilterRule.Next(7, PeriodType.Day, includeToday: true)` is today and the following six days. `includeToday` only affects day windows. Starting a `Next` window today needs a Reveal SDK version with include-today support for `Next` day windows; older SDKs ignore it and start the window tomorrow. `This` selects the current period in full, and `ToDate` selects its start through today. Weeks start on Monday. `Last` and `ToDate` also accept `includeToday`; setting it to `false` evaluates the window as of yesterday. `Custom` accepts inclusive endpoints and allows `null` for an open endpoint. It keeps only the calendar date of each endpoint, whatever its `DateTime.Kind`, and writes it as UTC midnight of that date (`2026-01-01T00:00:00Z`, as Reveal writes it), so `DateTime.Today` means today's date on any server and in any browser. Use `DateFilterRule.AllTime` to remove the date restriction.

Setting `Rule` also activates rule filtering for `DateTimeFilter` and `XmlaDateFilter` and clears any previous selected values. The existing `FilterType` and `SelectedValues` properties still support other field-filter modes.

Passing an explicit null rule to a constructor or `Rule` is invalid; use `DateFilterRule.AllTime` to remove a selection. Date filters expose no `SetRule` method. The legacy date selection API (`DateRuleType`, `RuleType`, `CustomDateRange`, and `IncludeToday`) is no longer public. Existing RDASH files preserve saved selections through internal serialization members, including built-in date rules and their `IncludeToday` value. For example, replace a `LastYear` object initializer with `DateFilterRule.Last(1, PeriodType.Year)`, and `TrailingTwelveMonths` with `DateFilterRule.Previous(12, PeriodType.Month)`.

#### Date filter IDs, bindings, and links

Date bindings and visualization imports use the selected filter's `Id`. Replace `new DashboardDateFilterBinding("OrderDate")` with `new DashboardDateFilterBinding(salesDate, "OrderDate")`, or use `visualization.ConnectDashboardFilter(salesDate, "OrderDate")`. Without a field name, `ConnectDashboardFilter` and `ConnectDashboardFilters` bind each date filter to the item's only `DateField` or `DateTimeField` (or, when it has several, the one named `Date`), and throw when there is no such field; pass the field name to `ConnectDashboardFilter` in that case.

Date links require the source filter and the target filter (or its ID). This supports dashboards with multiple date filters and different IDs in each dashboard:

```cs
// Load dashboards that have already been saved by the current Reveal SDK.
var source = RdashDocument.Load("Orders.rdash");
var target = RdashDocument.Load("Deliveries.rdash");
var sourceDate = source.Filters.OfType<DashboardDateFilter>()
    .Single(f => f.Title == "Order Date");
var targetDate = target.Filters.OfType<DashboardDateFilter>()
    .Single(f => f.Title == "Delivery Date");
var dateLink = new DateLinkFilter(sourceDate, targetDate);
// Alternatively: new DateLinkFilter(sourceDate, targetDate.Id)
```

`DateLinkFilter()` is now internal for legacy JSON loading. New links serialize the actual source ID in `Value` and the target ID in `Namespace`.

**New document format:** new dashboards use format 8, and every new dashboard date filter receives its own GUID. Bindings, imports, and links preserve the selected filter's ID. Legacy `_date` defaults exist only in JSON readers. The writer also emits explicit date hierarchies, date field settings, XMLA drill members, and single-value conditional formatting required by this document format.

Fiscal-year settings belong on `DateField.Settings` or `DateTimeField.Settings` (a `DateTimeFieldSettings`), rather than on `DateTimeFilter`. The old filter-level property is internal for JSON compatibility.

**Existing files:** older dashboards load, save, and import through the normal serialization path. Loaded documents retain their version, and internal serialization members preserve legacy date selections and IDs. Malformed JSON still reports a parse error.

Saved date-filter IDs, including `_date` and GUIDs, are retained during loading, cloning, and import. A date filter with a missing ID is incomplete input: it receives a normal generated GUID rather than being mapped to `_date`, and a missing rule defaults to AllTime. Separate legacy binding targets that omit `GlobalFilterId` still resolve to `_date`.

The tested runtime baseline is Reveal SDK **2.2.1**. This is not a claim about the earliest supported release. SDK 1.7.3 rewrites date-filter IDs even in a document marked as modern and is incompatible with new GUID-based creation. Existing saved legacy date selections remain readable without exposing the old creation API.

The existing WPF Sandbox references SDK 1.7.3. Its build checks compilation; use a compatible current SDK host to exercise new GUID-based date filters.
