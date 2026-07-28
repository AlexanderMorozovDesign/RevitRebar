
#nullable disable
namespace Grasshopper.Kernel;

internal static class IGH_DocumentObjectExtension
{
  public static IGH_DocumentObject GetTopLevelObject(this IGH_DocumentObject docObject)
  {
    IGH_DocumentObject topLevelObject = docObject.Attributes.GetTopLevel.DocObject;
    for (GH_Document ghDocument = topLevelObject.OnPingDocument(); ghDocument.Owner != null; ghDocument = ghDocument.Owner.OwnerDocument())
      topLevelObject = (IGH_DocumentObject) (ghDocument.Owner as IGH_ActiveObject);
    return topLevelObject;
  }
}
