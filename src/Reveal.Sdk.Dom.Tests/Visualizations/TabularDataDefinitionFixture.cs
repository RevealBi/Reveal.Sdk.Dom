using Newtonsoft.Json.Linq;
using Reveal.Sdk.Dom.Data;
using Reveal.Sdk.Dom.Visualizations;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace Reveal.Sdk.Dom.Tests.Visualizations
{
    public class TabularDataDefinitionFixture
    {
        [Fact]
        public void LoadFromJson_DropsFieldIsHidden_OnFieldsAndTransposedFields()
        {
            // Arrange: IsHidden set on the fields of both lists
            var source = new DataSourceItemFactory().Create(DataSourceType.REST, "", "")
                .SetFields(new List<IField> { new TextField("City"), new NumberField("Sales") });
            var document = new RdashDocument();
            document.Visualizations.Add(new GridVisualization(source).SetColumns("City", "Sales"));
            var json = JObject.Parse(document.ToJsonString());
            var dataSpec = json["Widgets"][0]["DataSpec"];
            dataSpec["TransposedFields"] = dataSpec["Fields"].DeepClone();
            foreach (var field in dataSpec["Fields"].Concat(dataSpec["TransposedFields"]))
            {
                field["IsHidden"] = true;
            }

            // Act
            var saved = JObject.Parse(RdashDocument.LoadFromJson(json.ToString()).ToJsonString());

            // Assert: the DOM drops a field's IsHidden from both lists on purpose, even though Reveal hides a row of a
            // transposed grid whose Fields[].IsHidden is true (see the comment on TabularDataDefinition.Fields)
            var savedDataSpec = saved["Widgets"][0]["DataSpec"];
            Assert.Equal(2, savedDataSpec["Fields"].Count());
            Assert.Equal(2, savedDataSpec["TransposedFields"].Count());
            Assert.All(savedDataSpec["Fields"], field => Assert.Null(field["IsHidden"]));
            Assert.All(savedDataSpec["TransposedFields"], field => Assert.Null(field["IsHidden"]));
        }
    }
}
