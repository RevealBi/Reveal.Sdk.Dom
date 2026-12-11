using Newtonsoft.Json;
using Reveal.Sdk.Dom.Core.Extensions;

namespace Reveal.Sdk.Dom.Data
{
    public class OracleDataSourceItem : ProcedureDataSourceItem, IProcessDataOnServer
    {
        public OracleDataSourceItem(string title, DataSource dataSource) :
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
            return Create<OracleDataSource>(dataSource);
        }
    }
}
