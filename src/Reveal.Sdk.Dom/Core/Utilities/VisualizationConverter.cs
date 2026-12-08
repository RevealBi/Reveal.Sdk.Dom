using Newtonsoft.Json;
using Reveal.Sdk.Dom.Core.Serialization;
using Reveal.Sdk.Dom.Visualizations;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Reveal.Sdk.Dom.Core.Utilities
{
    /// <summary>
    /// Provides methods for converting visualizations between different types.
    /// </summary>
    public static class VisualizationConverter
    {
        /// <summary>
        /// Converts a visualization to a <see cref="GridVisualization"/> over the same data source item, with the same ID,
        /// title, description, layout, fields, filters and filter bindings.
        /// </summary>
        /// <param name="sourceVisualization">The visualization to convert.</param>
        /// <param name="options">The conversion options, or <c>null</c> for the defaults, which include only the fields
        /// the visualization uses.</param>
        /// <returns>
        /// A new <see cref="GridVisualization"/>, or <c>null</c> if the visualization can't be converted: see
        /// <see cref="CanConvertToGrid(IVisualization)"/>. It is also <c>null</c> if the visualization has no tabular data
        /// definition or data source item, or no columns to show.
        /// </returns>
        /// <exception cref="ArgumentNullException"><paramref name="sourceVisualization"/> is <c>null</c>.</exception>
        public static GridVisualization ToGrid(IVisualization sourceVisualization, GridConversionOptions options = null)
        {
            if (sourceVisualization == null)
                throw new ArgumentNullException(nameof(sourceVisualization));

            options = options ?? new GridConversionOptions();

            // Check if conversion is possible
            if (!CanConvertToGrid(sourceVisualization))
                return null;

            // Verify we have a TabularDataDefinition
            if (!(sourceVisualization.DataDefinition is TabularDataDefinition tabularDataDefinition))
                return null;

            // The item is shared with the source visualization (and, once loaded, with others), so it is left as it is.
            var dataSourceItem = tabularDataDefinition.DataSourceItem;
            if (dataSourceItem == null)
                return null;

            // Each column's field name, with the value whose column it is (null for a dimension's column)
            var addedFields = new Dictionary<string, NumberDataField>(StringComparer.OrdinalIgnoreCase);

            // Extract columns based on options
            var columns = options.IncludeAllFields
                ? ExtractAllFields(tabularDataDefinition)
                : ExtractVisualizationFields(sourceVisualization, addedFields);

            if (columns == null || columns.Count == 0)
                return null;

            // Create new GridVisualization
            var gridVisualization = new GridVisualization(sourceVisualization.Title, dataSourceItem)
            {
                Id = sourceVisualization.Id,
                BackgroundColor = sourceVisualization.BackgroundColor,
                IsTitleVisible = sourceVisualization.IsTitleVisible,
                ColumnSpan = sourceVisualization.ColumnSpan,
                RowSpan = sourceVisualization.RowSpan,
                Description = sourceVisualization.Description
            };

            // The grid keeps the source visualization's own fields (filters, formatting, sorting, calculated expressions),
            // not the item's, which may be a loaded item's union of every visualization's fields.
            var gridFields = tabularDataDefinition.Fields.Clone();
            foreach (var field in gridFields)
            {
                if (field.FieldName != null && addedFields.TryGetValue(field.FieldName, out var value) && value != null)
                    TakeValueFormats(field, value);
            }
            ((TabularDataDefinition)gridVisualization.DataDefinition).Fields = gridFields;

            // Add columns
            foreach (var column in columns)
            {
                gridVisualization.Columns.Add(column);
            }

            // Copy filters and filter bindings
            if (sourceVisualization.Filters != null)
            {
                gridVisualization.Filters.Clear();
                foreach (var filter in sourceVisualization.Filters)
                {
                    gridVisualization.Filters.Add(filter);
                }
            }

            if (sourceVisualization.FilterBindings != null)
            {
                gridVisualization.FilterBindings.Clear();
                foreach (var binding in sourceVisualization.FilterBindings)
                {
                    gridVisualization.FilterBindings.Add(binding);
                }
            }

            return gridVisualization;
        }

        /// <summary>
        /// Determines whether a visualization can be converted to a grid.
        /// </summary>
        /// <param name="visualization">The visualization to check.</param>
        /// <returns><c>true</c> if the visualization can be converted; otherwise, <c>false</c>.</returns>
        public static bool CanConvertToGrid(IVisualization visualization)
        {
            if (visualization == null)
                return false;

            // These types cannot be converted
            var incompatibleTypes = new[]
            {
                ChartType.Grid,
                ChartType.TextBox,
                ChartType.Text,
                ChartType.Custom,
                ChartType.Image,
                ChartType.Unknown // an UnsupportedVisualization, whose data the library doesn't read
            };

            return !incompatibleTypes.Contains(visualization.ChartType);
        }

        /// <summary>
        /// Extracts all fields from the TabularDataDefinition.
        /// </summary>
        private static List<TabularColumn> ExtractAllFields(TabularDataDefinition dataDefinition)
        {
            var columns = new List<TabularColumn>();
            var addedFields = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            if (dataDefinition.Fields == null)
                return columns;

            foreach (var field in dataDefinition.Fields)
            {
                if (!string.IsNullOrEmpty(field.FieldName) && addedFields.Add(field.FieldName))
                {
                    columns.Add(new TabularColumn(field.FieldName));
                }
            }

            return columns;
        }

        /// <summary>
        /// Like Reveal's editor, a value's column takes the value's own formatting and conditional formatting,
        /// as a copy the grid doesn't share with the source visualization.
        /// </summary>
        private static void TakeValueFormats(IField field, NumberDataField value)
        {
            if (field is NumberField numberField && value.Formatting != null)
                numberField.Formatting = CloneUtility.Clone(value.Formatting);

            ((IFieldConditionalFormatting)field).ConditionalFormatting = value.ConditionalFormatting == null
                ? null
                : JsonConvert.DeserializeObject<Dictionary<string, object>>(RdashSerializer.SerializeObject(value.ConditionalFormatting),
                    new JsonSerializerSettings { DateParseHandling = DateParseHandling.None });
        }

        /// <summary>
        /// Extracts only the fields actively used in the visualization. Like Reveal's editor when it switches a chart to a grid,
        /// every column is visible and post-calculated values are skipped, since their fields aren't fields of the grid's data.
        /// </summary>
        private static List<TabularColumn> ExtractVisualizationFields(IVisualization visualization, Dictionary<string, NumberDataField> addedFields)
        {
            var columns = new List<TabularColumn>();

            // Extract from interface-based properties
            AddColumnsFromCategory(visualization, addedFields, columns);
            AddColumnsFromCategories(visualization, addedFields, columns);
            AddColumnsFromLabel(visualization, addedFields, columns);
            AddColumnsFromLabels(visualization, addedFields, columns);
            AddColumnsFromValues(visualization, addedFields, columns);
            AddColumnsFromRows(visualization, addedFields, columns);
            AddColumnsFromColumns(visualization, addedFields, columns);
            AddColumnsFromFinance(visualization, addedFields, columns);
            AddColumnsFromDate(visualization, addedFields, columns);
            AddColumnsFromTargets(visualization, addedFields, columns);
            AddColumnsFromMap(visualization, addedFields, columns);
            AddColumnsFromAxis(visualization, addedFields, columns);

            return columns;
        }

        private static void AddColumnsFromCategory(IVisualization visualization, Dictionary<string, NumberDataField> addedFields, List<TabularColumn> columns)
        {
            if (visualization is ICategory category)
            {
                AddDimensionColumn(category.Category, addedFields, columns);
            }
        }

        private static void AddColumnsFromCategories(IVisualization visualization, Dictionary<string, NumberDataField> addedFields, List<TabularColumn> columns)
        {
            if (visualization is ICategories categories)
            {
                AddDimensionColumns(categories.Categories, addedFields, columns);
            }
        }

        private static void AddColumnsFromLabel(IVisualization visualization, Dictionary<string, NumberDataField> addedFields, List<TabularColumn> columns)
        {
            if (visualization is ILabel label)
            {
                AddDimensionColumn(label.Label, addedFields, columns);
            }
        }

        private static void AddColumnsFromLabels(IVisualization visualization, Dictionary<string, NumberDataField> addedFields, List<TabularColumn> columns)
        {
            if (visualization is ILabels labels)
            {
                AddDimensionColumns(labels.Labels, addedFields, columns);
            }
        }

        private static void AddColumnsFromValues(IVisualization visualization, Dictionary<string, NumberDataField> addedFields, List<TabularColumn> columns)
        {
            if (visualization is IValues values)
            {
                AddMeasureColumns(values.Values, addedFields, columns);
            }
        }

        private static void AddColumnsFromRows(IVisualization visualization, Dictionary<string, NumberDataField> addedFields, List<TabularColumn> columns)
        {
            if (visualization is IRows rows)
            {
                AddDimensionColumns(rows.Rows, addedFields, columns);
            }
        }

        private static void AddColumnsFromColumns(IVisualization visualization, Dictionary<string, NumberDataField> addedFields, List<TabularColumn> columns)
        {
            if (visualization is IColumns cols)
            {
                AddDimensionColumns(cols.Columns, addedFields, columns);
            }
        }

        private static void AddColumnsFromFinance(IVisualization visualization, Dictionary<string, NumberDataField> addedFields, List<TabularColumn> columns)
        {
            if (visualization is IFinance finance)
            {
                AddMeasureColumns(finance.Opens, addedFields, columns);
                AddMeasureColumns(finance.Highs, addedFields, columns);
                AddMeasureColumns(finance.Lows, addedFields, columns);
                AddMeasureColumns(finance.Closes, addedFields, columns);
            }
        }

        private static void AddColumnsFromDate(IVisualization visualization, Dictionary<string, NumberDataField> addedFields, List<TabularColumn> columns)
        {
            if (visualization is IDate date)
            {
                AddDimensionColumn(date.Date, addedFields, columns);
            }
        }

        private static void AddColumnsFromTargets(IVisualization visualization, Dictionary<string, NumberDataField> addedFields, List<TabularColumn> columns)
        {
            if (visualization is ITargets targets)
            {
                AddMeasureColumns(targets.Targets, addedFields, columns);
            }
        }

        private static void AddColumnsFromMap(IVisualization visualization, Dictionary<string, NumberDataField> addedFields, List<TabularColumn> columns)
        {
            // ScatterMapVisualization has specific properties for map data
            if (visualization is ScatterMapVisualization scatterMap)
            {
                AddDimensionColumn(scatterMap.Label, addedFields, columns);
                AddDimensionColumn(scatterMap.Latitude, addedFields, columns);
                AddDimensionColumn(scatterMap.Longitude, addedFields, columns);
                AddDimensionColumn(scatterMap.MapColorCategory, addedFields, columns);
                AddMeasureColumns(scatterMap.MapColor, addedFields, columns);
                AddMeasureColumns(scatterMap.BubbleRadius, addedFields, columns);
            }
            // ChoroplethVisualization has locations and map color
            else if (visualization is ChoroplethVisualization choropleth)
            {
                AddDimensionColumns(choropleth.Locations, addedFields, columns);
                AddDimensionColumn(choropleth.MapColor, addedFields, columns);
            }
        }

        private static void AddColumnsFromAxis(IVisualization visualization, Dictionary<string, NumberDataField> addedFields, List<TabularColumn> columns)
        {
            if (visualization is IAxis axis)
            {
                AddMeasureColumns(axis.XAxes, addedFields, columns);
                AddMeasureColumns(axis.YAxes, addedFields, columns);
            }
        }

        private static void AddDimensionColumn(DimensionColumn column, Dictionary<string, NumberDataField> addedFields, List<TabularColumn> columns)
        {
            if (column?.DataField != null)
            {
                AddColumn(column.DataField.FieldName, null, addedFields, columns);
            }
        }

        private static void AddColumn(string fieldName, NumberDataField value, Dictionary<string, NumberDataField> addedFields, List<TabularColumn> columns)
        {
            if (!string.IsNullOrEmpty(fieldName) && !addedFields.ContainsKey(fieldName))
            {
                addedFields.Add(fieldName, value);
                columns.Add(new TabularColumn(fieldName));
            }
        }

        private static void AddDimensionColumns(IEnumerable<DimensionColumn> dimensionColumns, Dictionary<string, NumberDataField> addedFields, List<TabularColumn> columns)
        {
            if (dimensionColumns == null)
                return;

            foreach (var column in dimensionColumns)
            {
                AddDimensionColumn(column, addedFields, columns);
            }
        }

        private static void AddMeasureColumn(MeasureColumn column, Dictionary<string, NumberDataField> addedFields, List<TabularColumn> columns)
        {
            if (column?.DataField != null && !column.DataField.IsCalculated)
            {
                AddColumn(column.DataField.FieldName, column.DataField, addedFields, columns);
            }
        }

        private static void AddMeasureColumns(IEnumerable<MeasureColumn> measureColumns, Dictionary<string, NumberDataField> addedFields, List<TabularColumn> columns)
        {
            if (measureColumns == null)
                return;

            foreach (var column in measureColumns)
            {
                AddMeasureColumn(column, addedFields, columns);
            }
        }
    }
}
