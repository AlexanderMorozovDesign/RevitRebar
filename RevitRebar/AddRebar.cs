// Add Rebar (Free Form) component.
//
// Reconstructed from the original compiled plugin (built against Revit 2025 + Rhino 8 +
// Rhino.Inside.Revit 1.34), including the static constructor that defines the component
// inputs/outputs, and adapted to compile against Revit 2026 + Rhino 8 + the installed
// Rhino.Inside.Revit (R8 layout).
//
// Deliberate changes vs. the original assembly:
//  * Rebar.CreateFreeForm: the (doc, type, host, curves, out RebarFreeFormValidationResult)
//    overload is [Obsolete] in Revit 2026 - migrated to the RebarStyle overload, which
//    returns a RebarFreeFormCreationResult (IDisposable) exposing .Error and .Rebar.
//  * errRef propagates by ref through Reuse/Create/Reconstruct (the original passed it
//    by value, silently losing the validation result - almost certainly an oversight).
//  * TryGetDocumentOrCurrent: the installed Rhino.Inside.Revit passes the document
//    through an out parameter (it was ref in 1.34).
//  * Constructor guards against Revit.ActiveDBDocument == null (the original would
//    throw from FilteredElementCollector when no document is open).
//  * GetCurveLoops() may return null ("Curve input is null" branch) - the original
//    dereferenced that null; TrySolveInstance now checks it.

using System;
using System.Collections.Generic;
using System.Linq;

using Grasshopper.Kernel;
using Grasshopper.Kernel.Parameters;
using Grasshopper.Kernel.Types;

using Rhino.Geometry;

using RhinoInside.Revit.Convert.Geometry;
using RhinoInside.Revit.External.DB.Extensions;
using RhinoInside.Revit.GH.Components;

using ARDB = Autodesk.Revit.DB;
using ARDBS = Autodesk.Revit.DB.Structure;

#nullable disable
namespace RevitRebar;

public class AddRebar : ElementTrackerComponent
{
  protected ARDBS.RebarBarType barType;
  private const string _rebar_ = "Rebar";

  // Recovered from the original assembly's <PrivateImplementationDetails> blob:
  // { -1002052, -1002051, -1002050, -1001203 }.
  private static readonly ARDB.BuiltInParameter[] ExcludeUniqueProperties = new ARDB.BuiltInParameter[]
  {
    ARDB.BuiltInParameter.ELEM_FAMILY_AND_TYPE_PARAM,
    ARDB.BuiltInParameter.ELEM_FAMILY_PARAM,
    ARDB.BuiltInParameter.ELEM_TYPE_PARAM,
    ARDB.BuiltInParameter.ALL_MODEL_MARK,
  };

  public override Guid ComponentGuid => new Guid("B8474DEB-10C8-42B2-A05F-0F8D465AD107");

  public override GH_Exposure Exposure => GH_Exposure.primary;

  protected override string IconTag => "R";

  public AddRebar()
    : base("Add Rebar (Free Form)", "Rebar", "Given a Host element, curves and Rebar Type creates Rebar to the active Revit document", "RevitRebar", "Rebar")
  {
    Utils.DebugLog.Write("AddRebar ctor: start");
    try
    {
      ARDB.Document activeDBDocument = RhinoInside.Revit.Revit.ActiveDBDocument;
      if (activeDBDocument != null)
      {
        this.barType = new ARDB.FilteredElementCollector(activeDBDocument)
          .OfClass(typeof(ARDBS.RebarBarType))
          .Cast<ARDBS.RebarBarType>()
          .FirstOrDefault();

        if (this.barType != null && this.Params.Input.Count > 2
            && this.Inputs[2].Param is RhinoInside.Revit.GH.Parameters.ElementType elementType
            && elementType.PersistentDataCount == 0)
        {
          elementType.PersistentData.Clear();
          elementType.PersistentData.Append(new RhinoInside.Revit.GH.Types.ElementType((ARDB.ElementType) this.barType));
        }
      }
      Utils.DebugLog.Write("AddRebar ctor: done");
    }
    catch (Exception ex)
    {
      Utils.DebugLog.Write("AddRebar ctor: EXCEPTION " + ex);
      throw;
    }
  }

  protected override ParamDefinition[] Inputs => AddRebar.inputs;

