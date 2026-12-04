using Reveal.Sdk.Dom.Filters;
using System;
using System.Linq;

namespace Reveal.Sdk.Dom.Visualizations
{
    public static class IVisualizationExtensions
    {
        public static T SetPosition<T>(this T visualization, int rowSpan, int columnSpan)
            where T : IVisualization
        {
            visualization.RowSpan = rowSpan;
            visualization.ColumnSpan = columnSpan;
            return visualization;
        }

        /// <summary>
        /// Sets the data filter of a field of the data source item: it filters the source rows before they are aggregated.
        /// To keep the top or bottom categories by an aggregated value, set the value's <see cref="NumberDataField.Filter"/> instead.
        /// </summary>
        public static T AddDataFilter<T, TFilter>(this T visualization, string fieldName, TFilter filter)
            where T : IVisualization
            where TFilter : IFilter
        {
            try
            {
                if (visualization.DataDefinition is TabularDataDefinition tdd)
                {
                    var field = tdd.Fields.Where(x => x.FieldName == fieldName).First();
                    var filterField = (FieldBase<TFilter>)field;
                    filterField.DataFilter = filter;
                }
            }
            catch (InvalidOperationException ex)
            {
                throw new Exception($"AddDataFilter: Field {fieldName} cannot be found.");
            }
            catch
            {
                throw new Exception($"AddDataFilter: Field {fieldName} is not compatible with {filter.GetType()}.");
            }

            return visualization;
        }

        public static T AddFilter<T>(this T visualization, string field)
            where T : IVisualization
        {
            if (visualization.DataDefinition is TabularDataDefinition tdd)
            {
                tdd.QuickFilters.Add(new VisualizationFilter(field));
                //visualization.Filters.Add(new VisualizationFilter(field)); //todo: can we expose a Filters property on IVisualization? Can the filters property apply to both Tabular and Xmla?
            }
            return visualization;
        }

        public static T AddFilters<T>(this T visualization, params string[] fields)
            where T : IVisualization
        {
            foreach (var field in fields)
            {
                visualization.AddFilter(field);
            }
            return visualization;
        }

        public static T ConnectDashboardFilter<T>(this T visualization, DashboardFilter dashboardFilter)
            where T : IVisualization
        {
            return visualization.ConnectDashboardFilter(dashboardFilter, null);
        }

        // TODO: Do we need to check if the field is not found?
        public static T ConnectDashboardFilter<T>(this T visualization, DashboardFilter dashboardFilter, string fieldName)
            where T : IVisualization
        {
            if (dashboardFilter is DashboardDateFilter dateFilter)
            {
                visualization.FilterBindings.Add(new DashboardDateFilterBinding(dateFilter, fieldName ?? GetOnlyDateFieldName(visualization)));
            }
            else if (dashboardFilter is DashboardDataFilter dataFilter)
            {
                var binding = fieldName == null ? new DashboardDataFilterBinding(dataFilter) : new DashboardDataFilterBinding(dataFilter, fieldName);
                visualization.FilterBindings.Add(binding);
            }
            return visualization;
        }

        public static T ConnectDashboardFilters<T>(this T visualization, params DashboardFilter[] dashboardFilter)
            where T : IVisualization
        {
            foreach (var filter in dashboardFilter)
            {
                visualization.ConnectDashboardFilter(filter);
            }
            return visualization;
        }

        private static string GetOnlyDateFieldName(IVisualization visualization)
        {
            var fields = visualization.DataDefinition is TabularDataDefinition tdd
                ? tdd.Fields
                : visualization.DataDefinition?.DataSourceItem?.Fields;
            var dateFields = (fields ?? Enumerable.Empty<IField>()).Where(f => f is DateField || f is DateTimeField).ToList();
            if (dateFields.Count > 1)
            {
                // Without a field name, a date filter used to bind a field called "Date": keep doing that when the item has one.
                var named = dateFields.FirstOrDefault(f => f.FieldName == "Date");
                if (named != null)
                    return named.FieldName;
            }
            if (dateFields.Count != 1)
            {
                var found = dateFields.Count == 0 ? "has no date field" : $"has {dateFields.Count} date fields and none is named \"Date\"";
                throw new InvalidOperationException($"Cannot connect a dashboard date filter to \"{visualization.Title}\": its data source item {found}. Pass the field name to ConnectDashboardFilter(filter, fieldName).");
            }
            return dateFields[0].FieldName;
        }
    }
}
