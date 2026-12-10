using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;

namespace Reveal.Sdk.Dom.Core.Serialization.Converters
{
    internal class TypeMapConverter<T> : CustomJsonConverter<T>
        where T : class
    {
        protected Dictionary<string, Type> TypeMap { get; set; }
        protected string Selector { get; private set; }

        /// <summary>
        /// Reads a value without a type, or of a type missing from <see cref="TypeMap"/>, as <c>null</c> instead of failing.
        /// </summary>
        protected bool SkipUnknownTypes { get; set; }

        public TypeMapConverter() : this("_type") { }

        public TypeMapConverter(string selector)
        {
            Selector = selector;
        }

        public override T ReadJson(JsonReader reader, Type objectType, T existingValue, bool hasExistingValue, JsonSerializer serializer)
        {
            JObject jObject = JObject.Load(reader);
            string key = jObject[Selector]?.Value<string>() ?? string.Empty;

            if (string.IsNullOrEmpty(key))
                return SkipUnknownTypes ? null : (T)Activator.CreateInstance(typeof(T), true);

            if (TypeMap.TryGetValue(jObject[Selector].Value<string>(), out Type target))
            {
                T item = (T)Activator.CreateInstance(target, true);
                serializer.Populate(jObject.CreateReader(), item);
                return item;
            }

            if (SkipUnknownTypes)
                return null;

            throw new JsonException($"{GetType().Name}: Type not supported {key}");
        }
    }
}
