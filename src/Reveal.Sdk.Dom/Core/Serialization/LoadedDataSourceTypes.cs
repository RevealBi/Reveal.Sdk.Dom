using Reveal.Sdk.Dom.Core.Utilities;
using Reveal.Sdk.Dom.Data;
using Reveal.Sdk.Dom.Visualizations;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace Reveal.Sdk.Dom.Core.Serialization
{
    /// <summary>
    /// Gives a loaded document the connector classes Reveal picks from each data source's Provider, and gives each
    /// visualization's data source item the fields its visualizations declare, so a loaded item can build new visualizations.
    /// The objects keep their state as read from the file, so saving them writes the same JSON.
    /// </summary>
    internal static class LoadedDataSourceTypes
    {
        static readonly Dictionary<string, Type> _dataSourceTypes = new Dictionary<string, Type>
        {
            { DataSourceProvider.AmazonAthena, typeof(AmazonAthenaDataSource) },
            { DataSourceProvider.AmazonRedshift, typeof(AmazonRedshiftDataSource) },
            { DataSourceProvider.AmazonS3, typeof(AmazonS3DataSource) },
            { DataSourceProvider.CSV, typeof(CsvDataSource) },
            { DataSourceProvider.GoogleBigQuery, typeof(GoogleBigQueryDataSource) },
            { DataSourceProvider.GoogleSheets, typeof(GoogleSheetsDataSource) },
            { DataSourceProvider.JSON, typeof(JsonDataSource) },
            { DataSourceProvider.LocalFile, typeof(LocalFileDataSource) },
            { DataSourceProvider.MicrosoftAnalysisServices, typeof(MicrosoftAnalysisServicesDataSource) },
            { DataSourceProvider.MicrosoftAzureAnalysisServices, typeof(MicrosoftAzureAnalysisServicesDataSource) },
            { DataSourceProvider.MicrosoftAzureSqlServer, typeof(MicrosoftAzureSqlServerDataSource) },
            { DataSourceProvider.MicrosoftAzureSynapseAnalytics, typeof(MicrosoftAzureSynapseAnalyticsDataSource) },
            { DataSourceProvider.MicrosoftExcel, typeof(ExcelDataSource) },
            { DataSourceProvider.MicrosoftSqlServer, typeof(MicrosoftSqlServerDataSource) },
            { DataSourceProvider.MongoDB, typeof(MongoDBDataSource) },
            { DataSourceProvider.MySQL, typeof(MySqlDataSource) },
            { DataSourceProvider.OData, typeof(ODataDataSource) },
            { DataSourceProvider.Oracle, typeof(OracleDataSource) },
            { DataSourceProvider.PostgreSQL, typeof(PostgreSQLDataSource) },
            { DataSourceProvider.REST, typeof(RestDataSource) },
            { DataSourceProvider.Snowflake, typeof(SnowflakeDataSource) },
            { DataSourceProvider.WebService, typeof(WebServiceDataSource) },
        };

        static readonly Dictionary<string, Type> _dataSourceItemTypes = new Dictionary<string, Type>
        {
            { DataSourceProvider.AmazonAthena, typeof(AmazonAthenaDataSourceItem) },
            { DataSourceProvider.AmazonRedshift, typeof(AmazonRedshiftDataSourceItem) },
            { DataSourceProvider.AmazonS3, typeof(AmazonS3DataSourceItem) },
            { DataSourceProvider.GoogleBigQuery, typeof(GoogleBigQueryDataSourceItem) },
            { DataSourceProvider.GoogleSheets, typeof(GoogleSheetsDataSourceItem) },
            { DataSourceProvider.MicrosoftAnalysisServices, typeof(MicrosoftAnalysisServicesDataSourceItem) },
            { DataSourceProvider.MicrosoftAzureAnalysisServices, typeof(MicrosoftAzureAnalysisServicesDataSourceItem) },
            { DataSourceProvider.MicrosoftAzureSqlServer, typeof(MicrosoftAzureSqlServerDataSourceItem) },
            { DataSourceProvider.MicrosoftAzureSynapseAnalytics, typeof(MicrosoftAzureSynapseAnalyticsDataSourceItem) },
            { DataSourceProvider.MicrosoftExcel, typeof(ExcelFileDataSourceItem) },
            { DataSourceProvider.MicrosoftSqlServer, typeof(MicrosoftSqlServerDataSourceItem) },
            { DataSourceProvider.MongoDB, typeof(MongoDbDataSourceItem) },
            { DataSourceProvider.MySQL, typeof(MySqlDataSourceItem) },
            { DataSourceProvider.OData, typeof(ODataDataSourceItem) },
            { DataSourceProvider.Oracle, typeof(OracleDataSourceItem) },
            { DataSourceProvider.PostgreSQL, typeof(PostgreSqlDataSourceItem) },
            { DataSourceProvider.Snowflake, typeof(SnowflakeDataSourceItem) },
        };

        // Items that the library writes as a wrapper around a resource item, keyed by the resource item's provider.
        static readonly Dictionary<string, Type> _resourceItemTypes = new Dictionary<string, Type>
        {
            { DataSourceProvider.REST, typeof(RestDataSourceItem) },
            { DataSourceProvider.WebService, typeof(WebServiceDataSourceItem) },
        };

        internal static void Apply(RdashDocument document)
        {
            if (document == null)
                return;

            var providers = new Dictionary<string, string>();
            for (var i = 0; i < document.DataSources.Count; i++)
            {
                var dataSource = document.DataSources[i];
                if (dataSource == null)
                    continue;

                var type = GetDataSourceType(dataSource);
                if (type != null)
                    document.DataSources[i] = dataSource = Retype(dataSource, type);
                providers[dataSource.Id] = dataSource.Provider;
            }

            var fields = GetDeclaredFields(document);
            foreach (var dataDefinition in document.Visualizations.Select(v => v.DataDefinition).OfType<DataDefinitionBase>())
            {
                var item = dataDefinition.DataSourceItem;
                if (item == null)
                    continue;

                var type = GetDataSourceItemType(item, providers);
                if (type != null)
                    dataDefinition.DataSourceItem = item = Retype(item, type);

                // Assigned to the backing field, because the setter of some items rewrites their parameters from the fields.
                if (fields.TryGetValue(GetItemKey(item), out var declared))
                    item.SetFieldsWithoutNotification(declared.Select(GetFieldIdentity).ToList());
            }
        }

        static Type GetDataSourceType(DataSource dataSource)
        {
            if (dataSource.Provider == DataSourceProvider.MicrosoftAnalysisServices &&
                dataSource.Properties != null && dataSource.Properties.TryGetValue("Mode", out var mode) && mode as string == "HTTP")
                return typeof(HttpAnalysisServicesDataSource);

            return dataSource.Provider != null && _dataSourceTypes.TryGetValue(dataSource.Provider, out var type) ? type : null;
        }

        static Type GetDataSourceItemType(DataSourceItem item, Dictionary<string, string> providers)
        {
            if (item.ResourceItem != null && TryGetProvider(providers, item.ResourceItem.DataSourceId, out var resourceProvider) &&
                _resourceItemTypes.TryGetValue(resourceProvider, out var wrapperType))
                return wrapperType;

            return TryGetProvider(providers, item.DataSourceId, out var provider) && _dataSourceItemTypes.TryGetValue(provider, out var type) ? type : null;
        }

        static bool TryGetProvider(Dictionary<string, string> providers, string dataSourceId, out string provider)
        {
            provider = null;
            return dataSourceId != null && providers.TryGetValue(dataSourceId, out provider) && provider != null;
        }

        // The union by field name of the fields the visualizations declare for each item, the first declaration winning.
        static Dictionary<string, List<IField>> GetDeclaredFields(RdashDocument document)
        {
            var fields = new Dictionary<string, List<IField>>();
            foreach (var tdd in document.Visualizations.Select(v => v.DataDefinition).OfType<TabularDataDefinition>())
            {
                if (tdd.DataSourceItem == null)
                    continue;

                var key = GetItemKey(tdd.DataSourceItem);
                if (!fields.TryGetValue(key, out var itemFields))
                    fields[key] = itemFields = new List<IField>();

                foreach (var field in tdd.Fields ?? new List<IField>())
                {
                    if (field != null && !itemFields.Any(existing => existing.FieldName == field.FieldName))
                        itemFields.Add(field);
                }
            }
            return fields;
        }

        // A new field with only what identifies the field in the data, so a visualization's own state (label, filter,
        // formatting, sorting) doesn't reach visualizations built from the item.
        static IField GetFieldIdentity(IField field)
        {
            var identity = (IField)Activator.CreateInstance(field.GetType(), field.FieldName);
            if (field is IFieldDataType source && identity is IFieldDataType target)
                target.DataType = source.DataType;
            identity.IsCalculated = field.IsCalculated;
            identity.Expression = field.Expression;
            identity.TableAlias = field.TableAlias;
            return identity;
        }

        static string GetItemKey(DataSourceItem item) => $"{item.DataSourceId}\n{item.Id}";

        // Creates the connector class without running its constructor, and gives it the loaded object's state.
        static T Retype<T>(T source, Type type) where T : class
        {
            if (source.GetType() == type)
                return source;

#if NETFRAMEWORK
            var target = (T)System.Runtime.Serialization.FormatterServices.GetUninitializedObject(type);
#else
            var target = (T)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(type);
#endif
            for (var current = typeof(T); current != null; current = current.BaseType)
            {
                foreach (var field in current.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                    field.SetValue(target, field.GetValue(source));
            }
            return target;
        }
    }
}
