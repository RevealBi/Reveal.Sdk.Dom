using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using System;

namespace Reveal.Sdk.Dom.Core.Serialization.Converters
{
    // Reads a ThemeName the way Reveal does: a name it doesn't know (such as an editor display name like "Coral Reef") as Mountain, the default theme.
    internal class ThemeConverter : StringEnumConverter
    {
        public override object ReadJson(JsonReader reader, Type objectType, object existingValue, JsonSerializer serializer)
        {
            try
            {
                return base.ReadJson(reader, objectType, existingValue, serializer);
            }
            catch (JsonSerializationException)
            {
                return Theme.Mountain;
            }
        }
    }
}
