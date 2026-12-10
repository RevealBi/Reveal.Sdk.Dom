using Newtonsoft.Json;
using Reveal.Sdk.Dom.Core.Extensions;

namespace Reveal.Sdk.Dom.Data
{
    public class MySqlDataSourceItem : ProcedureDataSourceItem, IProcessDataOnServer
    {
        public MySqlDataSourceItem(string title, string table, MySqlDataSource dataSource) :
            this(title, dataSource)
        {
            Table = table;
        }

        public MySqlDataSourceItem(string title, MySqlDataSource dataSource) :
            base(title, dataSource)
        {
            ProcessDataOnServer = true;
        }

        public MySqlDataSourceItem(string title, DataSource dataSource) :
            base(title, dataSource)
        {
            ProcessDataOnServer = true;
        }

        [JsonIgnore]
        public bool ProcessDataOnServer
        {
            get => Properties.GetValue<bool>("ServerAggregation");
            set => Properties.SetItem("ServerAggregation", value);
        }

        protected override DataSource CreateDataSourceInstance(DataSource dataSource)
        {
            return Create<MySqlDataSource>(dataSource);
        }
    }
}
