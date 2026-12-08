using Newtonsoft.Json;
using Reveal.Sdk.Dom.Core.Constants;
using Reveal.Sdk.Dom.Core.Utilities;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using Newtonsoft.Json.Linq;

namespace Reveal.Sdk.Dom.Core.Serialization
{
    internal static class RdashSerializer
    {
        const string _rdashJsonFileName = "Dashboard.json";

        internal static RdashDocument Load(string filePath)
        {            
            using (var stream = File.OpenRead(filePath))
            {
                return Load(stream);
            }
        }

        internal static RdashDocument Load(Stream stream)
        {
            return Deserialize(stream);
        }

        static RdashDocument Deserialize(Stream stream)
        {
            string json = DeserializeToJson(stream);
            return Deserialize(json);
        }

        static string DeserializeToJson(Stream stream)
        {
            string json = string.Empty;

            using (var zipArchive = new ZipArchive(stream, ZipArchiveMode.Read))
            {
                var jsonEntry = zipArchive.Entries.FirstOrDefault(e => e.Name == _rdashJsonFileName);
                if (jsonEntry == null)
                    throw new InvalidDataException($"{_rdashJsonFileName} not found in the zip file");

                using (var jsonStream = jsonEntry.Open())
                {
                    using (var reader = new StreamReader(jsonStream)) //todo: revist this and simplify
                    {
                        var memoryStream = new MemoryStream();
                        jsonStream.CopyTo(memoryStream);
                        json = Encoding.UTF8.GetString(memoryStream.ToArray());
                    }
                }
            }

            return json;
        }

        internal static RdashDocument Deserialize(string json)
        {
            // Editors may save Dashboard.json with a UTF-8 byte-order mark, which the JSON reader rejects.
            if (json != null && json.StartsWith("\uFEFF", System.StringComparison.Ordinal))
                json = json.Substring(1);

            // Loading must not reinterpret date-looking string values as timestamps either.
            var document = JsonConvert.DeserializeObject<RdashDocument>(json, new JsonSerializerSettings
            {
                DateParseHandling = DateParseHandling.None
            });
            LoadedDataSourceTypes.Apply(document);
            return document;
        }

        internal static string SerializeDocument(RdashDocument document)
        {
            RdashDocumentValidator.Validate(document);
            return SerializeObject(document);
        }

        internal static string SerializeObject(object @object)
        {
            var json = JsonConvert.SerializeObject(@object, Formatting.Indented, new JsonSerializerSettings()
            {
                NullValueHandling = NullValueHandling.Ignore,
            });
            if (@object is RdashDocument document && document.FormatVersion >= 7)
            {
                // The projection must not reinterpret date-looking string values as timestamps.
                using (var reader = new JsonTextReader(new StringReader(json)) { DateParseHandling = DateParseHandling.None })
                {
                    var wireDocument = JObject.Load(reader);
                    ModernDocumentWriter.Prepare(wireDocument, document);
                    return wireDocument.ToString(Formatting.Indented);
                }
            }
            return json;
        }

        internal static void Save(RdashDocument dashboard, string filePath)
        {
            dashboard.SavedWith = GlobalConstants.RdashDocument.SavedWith;

            // Serialize (and validate) before opening the file, so a document that fails validation leaves an existing file intact.
            var json = dashboard.ToJsonString();

            using (var fileStream = new FileStream(filePath, FileMode.Create, FileAccess.Write))
            {
                using (var zipArchive = new ZipArchive(fileStream, ZipArchiveMode.Create))
                {
                    var dashboardEntry = zipArchive.CreateEntry(_rdashJsonFileName);
                    using (var streamWriter = new StreamWriter(dashboardEntry.Open()))
                    {
                        streamWriter.Write(json);
                    }
                }
            }
        }
    }
}
