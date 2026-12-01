using Reveal.Sdk.Dom;
using Reveal.Sdk.Dom.Filters;
using Reveal.Sdk.Dom.Visualizations;
using Sandbox.DashboardFactories;
using Sandbox.Helpers;

namespace Sandbox.DashboardCreators
{
    internal class FieldListSorting : IDashboardCreator
    {
        public string Name { get; } = "Field List Sorting";

        public RdashDocument CreateDashboard()
        {
            var dataSourceItem = DataSourceFactory.GetMarketingDataSourceItem();

            var document = new RdashDocument()
            {
                Title = "Field List Sorting",
                Description = "Edit a widget to see its field list order"
            };

            document.Filters.Add(new DashboardDataFilter("Territory", dataSourceItem));

            var ascending = new GridVisualization("Asc (default)", dataSourceItem).SetColumns("Territory", "Spend", "Budget");

            var descending = new GridVisualization("Desc", dataSourceItem).SetColumns("Territory", "Spend", "Budget");
            descending.DataDefinition.AsTabular().FieldListSorting = SortingType.Desc;

            var unsorted = new GridVisualization("None (data source order)", dataSourceItem).SetColumns("Territory", "Spend", "Budget");
            unsorted.DataDefinition.AsTabular().FieldListSorting = SortingType.None;

            document.Visualizations.Add(ascending);
            document.Visualizations.Add(descending);
            document.Visualizations.Add(unsorted);

            return document;
        }
    }
}
