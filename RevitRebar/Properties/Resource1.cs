
using System.CodeDom.Compiler;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.Resources;
using System.Runtime.CompilerServices;

#nullable disable
namespace RevitRebar.Properties;

[GeneratedCode("System.Resources.Tools.StronglyTypedResourceBuilder", "17.0.0.0")]
[DebuggerNonUserCode]
[CompilerGenerated]
internal class Resource1
{
  private static ResourceManager resourceMan;
  private static CultureInfo resourceCulture;

  internal Resource1()
  {
  }

  [EditorBrowsable(EditorBrowsableState.Advanced)]
  internal static ResourceManager ResourceManager
  {
    get
    {
      if (Resource1.resourceMan == null)
        Resource1.resourceMan = new ResourceManager("RevitRebar.Properties.Resource1", typeof (Resource1).Assembly);
      return Resource1.resourceMan;
    }
  }

  [EditorBrowsable(EditorBrowsableState.Advanced)]
  internal static CultureInfo Culture
  {
    get => Resource1.resourceCulture;
    set => Resource1.resourceCulture = value;
  }

  internal static Bitmap RevitRebar
  {
    get
    {
      return (Bitmap) Resource1.ResourceManager.GetObject(nameof (RevitRebar), Resource1.resourceCulture);
    }
  }
}
