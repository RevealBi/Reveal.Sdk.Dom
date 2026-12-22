using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Reveal.Sdk.Dom.Core.Serialization;
using Reveal.Sdk.Dom.Core.Utilities;
using Reveal.Sdk.Dom.Data;
using Reveal.Sdk.Dom.Visualizations;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace Reveal.Sdk.Dom
{
    /// <summary>
    /// Compares dashboards.
    /// </summary>
    public static class RdashDocumentComparer
    {
        static readonly Regex _identifier = new Regex("^[A-Za-z_][A-Za-z0-9_]*$");

        // As the library writes and loads a document, but with a key such as $type in free-form content kept as content.
        static readonly JsonSerializerSettings _settings = new JsonSerializerSettings
        {
            NullValueHandling = NullValueHandling.Ignore,
            DateParseHandling = DateParseHandling.None,
            MetadataPropertyHandling = MetadataPropertyHandling.Ignore,
        };

        /// <summary>
        /// Tells whether two documents describe the same dashboard, for example a dashboard and the copy of it that Reveal
        /// saved. Neither document is changed.
        /// </summary>
        /// <remarks>
        /// <para>
        /// Reveal rewrites parts of a dashboard when it loads and saves it, even when nothing changed. These rewrites are
        /// ignored:
        /// <list type="bullet">
        /// <item><description>the format version of the document and of each visualization's data;</description></item>
        /// <item><description>an empty axis on a column of a visualization;</description></item>
        /// <item><description>the legend location or alignment of a chart, when one document doesn't set it and the other sets
        /// it to the default, <see cref="LegendLocation.Top"/> or <see cref="LegendAlignment.Left"/>;</description></item>
        /// <item><description>a setting that one document leaves out and the other sets to the value this library loads for
        /// it;</description></item>
        /// <item><description>the order of the properties in the JSON.</description></item>
        /// </list>
        /// </para>
        /// <para>
        /// Any other difference between the documents counts, including the order of visualizations, filters, fields and data
        /// sources.
        /// </para>
        /// <para>
        /// Loading a dashboard doesn't keep everything in its JSON, such as settings this library doesn't model, so a
        /// difference there isn't detected. Free-form values, such as those in a data source's <c>Properties</c>, are compared
        /// exactly, so the same value in another form, such as <c>1</c> and <c>1.0</c>, can count as different.
        /// </para>
        /// <para>
        /// Parts of a dashboard that this library keeps as JSON are compared as they are, so what Reveal rewrites there counts
        /// as a difference.
        /// </para>
        /// <para>
        /// For a document built in code, a data source that saving would leave out may not be compared.
        /// </para>
        /// </remarks>
        /// <param name="a">A dashboard.</param>
        /// <param name="b">The dashboard to compare it with.</param>
        /// <returns>True when both documents describe the same dashboard.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="a"/> or <paramref name="b"/> is null.</exception>
        public static bool AreEquivalent(RdashDocument a, RdashDocument b)
        {
            Normalize(a, b, out var left, out var right);
            return AreSame(left, right);
        }

        /// <summary>
        /// The JSON paths, such as <c>$.Widgets[0].Title</c>, where the two documents differ. Empty when they describe the same
        /// dashboard.
        /// </summary>
        internal static IReadOnlyList<string> FindDifferences(RdashDocument a, RdashDocument b)
        {
            Normalize(a, b, out var left, out var right);
            var differences = new List<string>();
            AddDifferences(left, right, "$", differences);
            return differences;
        }

        static void Normalize(RdashDocument a, RdashDocument b, out JObject left, out JObject right)
        {
            if (a == null)
                throw new ArgumentNullException(nameof(a));
            if (b == null)
                throw new ArgumentNullException(nameof(b));

            var serializer = JsonSerializer.Create(_settings);
            left = Normalize(a, serializer);
            right = Normalize(b, serializer);
        }

        static JObject Normalize(RdashDocument document, JsonSerializer serializer)
        {
            var copy = Copy(document, serializer);
            RdashDocumentNormalizer.Normalize(copy, serializer);
            var json = Write(copy, serializer);
            // Reveal JS 2.3.2 writes 9 and this library 8. Left out here and not changed in the copy, because the library
            // writes a document according to its format version.
            json.Remove(nameof(RdashDocument.FormatVersion));
            return json;
        }

        // A copy for the normalizer to change, with everything the document holds: written as it is, without validation.
        static RdashDocument Copy(RdashDocument document, JsonSerializer serializer)
        {
            var json = Write(document, serializer);
            AddItemDataSources(document, json, serializer);

            // The visualizations are read here, because the document's converter reads them with settings of its own.
            var visualizations = json["Widgets"] as JArray ?? new JArray();
            json.Remove("Widgets");
            var copy = json.ToObject<RdashDocument>(serializer);
            for (var i = 0; i < visualizations.Count; i++)
                copy.Visualizations.Add(CopyVisualization(document.Visualizations[i], visualizations[i], serializer));
            return copy;
        }

        // A visualization the library can't read stays as its JSON, so that all of it is compared.
        static IVisualization CopyVisualization(IVisualization visualization, JToken json, JsonSerializer serializer)
        {
            if (visualization is UnsupportedVisualization unsupported)
                return new UnsupportedVisualization((JObject)json, unsupported.Reason);

            try
            {
                return json.ToObject<IVisualization>(serializer);
            }
            catch (Exception e) when (json is JObject)
            {
                return new UnsupportedVisualization((JObject)json, e.Message);
            }
        }

        // As RdashSerializer.SerializeObject, but into JSON objects, which keep every value exactly as the document holds it.
        static JObject Write(RdashDocument document, JsonSerializer serializer)
        {
            var json = JObject.FromObject(document, serializer);
            if (document.FormatVersion >= 7)
                ModernDocumentWriter.Prepare(json, document);
            return json;
        }

        // Adds the data sources that a document built in code has only on its items, as saving does: the first one with each id.
        // One that differs from the document's own with the same id is always added, so that the difference counts.
        static void AddItemDataSources(RdashDocument document, JObject json, JsonSerializer serializer)
        {
            if (!(json[nameof(RdashDocument.DataSources)] is JArray dataSources))
                json[nameof(RdashDocument.DataSources)] = dataSources = new JArray();

            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var visualization in document.Visualizations)
            {
                var item = (visualization.DataDefinition as DataDefinitionBase)?.DataSourceItem;
                if (item?.DataSource == null)
                    continue;

                foreach (var dataSource in new[] { item.DataSource, item.ResourceItemDataSource })
                {
                    if (dataSource == null || !ids.Add(dataSource.Id))
                        continue;

                    var added = JObject.FromObject(dataSource, serializer);
                    if (!dataSources.Any(existing => AreSame(existing, added)))
                        dataSources.Add(added);
                }
            }
        }

        // Objects by property name in any order, arrays in order, and values by their JSON text.
        static void AddDifferences(JToken left, JToken right, string path, List<string> differences)
        {
            if (left is JObject leftObject && right is JObject rightObject)
            {
                var names = leftObject.Properties().Select(p => p.Name)
                    .Union(rightObject.Properties().Select(p => p.Name), StringComparer.Ordinal)
                    .OrderBy(name => name, StringComparer.Ordinal);
                foreach (var name in names)
                {
                    var leftProperty = leftObject.Property(name);
                    var rightProperty = rightObject.Property(name);
                    if (leftProperty == null || rightProperty == null)
                        differences.Add(PropertyPath(path, name));
                    else
                        AddDifferences(leftProperty.Value, rightProperty.Value, PropertyPath(path, name), differences);
                }
            }
            else if (left is JArray leftArray && right is JArray rightArray)
            {
                for (var i = 0; i < Math.Max(leftArray.Count, rightArray.Count); i++)
                {
                    if (i >= leftArray.Count || i >= rightArray.Count)
                        differences.Add($"{path}[{i}]");
                    else
                        AddDifferences(leftArray[i], rightArray[i], $"{path}[{i}]", differences);
                }
            }
            else if (!(left is JValue leftValue && right is JValue rightValue && AreWrittenTheSame(leftValue, rightValue)))
            {
                differences.Add(path);
            }
        }

        // The same comparison, stopping at the first difference.
        static bool AreSame(JToken left, JToken right)
        {
            if (left is JObject leftObject && right is JObject rightObject)
            {
                if (leftObject.Count != rightObject.Count)
                    return false;
                foreach (var leftProperty in leftObject.Properties())
                {
                    var rightProperty = rightObject.Property(leftProperty.Name);
                    if (rightProperty == null || !AreSame(leftProperty.Value, rightProperty.Value))
                        return false;
                }
                return true;
            }
            if (left is JArray leftArray && right is JArray rightArray)
            {
                if (leftArray.Count != rightArray.Count)
                    return false;
                for (var i = 0; i < leftArray.Count; i++)
                {
                    if (!AreSame(leftArray[i], rightArray[i]))
                        return false;
                }
                return true;
            }
            return left is JValue leftValue && right is JValue rightValue && AreWrittenTheSame(leftValue, rightValue);
        }

        // By their JSON text, so that a value set in code, such as a date, is the same as the text it's loaded as.
        static bool AreWrittenTheSame(JValue left, JValue right)
        {
            if (left.Value is string leftText && right.Value is string rightText)
                return string.Equals(leftText, rightText, StringComparison.Ordinal);
            if (left.Value is bool leftFlag && right.Value is bool rightFlag)
                return leftFlag == rightFlag;
            if (TryGetInteger(left.Value, out var leftNumber) && TryGetInteger(right.Value, out var rightNumber))
                return leftNumber == rightNumber;

            return string.Equals(left.ToString(Formatting.None), right.ToString(Formatting.None), StringComparison.Ordinal);
        }

        static bool TryGetInteger(object value, out long number)
        {
            switch (value)
            {
                case int i:
                    number = i;
                    return true;
                case long l:
                    number = l;
                    return true;
                default:
                    number = 0;
                    return false;
            }
        }

        static string PropertyPath(string path, string name)
        {
            if (_identifier.IsMatch(name))
                return path + "." + name;

            return path + "['" + name.Replace("\\", "\\\\").Replace("'", "\\'") + "']";
        }
    }
}
