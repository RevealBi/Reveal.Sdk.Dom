using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using Reveal.Sdk.Dom.Visualizations;
using System;

namespace Reveal.Sdk.Dom.Core.Serialization.Converters
{
    // Reads a SortingType the way Reveal does: only the exact names, anything else (null, numbers, other casing) as None.
    internal class SortingTypeConverter : StringEnumConverter
    {
        public override object ReadJson(JsonReader reader, Type objectType, object existingValue, JsonSerializer serializer)
        {
            var value = reader.Value as string;
            reader.Skip();
            switch (value)
            {
                case "Asc":
                    return SortingType.Asc;
                case "Desc":
                    return SortingType.Desc;
                default:
                    return SortingType.None;
            }
        }
    }
}
