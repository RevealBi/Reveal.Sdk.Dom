using Newtonsoft.Json;
using System.Collections.Generic;

namespace Reveal.Sdk.Dom.Visualizations
{
    public sealed class ConditionalFormatting : ConditionalFormattingBase<ConditionalFormattingBand>
    {
        [JsonProperty]
        public Bound Minimum { get; internal set; } = new Bound() { ValueType = BoundValueType.LowestValue };

        [JsonProperty]
        public Bound Maximum { get; internal set; } = new Bound() { ValueType = BoundValueType.HighestValue };

        // The rules the Reveal editor writes instead of bands. Not modeled yet: kept as written.
        [JsonProperty]
        internal string RuleInputType { get; set; }

        [JsonProperty]
        internal string FormattingStyle { get; set; }

        [JsonProperty]
        internal List<Dictionary<string, object>> Definitions { get; set; }

        // Reveal reads the bands instead of the rules when both are written.
        internal override bool WritesBands => Definitions == null;
    }
}
