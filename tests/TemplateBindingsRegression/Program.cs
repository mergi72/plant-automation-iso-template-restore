using System.Xml.Linq;
using Autodesk.AutoCAD.Geometry;
using PlantAutomation.IsoTemplateRestore;

if (args.Length != 1)
    throw new ArgumentException("Supply an empty scratch directory.");
var directory = Directory.CreateDirectory(args[0]);
var drawing = Path.Combine(directory.FullName, "iso.dwt");
var config = BlockConfig.PathFor(drawing);
File.WriteAllText(config, """
    <IsoBlocks additionalDnMinimumLengthMm="640">
      <CustomGraphics name="PA_ISO_CUSTOM_GRAPHICS" entityCount="10" />
      <Block name="Title">
        <Attributes>
          <Attribute tag="PAGE" source="SHEET.PAGE" />
          <Attribute tag="DOCUMENT_ID" source="EXCEL.Title.DOCUMENT_ID" replaceField="true" />
        </Attributes>
      </Block>
      <Block name="Pipe"><Attributes><Attribute tag="SIZE" source="MAINPIPE.TRUBKA" /></Attributes></Block>
    </IsoBlocks>
    """);
var origin = new Point3d(0, 0, 0);
BlockConfig.ReplaceFromDrawing(drawing, [new BlockSpec("Title", origin, 0, [new AttributeSpec("PAGE", "", null)])]);
var partial = XDocument.Load(config);
if (partial.Descendants("Attribute").Count() != 1)
    throw new InvalidOperationException("The saved layout must reflect the current references.");
BlockConfig.ReplaceFromDrawing(drawing, []);
BlockConfig.ReplaceFromDrawing(drawing,
[
    new BlockSpec("title", new Point3d(42, 17, 0), 0,
    [
        new AttributeSpec("page", "", null),
        new AttributeSpec("document_id", "new snapshot value", null, "current field"),
    ]),
    new BlockSpec("Pipe", origin, 0, [new AttributeSpec("SIZE", "user text", null)]),
]);
var blocks = BlockConfig.Load(drawing);
var title = blocks.Single(block => block.Name == "title");
var id = title.Attributes!.Single(attribute => attribute.Tag == "document_id");
var page = title.Attributes!.Single(attribute => attribute.Tag == "page");
var pipe = blocks.Single(block => block.Name == "Pipe").Attributes!.Single();
if (page.Source != "SHEET.PAGE" || id.Source != "EXCEL.Title.DOCUMENT_ID" || id.ReplaceField != true ||
    id.Value != "new snapshot value" || id.FieldCode != "current field" || title.Position.X != 42 ||
    pipe.Source != "MAINPIPE.TRUBKA" || pipe.Value != "user text" ||
    BlockConfig.LoadGraphicsCount(drawing) != 10 ||
    (string?)XDocument.Load(config).Root!.Attribute("additionalDnMinimumLengthMm") != "640")
    throw new InvalidOperationException("Saving after a rebuild lost bindings or changed captured geometry and text.");
Console.WriteLine("PASS: missing blocks and attributes can return with bindings intact after repeated saves.");
