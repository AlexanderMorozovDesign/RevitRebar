using Grasshopper.Kernel;
using System;
using System.Drawing;

#nullable disable
namespace RevitRebar;

public class RevitRebarInfo : GH_AssemblyInfo
{
  public override string Name => "RevitRebar";

  public override Bitmap Icon => (Bitmap) null;

  public override string Description => "Grasshopper components for creating Revit rebar via Rhino.Inside.Revit";

  public override Guid Id => new Guid("3C8F629D-C047-45EA-BC9B-C2FA405081A2");

  public override string AuthorName => "AlexM";

  public override string AuthorContact => "";

  public override string AssemblyVersion
  {
    get => ((object) this).GetType().Assembly.GetName().Version.ToString();
  }
}
