using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Reveal.Sdk.Dom.Core.Constants;
using Reveal.Sdk.Dom.Visualizations;
using System;

namespace Reveal.Sdk.Dom.Core.Serialization.Converters
{
    internal class DataFieldConverter : TypeMapConverter<IDataField>
    {
        public DataFieldConverter()
        {
            TypeMap = new System.Collections.Generic.Dictionary<string, Type>()
            {
                { SchemaTypeNames.SummarizationDateFieldType, typeof(DateDataField) },
                { SchemaTypeNames.SummarizationRegularFieldType, typeof(TextDataField) },
                { SchemaTypeNames.SummarizationValueFieldType, typeof(NumberDataField) }
            };
            // Reveal skips a summarization field of a type it doesn't know, and loads the widget without it.
            SkipUnknownTypes = true;
        }

        public override IDataField ReadJson(JsonReader reader, Type objectType, IDataField existingValue, bool hasExistingValue, JsonSerializer serializer)
        {
            if (objectType != typeof(NumberDataField))
                return base.ReadJson(reader, objectType, existingValue, hasExistingValue, serializer);

            // Reveal reads a measure's field as a value field whatever its type, so it is never skipped,
            // and saves it with the value field's type.
            var field = new NumberDataField();
            serializer.Populate(JObject.Load(reader).CreateReader(), field);
            field.SchemaTypeName = SchemaTypeNames.SummarizationValueFieldType;
            return field;
        }
    }
}