  protected override ParamDefinition[] Outputs => AddRebar.outputs;

  private static readonly ParamDefinition[] inputs;

  private static readonly ParamDefinition[] outputs;

  static AddRebar()
  {
    // Built inside the static constructor (not field initializers) so that any
    // failure can be logged: a throwing field initializer would surface only as a
    // silent TypeInitializationException and Grasshopper would skip the component.
    try
    {
      Utils.DebugLog.Write("AddRebar .cctor: start");
      inputs = new ParamDefinition[]
      {
        new ParamDefinition(new Param_GenericObject
        {
          Name = "Host",
          NickName = "H",
          Description = "Host element",
          Access = GH_ParamAccess.item,
        }),
        new ParamDefinition(new Param_Curve
        {
          Name = "Curve",
          NickName = "C",
          Description = "Rebar Axis Line",
          Access = GH_ParamAccess.item,
        }),
        new ParamDefinition(CreateTypeInput()),
      };
      outputs = new ParamDefinition[]
      {
        new ParamDefinition(new RhinoInside.Revit.GH.Parameters.Element
        {
          Name = "Rebar",
          NickName = "R",
          Description = "Output Rebar",
        }),
      };
      Utils.DebugLog.Write("AddRebar .cctor: done");
    }
    catch (Exception ex)
    {
      Utils.DebugLog.Write("AddRebar .cctor: EXCEPTION " + ex);
      throw;
    }
  }

  private static RhinoInside.Revit.GH.Parameters.ElementType CreateTypeInput()
  {
    return new RhinoInside.Revit.GH.Parameters.ElementType
    {
      Name = "Type",
      NickName = "T",
      Description = "Type of Rebar to be created",
      Access = GH_ParamAccess.item,
      Optional = true,
      SelectedBuiltInCategory = ARDB.BuiltInCategory.OST_Rebar,
    };
  }

  protected override void TrySolveInstance(IGH_DataAccess DA)
  {
    RhinoInside.Revit.GH.Types.Document doc;
    if (!RhinoInside.Revit.GH.Parameters.Document.TryGetDocumentOrCurrent(this, DA, "Document", out doc) || !doc.IsValid)
      return;

    this.ReconstructElement<ARDBS.Rebar>(doc.Value, _rebar_, rebarCreate =>
    {
      ARDB.FamilyInstance host;
      if (!this.Params.TryGetData(DA, "Host", out host, x => x.IsValidObject))
        return null;

      ARDBS.RebarBarType rebarType = this.GetRebarType(DA);
      if (rebarType == null)
      {
        this.AddRuntimeMessage(GH_RuntimeMessageLevel.Error, "Invalid or missing Rebar Type.");
        return null;
      }

      List<ARDB.CurveLoop> curveLoops = this.GetCurveLoops(DA);
      if (curveLoops == null || curveLoops.Count == 0)
      {
        this.AddRuntimeMessage(GH_RuntimeMessageLevel.Error, "Failed to build valid CurveLoops for rebar.");
        return null;
      }

      ARDBS.RebarFreeFormValidationResult errRef = ARDBS.RebarFreeFormValidationResult.Success;
      try
      {
        rebarCreate = this.Reconstruct(rebarCreate, doc.Value, rebarType, host, curveLoops, ref errRef);
        if (errRef != ARDBS.RebarFreeFormValidationResult.Success)
          this.AddRuntimeMessage(GH_RuntimeMessageLevel.Warning, $"FreeForm rebar created with warnings: {errRef}");
      }
      catch (Exception ex)
      {
        this.AddRuntimeMessage(GH_RuntimeMessageLevel.Error, $"FreeForm rebar creation failed: {ex.Message}");
      }

      DA.SetData(_rebar_, rebarCreate);
      return rebarCreate;
    });
  }

