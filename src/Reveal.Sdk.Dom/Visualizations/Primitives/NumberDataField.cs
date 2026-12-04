using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using Reveal.Sdk.Dom.Core.Constants;
using Reveal.Sdk.Dom.Filters;

namespace Reveal.Sdk.Dom.Visualizations
{
    public sealed class NumberDataField : DataField
    {
        internal NumberDataField() : this(string.Empty) { }
        public NumberDataField(string fieldName) : base(fieldName)
        {
            SchemaTypeName = SchemaTypeNames.SummarizationValueFieldType;
            FieldLabel = fieldName;
        }

        private string _fieldLabel;
        public string FieldLabel
        {
            get => _fieldLabel;
            set
            {
                _fieldLabel = value;
                UserCaption = value;
            }
        }

        /// <summary>
        /// The UserCaption is used to display a custom label in the UI. 
        /// However, the FieldLabel is also used to display a custom label in the UI and is generated from the data provides if it exists.
        /// To simplify the API, we are using the FieldLabel as the primary label and hiding UserCaption from the public API
        /// </summary>
        [JsonProperty]
        internal string UserCaption { get; set; }

        [JsonProperty]
        public bool IsHidden { get; set; }

        [JsonConverter(typeof(StringEnumConverter))]
        public AggregationType AggregationType { get; set; } = AggregationType.Sum;

        [JsonConverter(typeof(StringEnumConverter))]
        public SortingType Sorting { get; set; } = SortingType.None;
        
        public bool IsCalculated { get; set; }
        
        public string Expression { get; set; }

        public NumberFormatting Formatting { get; set; } = new NumberFormatting();
        
        public ConditionalFormatting ConditionalFormatting { get; set; }

        /// <summary>
        /// Gets or sets the filter on the value's aggregated result: it keeps the categories whose aggregated value matches the rule,
        /// such as the top 3 categories by this value (<see cref="NumberRuleType.TopItems"/> with a <see cref="NumberFilter.Value"/> of 3).
        /// The rule is applied only when the filter's <see cref="FilterBase.FilterType"/> is <see cref="FilterType.FilterByRule"/>.
        /// To filter the source rows before they are aggregated, use <see cref="IVisualizationExtensions.AddDataFilter{T, TFilter}"/> or the data source item field's <see cref="FieldBase{TFilter}.DataFilter"/> instead.
        /// </summary>
        [JsonProperty]
        public NumberFilter Filter { get; set; }
    }
}
