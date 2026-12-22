using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Newtonsoft.Json.Serialization;
using Reveal.Sdk.Dom.Visualizations;
using Reveal.Sdk.Dom.Visualizations.Settings;
using Reveal.Sdk.Dom.Visualizations.VisualizationSpecs;
using System.Collections;
using System.Collections.Generic;

namespace Reveal.Sdk.Dom.Core.Utilities
{
    /// <summary>
    /// Undoes what Reveal rewrites in a dashboard that didn't change, so that <see cref="RdashDocumentComparer"/> can compare
    /// the rest exactly. It changes the document it's given. It works on the typed model and not on JSON property names,
    /// because free-form content, such as a data source's Properties, can have the same names.
    /// </summary>
    internal static class RdashDocumentNormalizer
    {
        internal static void Normalize(RdashDocument document, JsonSerializer serializer)
        {
            foreach (var item in GetWrittenObjects(document, serializer.ContractResolver))
            {
                switch (item)
                {
                    case HierarchyVisualizationDataSpec spec:
                        SetDataSpecFormatVersion(spec);
                        break;
                    case ColumnBase column:
                        RemoveEmptyAxis(column, serializer);
                        break;
                    case ChartVisualizationSettings chart:
                        SetLegendDefaults(chart);
                        break;
                    case PieChartVisualizationSettingsBase pie:
                        SetLegendDefaults(pie);
                        break;
                }
            }
        }

        // Reveal JS 2.3.2 writes 2 where this library writes 1. Format 0 stays, because it gives dates another meaning.
        static void SetDataSpecFormatVersion(HierarchyVisualizationDataSpec spec)
        {
            if (spec.FormatVersion != 0)
                spec.FormatVersion = 1;
        }

        // Reveal JS 2.3.2 writes an empty axis on every column; this library writes none.
        static void RemoveEmptyAxis(ColumnBase column, JsonSerializer serializer)
        {
            if (column.Axis != null && !JObject.FromObject(column.Axis, serializer).HasValues)
                column.Axis = null;
        }

        // Reveal JS 2.3.2 always writes the legend's location and alignment; this library writes them only when they're set.
        static void SetLegendDefaults(ChartVisualizationSettings settings)
        {
            settings.LegendLocation = settings.LegendLocation ?? LegendLocation.Top;
            settings.LegendAlignment = settings.LegendAlignment ?? LegendAlignment.Left;
        }

        static void SetLegendDefaults(PieChartVisualizationSettingsBase settings)
        {
            settings.LegendLocation = settings.LegendLocation ?? LegendLocation.Top;
            settings.LegendAlignment = settings.LegendAlignment ?? LegendAlignment.Left;
        }

        // The typed objects the serializer writes, from the document down. Free-form content isn't entered, and neither is what
        // a converter writes, such as a visualization the library can't read.
        static IEnumerable<object> GetWrittenObjects(RdashDocument document, IContractResolver contracts)
        {
            var pending = new Stack<WrittenValue>();
            pending.Push(new WrittenValue(document, null, null, null));
            while (pending.Count > 0)
            {
                var written = pending.Pop();
                var contract = contracts.ResolveContract(written.Value.GetType());
                // The converter the serializer writes the value with.
                var converter = written.Property?.Converter ?? written.ContainerProperty?.ItemConverter
                    ?? written.Container?.ItemConverter ?? contract.Converter;
                if (converter != null && converter.CanWrite)
                    continue;

                switch (contract)
                {
                    case JsonObjectContract objectContract:
                        yield return written.Value;
                        foreach (var property in objectContract.Properties)
                        {
                            if (property.Ignored || !property.Readable ||
                                (property.ShouldSerialize != null && !property.ShouldSerialize(written.Value)) ||
                                (property.GetIsSpecified != null && !property.GetIsSpecified(written.Value)))
                                continue;

                            var value = property.ValueProvider.GetValue(written.Value);
                            if (value != null)
                                pending.Push(new WrittenValue(value, property, objectContract, written.Property));
                        }
                        break;
                    case JsonArrayContract arrayContract:
                        foreach (var element in (IEnumerable)written.Value)
                        {
                            if (element != null)
                                pending.Push(new WrittenValue(element, null, arrayContract, written.Property));
                        }
                        break;
                }
            }
        }

        // A value, and the property and container it's in, which can set its converter.
        struct WrittenValue
        {
            internal WrittenValue(object value, JsonProperty property, JsonContainerContract container, JsonProperty containerProperty)
            {
                Value = value;
                Property = property;
                Container = container;
                ContainerProperty = containerProperty;
            }

            internal object Value { get; }
            internal JsonProperty Property { get; }
            internal JsonContainerContract Container { get; }
            internal JsonProperty ContainerProperty { get; }
        }
    }
}