  private List<ARDB.CurveLoop> GetCurveLoops(IGH_DataAccess DA)
  {
    List<ARDB.CurveLoop> curveLoops = new List<ARDB.CurveLoop>();

    Curve curve;
    if (this.Params.TryGetData(DA, "Curve", out curve))
    {
      if (curve == null)
      {
        this.AddRuntimeMessage(GH_RuntimeMessageLevel.Error, "Curve input is null.");
        return null;
      }

      if (curve is ArcCurve arcCurve && arcCurve.IsCircle())
      {
        Circle circle;
        if (arcCurve.TryGetCircle(out circle))
        {
          ARDB.CurveLoop circleLoop = new ARDB.CurveLoop();
          circleLoop.Append(circle.ToNurbsCurve().ToCurve());
          curveLoops.Add(circleLoop);
          return curveLoops;
        }
        // Degenerate arc-circle: fall through to the remaining input kinds below.
      }
      else if (curve is PolylineCurve polylineCurve)
      {
        Polyline polyline;
        if (polylineCurve.TryGetPolyline(out polyline))
        {
          ARDB.CurveLoop polyLoop = new ARDB.CurveLoop();
          for (int index = 0; index < polyline.Count - 1; ++index)
            polyLoop.Append(new Line(polyline[index], polyline[index + 1]).ToNurbsCurve().ToCurve());
          curveLoops.Add(polyLoop);
        }
        return curveLoops;
      }
      else if (curve is NurbsCurve nurbsCurve)
      {
        // NOTE: faithful to the original assembly - the loop is built but never added
        // to curveLoops, so a bare NurbsCurve input yields an empty result and
        // TrySolveInstance reports "Failed to build valid CurveLoops for rebar.".
        ARDB.CurveLoop nurbsLoop = new ARDB.CurveLoop();
        nurbsLoop.Append(nurbsCurve.ToCurve());
        return curveLoops;
      }
      else
      {
        ARDB.CurveLoop genericLoop = new ARDB.CurveLoop();
        genericLoop.Append(curve.ToCurve());
        curveLoops.Add(genericLoop);
        return curveLoops;
      }
    }

    ARDB.CurveLoop curveLoopInput;
    if (this.Params.TryGetData(DA, "Curve", out curveLoopInput))
    {
      if (curveLoopInput != null)
        curveLoops.Add(curveLoopInput);
      else
        this.AddRuntimeMessage(GH_RuntimeMessageLevel.Error, "CurveLoop input is null.");
      return curveLoops;
    }

    ARDB.Curve revitCurve;
    if (this.Params.TryGetData(DA, "Curve", out revitCurve))
    {
      if (revitCurve != null)
      {
        ARDB.CurveLoop revitLoop = new ARDB.CurveLoop();
        revitLoop.Append(revitCurve);
        curveLoops.Add(revitLoop);
      }
      else
        this.AddRuntimeMessage(GH_RuntimeMessageLevel.Error, "Revit Curve input is null.");
      return curveLoops;
    }

    IEnumerable<object> objects;
    if (this.Params.TryGetData(DA, "Curve", out objects))
    {
      foreach (object curveInput in objects)
      {
        try
        {
          curveLoops.AddRange(this.BuildCurveLoops(curveInput));
        }
        catch
        {
          this.AddRuntimeMessage(GH_RuntimeMessageLevel.Warning, "Unsupported item type in collection: " + curveInput?.GetType().Name);
        }
      }
      return curveLoops;
    }

    this.AddRuntimeMessage(GH_RuntimeMessageLevel.Error, "Curve input must be a CurveLoop, Revit Curve, Rhino Curve, or collection of these.");
    return curveLoops;
  }

  private ARDBS.RebarBarType GetRebarType(IGH_DataAccess DA)
  {
    ARDBS.RebarBarType rebarType;
    if (this.Params.TryGetData(DA, "Type", out rebarType))
      return rebarType;

    if (this.Inputs[2].Param is RhinoInside.Revit.GH.Parameters.ElementType elementType
        && elementType.PersistentDataCount > 0
        && elementType.PersistentData.get_Branch(0)[0] is GH_ObjectWrapper wrapper
        && wrapper.Value is ARDBS.RebarBarType persistentType)
      return persistentType;

    return null;
  }

