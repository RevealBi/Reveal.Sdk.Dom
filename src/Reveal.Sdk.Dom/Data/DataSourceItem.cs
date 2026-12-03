using Newtonsoft.Json;
using Reveal.Sdk.Dom.Core;
using Reveal.Sdk.Dom.Core.Constants;
using Reveal.Sdk.Dom.Core.Utilities;
using Reveal.Sdk.Dom.Visualizations;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Reveal.Sdk.Dom.Data
{
    public class DataSourceItem : SchemaType
    {
        public DataSourceItem(string title, DataSource dataSource) : this()
        {
            Initialize(dataSource ?? new DataSource(), title);
        }

        public DataSourceItem()
        {
            SchemaTypeName = SchemaTypeNames.DataSourceItemType;
        }

        private string _id = Guid.NewGuid().ToString();
        [JsonProperty(Order = 0)]
        public string Id
        {
            get => _id;
            set
            {
                _id = string.IsNullOrEmpty(value) ? Guid.NewGuid().ToString() : value;
                if (ResourceItem != null) //if we are dealing with a resource item, set the id on the resource item to be the same
                    ResourceItem.Id = _id;
            }
        }

        [JsonProperty(Order = 1)]
        public string Title { get; set; }

        private string _subtitle;
        [JsonProperty(Order = 2)]
        public string Subtitle
        {
            get => _subtitle;
            set
            {
                _subtitle = value;
                if (ResourceItem != null)
                    ResourceItem.Subtitle = value;
            }
        }

        [JsonProperty(Order = 3)]
        internal string DataSourceId { get; set; }

        [JsonProperty(Order = 4)]
        internal bool HasTabularData { get; set; } = true;

        [JsonProperty(Order = 5)]
        internal bool HasAsset { get; set; }

        /// <summary>
        /// Gets a value indicating whether the data source item is an Xmla data source.
        /// </summary>
        [JsonIgnore]
        public bool IsXmla => !HasTabularData && !HasAsset;

        /// <summary>
        /// A dictionary of additional properties specific to the data source provider, such as the item's Table, Schema or Database.
        /// </summary>
        [JsonProperty(Order = 6)]
        public Dictionary<string, object> Properties { get; set; } = new Dictionary<string, object>();

        [JsonProperty(Order = 7)]
        internal Dictionary<string, object> Settings { get; set; }

        [JsonProperty(Order = 8)]
        internal Dictionary<string, object> Parameters { get; set; } = new Dictionary<string, object>();

        [JsonProperty(Order = 9)]
        internal DataSourceItem ResourceItem { get; set; }

        private List<IField> _fields = new List<IField>();
        [JsonIgnore]
        public List<IField> Fields
        {
            get => _fields;
            set
            {
                _fields = value;
                OnFieldsPropertyChanged(_fields);
            }
        }

        internal void SetFieldsWithoutNotification(List<IField> fields)
        {
            _fields = fields;
        }

        private DataSource _dataSource;
        /// <summary>
        /// The data source for the current DataSourceItem. This is set internally by a data source builder and is only used during the RdashDocumentValidator process.
        /// If this is null, then the DataSourceItem was manually added to the document and the DataSourceId property should be used to find the data source.
        /// </summary>
        [JsonIgnore]
        internal DataSource DataSource
        {
            get => _dataSource;
            set
            {
                _dataSource = value;
                DataSourceId = _dataSource?.Id;
            }
        }

        /// <summary>
        /// The data source for the ResourceItem. This is set internally by a data source builder and is only used during the RdashDocumentValidator process.
        /// If this is null, then the ResourceItem was manually added to the document and the ResourceItem.DataSourceId property should be used to find the data source.
        /// </summary>
        [JsonIgnore]
        internal DataSource ResourceItemDataSource { get; set; }

        /// <summary>
        /// This property is used to store the join tables for the current DataSourceItem. It is copied to the TabularDataDefinition during the RdashDocumentValidator process.
        /// </summary>
        [JsonIgnore]
        internal List<JoinTable> JoinTables { get; set; } = new List<JoinTable>();

        private void Initialize(DataSource dataSource, string title)
        {
            DataSource = CreateDataSourceInstance(dataSource);
            InitializeDataSource(DataSource, title);
            InitializeDataSourceItem(title);
        }

        protected virtual void InitializeDataSource(DataSource dataSource, string title)
        {
            DataSource = dataSource;
            DataSourceId = DataSource.Id;

            if (string.IsNullOrEmpty(DataSource.Title))
                DataSource.Title = title;
        }

        protected virtual DataSource CreateDataSourceInstance(DataSource dataSource)
        {
            return dataSource;
        }

        protected T Create<T>(DataSource dataSource) where T : DataSource, new()
        {
            if (dataSource is T specificDataSource)
                return specificDataSource;

            var newDataSource = new T
            {
                Id = dataSource.Id,
                Title = dataSource.Title,
                Subtitle = dataSource.Subtitle,
            };
            newDataSource.CopySettingsFrom(dataSource);
            return newDataSource;
        }

        protected virtual void InitializeDataSourceItem(string title)
        {
            Title = title;
        }

        protected virtual void OnFieldsPropertyChanged(List<IField> fields) { }

        /// <summary>
        /// Joins another data source item to this one, so a visualization created from this item can use the fields of both.
        /// </summary>
        /// <param name="alias">The alias of the joined table. The joined item's fields are added to this item's fields as <c>alias.fieldName</c>.</param>
        /// <param name="leftJoinFieldName">
        /// The field of this item to join on. <c>[name]</c> and <c>alias.[name]</c> are kept as written, whatever dots <c>name</c> has.
        /// An unbracketed name that starts with the alias of a table joined before, such as <c>alias.name</c>, is that table's field;
        /// any other unbracketed name is the whole name of a field of this item, so <c>X.name</c> becomes <c>[X.name]</c> when no table
        /// <c>X</c> was joined.
        /// </param>
        /// <param name="rightJoinFieldName">
        /// The field of the joined item to join on: <c>name</c>, <c>[name]</c>, <c>alias.name</c> or <c>alias.[name]</c>, all written
        /// <c>alias.[name]</c>. An unbracketed name that doesn't start with the alias is the field's whole name, whatever dots it has,
        /// and so is a bracketed one: <c>[alias.name]</c> becomes <c>alias.[alias.name]</c>.
        /// </param>
        /// <param name="dataSourceItem">The data source item to join.</param>
        /// <exception cref="ArgumentException">The right field name is <c>X.[name]</c> and <c>X</c> is not <paramref name="alias"/>.</exception>
        public void Join(string alias, string leftJoinFieldName, string rightJoinFieldName, DataSourceItem dataSourceItem)
        {
            Join(alias, new List<JoinCondition>
            {
                new JoinCondition(leftJoinFieldName, rightJoinFieldName)
            }, dataSourceItem);
        }

        /// <summary>
        /// Joins another data source item to this one on one or more conditions, so a visualization created from this item can use
        /// the fields of both.
        /// </summary>
        /// <param name="alias">The alias of the joined table. The joined item's fields are added to this item's fields as <c>alias.fieldName</c>.</param>
        /// <param name="joins">
        /// The fields to join on: the left field from this item, the right field from the joined item, written as described in
        /// <see cref="Join(string, string, string, DataSourceItem)"/>.
        /// </param>
        /// <param name="dataSourceItem">The data source item to join.</param>
        /// <exception cref="ArgumentException">A right field name is <c>X.[name]</c> and <c>X</c> is not <paramref name="alias"/>.</exception>
        public void Join(string alias, IEnumerable<JoinCondition> joins, DataSourceItem dataSourceItem)
        {
            // Format the conditions first, so a rejected join leaves both items unchanged.
            var additionalTable = new JoinTable(alias, dataSourceItem);
            foreach (var join in joins)
            {
                var formattedLeftFieldName = FormatLeftJoinFieldName(join.LeftFieldName);
                var formattedRightFieldName = FormatRightJoinFieldName(join.RightFieldName, alias);

                var joinCondition = new JoinCondition()
                {
                    LeftFieldName = formattedLeftFieldName,
                    RightFieldName = formattedRightFieldName,
                };
                additionalTable.JoinConditions.Add(joinCondition);
            }

            if (this is IProcessDataOnServer current)
                current.ProcessDataOnServer = false;

            if (dataSourceItem is IProcessDataOnServer dsi)
                dsi.ProcessDataOnServer = false;

            foreach (var field in dataSourceItem.Fields.Clone())
            {
                field.FieldName = $"{alias}.{field.FieldName}";
                field.TableAlias = alias;
                Fields.Add(field);
            }

            JoinTables.Add(additionalTable);
        }

        // "[name]" and "alias.[name]" are kept as written, whatever dots the name has, even when the alias isn't a table joined
        // here (a loaded dashboard's joins aren't in JoinTables). A name that starts with the alias of a table joined before
        // ("alias.name", the longest alias when several match) is that table's field; any other name is a field of this item.
        private string FormatLeftJoinFieldName(string fieldName)
        {
            if (IsBracketed(fieldName) || IsAliasQualified(fieldName))
                return fieldName;

            var joinTable = JoinTables
                .Where(table => fieldName.StartsWith($"{table.Alias}.", StringComparison.Ordinal))
                .OrderByDescending(table => table.Alias.Length)
                .FirstOrDefault();
            if (joinTable != null)
                return $"{joinTable.Alias}.[{fieldName.Substring(joinTable.Alias.Length + 1)}]";

            return $"[{fieldName}]";
        }

        // "alias.[name]": an alias without brackets, then the bracketed field name.
        private static bool IsAliasQualified(string fieldName)
        {
            var nameStart = fieldName.IndexOf(".[", StringComparison.Ordinal);
            return nameStart > 0 && fieldName.EndsWith("]", StringComparison.Ordinal) && fieldName.IndexOfAny(new[] { '[', ']' }, 0, nameStart) < 0;
        }

        // The right field always belongs to the joined table: "alias.[name]" is kept as written, "[name]" and "alias.name" become
        // "alias.[name]", and any other name is the field's whole name, whatever dots it has. "X.[name]" with another alias is
        // rejected, since it names a field of another table.
        private static string FormatRightJoinFieldName(string fieldName, string alias)
        {
            var prefix = $"{alias}.";
            if (fieldName.StartsWith($"{prefix}[", StringComparison.Ordinal) && fieldName.EndsWith("]", StringComparison.Ordinal))
                return fieldName;
            if (IsAliasQualified(fieldName))
                throw new ArgumentException($"Invalid right field name format: {fieldName}");
            if (IsBracketed(fieldName))
                return $"{prefix}{fieldName}";
            if (fieldName.StartsWith(prefix, StringComparison.Ordinal))
                return $"{prefix}[{fieldName.Substring(prefix.Length)}]";
            return $"{prefix}[{fieldName}]";
        }

        private static bool IsBracketed(string fieldName)
        {
            return fieldName.StartsWith("[", StringComparison.Ordinal) && fieldName.EndsWith("]", StringComparison.Ordinal);
        }

        protected void UpdateResourceItemDataSource(DataSource dataSource)
        {
            ResourceItemDataSource.Id = dataSource.Id;
            ResourceItemDataSource.Title = dataSource.Title ?? ResourceItem.Title;
            ResourceItemDataSource.Subtitle = dataSource.Subtitle ?? ResourceItem.Subtitle;
            ResourceItemDataSource.CopySettingsFrom(dataSource);
            ResourceItem.DataSourceId = ResourceItemDataSource.Id;
        }
    }
}
