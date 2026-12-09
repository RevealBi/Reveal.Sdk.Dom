using Newtonsoft.Json;
using Reveal.Sdk.Dom.Core.Constants;
using System.Collections.Generic;

namespace Reveal.Sdk.Dom.Visualizations.Settings
{
    public sealed class GridVisualizationSettings : GridVisualizationSettingsBase
    {
        public GridVisualizationSettings()
        {
            SchemaTypeName = SchemaTypeNames.GridVisualizationSettingsType;
            VisualizationType = VisualizationTypes.GRID;
        }

        /// <summary>
        /// Gets or sets the columns used to group rows, in grouping priority order.
        /// </summary>
        [JsonProperty("GroupedColumns")]
        public List<GridColumnGrouping> GroupedColumns { get; set; } = new List<GridColumnGrouping>();

        /// <summary>
        /// Gets or sets the columns used to sort rows, in sorting priority order.
        /// </summary>
        [JsonProperty("SortedColumns")]
        public List<GridColumnSort> SortedColumns { get; set; } = new List<GridColumnSort>();

        /// <summary>
        /// Gets or sets the columns that display summary calculations.
        /// </summary>
        [JsonProperty("SummarizedColumns")]
        public List<GridColumnSummary> SummarizedColumns { get; set; } = new List<GridColumnSummary>();

        /// <summary>
        /// Gets or sets the grid's HideGrandTotals setting. Reveal writes it on every grid, but current grids don't read it:
        /// Reveal reads it only when migrating a legacy XMLA grid, which it turns into a pivot. It is kept so a load and save doesn't drop it.
        /// A grid's summary row comes from <see cref="SummarizedColumns"/>.
        /// </summary>
        [JsonProperty("HideGrandTotals")]
        public bool HideGrandTotals { get; set; } = false;

        /// <summary>
        /// Gets or sets whether the grid should have paging enabled. 
        /// Paging is supported only when <c>ProcessDataOnServer</c> is set to <c>true</c> and is not compatible with Data Blending.
        /// Supported data sources include: Athena, BigQuery, MySQL, Oracle, PostgreSQL, SQL Server, and SyBase.
        /// </summary>
        [JsonProperty("PagedRows")]
        public bool IsPagingEnabled { get; set; } = false;

        /// <summary>
        /// Gets or sets the number of rows to display per page.
        /// </summary>
        [JsonProperty("PagedRowsSize")]
        public int PageSize { get; set; } = 50;

        /// <summary>
        /// Gets or sets whether the first column in the grid is fixed.
        /// </summary>
        [JsonIgnore()]
        public bool IsFirstColumnFixed
        {
            get { return Style.FixedLeftColumns; }
            set { Style.FixedLeftColumns = value; }
        }
    }
}