  private List<ARDB.CurveLoop> BuildCurveLoops(object curveInput)
  {
    List<ARDB.CurveLoop> curveLoopList = new List<ARDB.CurveLoop>();
    switch (curveInput)
    {
      case null:
        return curveLoopList;
      case ARDB.CurveLoop curveLoop:
        curveLoopList.Add(curveLoop);
        break;
      case ARDB.Curve revitCurve:
        ARDB.CurveLoop revitLoop = new ARDB.CurveLoop();
        revitLoop.Append(revitCurve);
        curveLoopList.Add(revitLoop);
        break;
      case Curve rhinoCurve:
        ARDB.CurveLoop rhinoLoop = new ARDB.CurveLoop();
        rhinoLoop.Append(rhinoCurve.ToCurve());
        curveLoopList.Add(rhinoLoop);
        break;
      case IEnumerable<object> objects:
        foreach (object current in objects)
          curveLoopList.AddRange(this.BuildCurveLoops(current));
        break;
      default:
        throw new ArgumentException("Unsupported curve input type: " + curveInput.GetType().FullName);
    }
    return curveLoopList;
  }

  private bool Reuse(
    ARDBS.Rebar rebarCreate,
    ARDBS.RebarBarType rebarType,
    ARDB.FamilyInstance host,
    ARDB.Document doc,
    ref ARDBS.RebarFreeFormValidationResult errRef,
    List<ARDB.CurveLoop> loops)
  {
    if (rebarCreate == null)
      return false;
    bool pinned = rebarCreate.Pinned;
    rebarCreate.Pinned = false;
    if (rebarType.Id != rebarCreate.GetTypeId())
      rebarCreate.ChangeTypeId(rebarType.Id);
    if (rebarCreate.IsRebarFreeForm())
      errRef = rebarCreate.GetFreeFormAccessor().SetCurves(loops);
    rebarCreate.Pinned = pinned;
    rebarCreate.Document.Regenerate();
    return true;
  }

  // Revit 2026: Rebar.CreateFreeForm(doc, barType, host, curves, out RebarFreeFormValidationResult)
  // is marked [Obsolete]. Migrated to the RebarStyle overload, which returns a
  // RebarFreeFormCreationResult (IDisposable) exposing .Error and .Rebar instead of an out-param.
  private ARDBS.Rebar Create(
    ARDB.Document doc,
    ARDBS.RebarBarType rebarType,
    ARDB.FamilyInstance host,
    List<ARDB.CurveLoop> loops,
    ref ARDBS.RebarFreeFormValidationResult errRef)
  {
    try
    {
      using (ARDBS.RebarFreeFormCreationResult result = ARDBS.Rebar.CreateFreeForm(doc, rebarType, host, loops, ARDBS.RebarStyle.Standard))
      {
        errRef = result.Error;
        if (errRef == ARDBS.RebarFreeFormValidationResult.Success)
          return result.Rebar;
        this.AddRuntimeMessage(GH_RuntimeMessageLevel.Error, $"Rebar Not Created:{errRef}");
        return null;
      }
    }
    catch (Exception ex)
    {
      this.AddRuntimeMessage(GH_RuntimeMessageLevel.Error, $"Rebar creation threw an exception: {ex.Message}");
      return null;
    }
  }

  private ARDBS.Rebar Reconstruct(
    ARDBS.Rebar rebarCreate,
    ARDB.Document doc,
    ARDBS.RebarBarType rebarType,
    ARDB.FamilyInstance host,
    List<ARDB.CurveLoop> loops,
    ref ARDBS.RebarFreeFormValidationResult errRef)
  {
    if (!this.Reuse(rebarCreate, rebarType, host, doc, ref errRef, loops))
    {
      try
      {
        rebarCreate = rebarCreate.ReplaceElement(this.Create(doc, rebarType, host, loops, ref errRef), AddRebar.ExcludeUniqueProperties);
        rebarCreate?.Document.Regenerate();
        return rebarCreate;
      }
      catch (Exception)
      {
        this.AddRuntimeMessage(GH_RuntimeMessageLevel.Error, $"FreeForm rebar created with warnings: {errRef}");
        return null;
      }
    }

    if (host.Id != rebarCreate.GetHostId())
    {
      try
      {
        rebarCreate = rebarCreate.ReplaceElement(this.Create(doc, rebarType, host, loops, ref errRef), AddRebar.ExcludeUniqueProperties);
        rebarCreate.Document.Regenerate();
      }
      catch (Exception)
      {
        this.AddRuntimeMessage(GH_RuntimeMessageLevel.Error, $"{errRef}");
      }
    }
    return rebarCreate;
  }
}
