
using GH_IO;
using GH_IO.Serialization;
using Grasshopper.GUI;
using Grasshopper.GUI.Canvas;
using Grasshopper.Kernel.Data;
using Grasshopper.Kernel.Parameters;
using Grasshopper.Kernel.Types;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;

#nullable enable
namespace Grasshopper.Kernel;

internal static class IGH_ParamExtension
{
  public static void AddVolatileDataTree<T1, T2>(
    this 
    #nullable disable
    IGH_Param param,
    IGH_Structure structure,
    Converter<T1, T2> converter)
    where T1 : IGH_Goo
    where T2 : IGH_Goo
  {
    for (int index = 0; index < structure.PathCount; ++index)
    {
      GH_Path ghPath = structure[index];
      IEnumerable<T2> objs = structure[ghPath].As<T1>().Select<T1, T2>((Func<T1, T2>) (x => (object) x != null ? converter(x) : default (T2)));
      param.AddVolatileDataList(ghPath, (IEnumerable) objs);
    }
  }

  public static bool ConnectNewObject(this IGH_Param param, IGH_DocumentObject obj)
  {
    if (obj == null || param.Kind == null)
      return false;
    GH_Document ghDocument = ((IGH_DocumentObject) param).OnPingDocument();
    if (ghDocument == null)
      return false;
    obj.CreateAttributes();
    if (CentralSettings.CanvasFullNames)
    {
      List<IGH_Attributes> ighAttributesList = new List<IGH_Attributes>();
      obj.Attributes.AppendToAttributeTree(ighAttributesList);
      foreach (IGH_Attributes ighAttributes in ighAttributesList)
        ((IGH_InstanceDescription) ighAttributes.DocObject).NickName = ((IGH_InstanceDescription) ighAttributes.DocObject).Name;
    }
    ((IGH_InstanceDescription) obj).NewInstanceGuid();
    obj.Attributes.Pivot = new PointF();
    obj.Attributes.PerformLayout();
    float num = param.Kind == 2 ? (float) (-((double) obj.Attributes.Bounds.X + (double) obj.Attributes.Bounds.Width) - 94.0) : (float) (-(double) obj.Attributes.Bounds.X + 100.0);
    switch (obj)
    {
      case IGH_Param _:
        IGH_Attributes attributes1 = obj.Attributes;
        PointF pivot1 = ((IGH_DocumentObject) param).Attributes.Pivot;
        double x1 = (double) pivot1.X + (double) num;
        pivot1 = ((IGH_DocumentObject) param).Attributes.Pivot;
        double y1 = (double) pivot1.Y - (double) obj.Attributes.Bounds.Height / 2.0;
        PointF pointF1 = new PointF((float) x1, (float) y1);
        attributes1.Pivot = pointF1;
        break;
      case IGH_Component _:
        IGH_Attributes attributes2 = obj.Attributes;
        PointF pivot2 = ((IGH_DocumentObject) param).Attributes.Pivot;
        double x2 = (double) pivot2.X + (double) num;
        pivot2 = ((IGH_DocumentObject) param).Attributes.Pivot;
        double y2 = (double) pivot2.Y;
        PointF pointF2 = new PointF((float) x2, (float) y2);
        attributes2.Pivot = pointF2;
        break;
    }
    obj.Attributes.ExpireLayout();
    ghDocument.AddObject(obj, false, int.MaxValue);
    ghDocument.UndoUtil.RecordAddObjectEvent("Add " + ((IGH_InstanceDescription) obj).Name, obj);
    if (param.Kind == 2)
    {
      switch (obj)
      {
        case IGH_Param ighParam1:
          param.AddSource(ighParam1);
          break;
        case IGH_Component ighComponent1:
          System.Type type1 = param.Type;
          using (List<IGH_Param>.Enumerator enumerator = ighComponent1.Params.Output.GetEnumerator())
          {
            while (enumerator.MoveNext())
            {
              IGH_Param current = enumerator.Current;
              if (current.GetType() == param.GetType() || current.Type.IsAssignableFrom(type1))
              {
                param.AddSource(current);
                break;
              }
            }
            break;
          }
      }
    }
    else
    {
      switch (obj)
      {
        case IGH_Param ighParam2:
          ighParam2.AddSource(param);
          break;
        case IGH_Component ighComponent2:
          System.Type type2 = param.Type;
          using (List<IGH_Param>.Enumerator enumerator = ighComponent2.Params.Input.GetEnumerator())
          {
            while (enumerator.MoveNext())
            {
              IGH_Param current = enumerator.Current;
              if (current.GetType() == param.GetType() || current.Type.IsAssignableFrom(type2))
              {
                current.AddSource(param);
                break;
              }
            }
            break;
          }
      }
    }
    return true;
  }

  public static void Menu_AppendConnect(
    this IGH_Param param,
    ToolStripDropDown menu,
    EventHandler eventHandler)
  {
    if (param.Kind != 1 && param.Kind != 3 || param.Recipients.Count != 0)
      return;
    Guid guid1 = new Guid("1FA46AFC-7B70-D4EB-C77A-D6DF5E36BA5C");
    List<IGH_Component> source1 = new List<IGH_Component>();
    System.Type type = param.Type;
    foreach (IGH_ObjectProxy objectProxy in (IEnumerable<IGH_ObjectProxy>) Instances.ComponentServer.ObjectProxies)
    {
      if (!objectProxy.Obsolete && objectProxy.SDKCompliant && objectProxy.Kind == 1 && (objectProxy.Exposure == 2 || objectProxy.Exposure == 4) && !(objectProxy.LibraryGuid != guid1))
      {
        if (typeof (IGH_Component).IsAssignableFrom(objectProxy.Type))
        {
          try
          {
            if (objectProxy.CreateInstance() is IGH_Component instance)
            {
              foreach (IGH_Param ighParam in instance.Params.Input)
              {
                if (!(ighParam.Type == typeof (IGH_Goo)) && !(ighParam.Type == typeof (IGH_GeometricGoo)) && (ighParam.GetType() == param.GetType() || ighParam.Type.IsAssignableFrom(type)))
                {
                  source1.Add(instance);
                  break;
                }
              }
            }
          }
          catch
          {
          }
        }
      }
    }
    ToolStripMenuItem toolStripMenuItem = GH_DocumentObject.Menu_AppendItem((ToolStrip) menu, "Connect");
    Guid guid2 = new Guid("{59E0B89A-E487-49f8-BAB8-B5BAB16BE14C}");
    GH_DocumentObject.Menu_AppendItem((ToolStrip) toolStripMenuItem.DropDown, "Panel", eventHandler, (Image) Instances.ComponentServer.EmitObjectIcon(guid2)).Tag = (object) guid2;
    Guid guid3 = new Guid("{AFB12752-3ACB-4ACF-8102-16982A69CDAE}");
    GH_DocumentObject.Menu_AppendItem((ToolStrip) toolStripMenuItem.DropDown, "Value Picker", eventHandler, (Image) Instances.ComponentServer.EmitObjectIcon(guid3)).Tag = (object) guid3;
    if (source1.Count <= 0)
      return;
    GH_DocumentObject.Menu_AppendSeparator((ToolStrip) toolStripMenuItem.DropDown);
    int num1 = Math.Max(Math.Min(CentralSettings.CanvasMaxSearchResults, 30), 3);
    int num2 = 0;
    foreach (IEnumerable<IGH_Component> source2 in (IEnumerable<IGrouping<GH_Exposure, IGH_Component>>) source1.GroupBy<IGH_Component, GH_Exposure>((Func<IGH_Component, GH_Exposure>) (x => ((IGH_DocumentObject) x).Exposure)).OrderBy<IGrouping<GH_Exposure, IGH_Component>, GH_Exposure>((Func<IGrouping<GH_Exposure, IGH_Component>, GH_Exposure>) (x => x.Key)))
    {
      foreach (IGH_Component ighComponent in (IEnumerable<IGH_Component>) source2.OrderBy<IGH_Component, string>((Func<IGH_Component, string>) (x => ((IGH_InstanceDescription) x).Category)).OrderBy<IGH_Component, string>((Func<IGH_Component, string>) (x => ((IGH_InstanceDescription) x).SubCategory)).OrderBy<IGH_Component, string>((Func<IGH_Component, string>) (x => ((IGH_InstanceDescription) x).Name)))
      {
        GH_DocumentObject.Menu_AppendItem((ToolStrip) toolStripMenuItem.DropDown, ((IGH_InstanceDescription) ighComponent).Name, eventHandler, (Image) ((IGH_DocumentObject) ighComponent).Icon_24x24).Tag = (object) ((IGH_DocumentObject) ighComponent).ComponentGuid;
        if (num2 >= num1)
          break;
      }
      if (num2 >= num1)
        break;
    }
  }

  public static void Menu_AppendConnect(this IGH_Param param, ToolStripDropDown menu)
  {
    EventHandler eventHandler = (EventHandler) ((sender, e) =>
    {
      if (!(sender is ToolStripMenuItem toolStripMenuItem2) || !(toolStripMenuItem2.Tag is Guid tag2))
        return;
      IGH_DocumentObject ighDocumentObject = Instances.ComponentServer.EmitObject(tag2);
      if (ighDocumentObject == null || !param.ConnectNewObject(ighDocumentObject))
        return;
      ighDocumentObject.ExpireSolution(true);
    });
    param.Menu_AppendConnect(menu, eventHandler);
  }

  public static void Menu_AppendConvert(this IGH_Param param, ToolStripDropDown menu)
  {
    if (!(param is IGH_ConvertibleParam convertibleParam))
      return;
    EventHandler eventHandler = (EventHandler) ((sender, e) =>
    {
      if (!(sender is ToolStripMenuItem toolStripMenuItem2) || !(toolStripMenuItem2.Tag is Guid tag2))
        return;
      IGH_DocumentObject ighDocumentObject = Instances.ComponentServer.EmitObject(tag2);
      if (ighDocumentObject == null || !param.ConnectNewObject(ighDocumentObject))
        return;
      ighDocumentObject.ExpireSolution(true);
    });
    if (param.Kind != 1 && param.Kind != 3 || param.Recipients.Count != 0)
      return;
    IEnumerable<IGH_ObjectProxy> source = convertibleParam.ConvertsTo.Distinct<string>().Select<string, IGH_ObjectProxy>((Func<string, IGH_ObjectProxy>) (x => Instances.ComponentServer.FindObjectByName(x, false, false))).OfType<IGH_ObjectProxy>().Where<IGH_ObjectProxy>((Func<IGH_ObjectProxy, bool>) (x => x.SDKCompliant && !x.Obsolete && x.Exposure != -1 && typeof (IGH_Param).IsAssignableFrom(x.Type)));
    if (!source.Any<IGH_ObjectProxy>())
      return;
    ToolStripMenuItem toolStripMenuItem3 = GH_DocumentObject.Menu_AppendItem((ToolStrip) menu, "Convert");
    foreach (IGH_ObjectProxy ighObjectProxy in (IEnumerable<IGH_ObjectProxy>) source.OrderBy<IGH_ObjectProxy, string>((Func<IGH_ObjectProxy, string>) (x => x.Desc.Category)).ThenBy<IGH_ObjectProxy, string>((Func<IGH_ObjectProxy, string>) (x => x.Desc.SubCategory)).ThenBy<IGH_ObjectProxy, string>((Func<IGH_ObjectProxy, string>) (x => x.Desc.Name)))
      GH_DocumentObject.Menu_AppendItem((ToolStrip) toolStripMenuItem3.DropDown, ighObjectProxy.Desc.Name, eventHandler, (Image) ighObjectProxy.Icon).Tag = (object) ighObjectProxy.Guid;
  }

  internal static IGH_Param CreateTwin(this IGH_Param param)
  {
    IGH_Attributes attributes = ((IGH_DocumentObject) param).Attributes;
    try
    {
      if (((IGH_DocumentObject) param).Attributes == null)
        ((IGH_DocumentObject) param).Attributes = (IGH_Attributes) (ValueType) new IGH_ParamExtension.NullAttributes();
      IGH_Param duplicate = GH_ComponentParamServer.CreateDuplicate(param);
      ((IGH_InstanceDescription) duplicate).NewInstanceGuid();
      if (((IGH_ActiveObject) duplicate).MutableNickName && CentralSettings.CanvasFullNames)
        ((IGH_InstanceDescription) duplicate).NickName = ((IGH_InstanceDescription) duplicate).Name;
      if (param is Param_Number paramNumber1 && duplicate is Param_Number paramNumber2)
      {
        paramNumber2.AngleParameter = paramNumber1.AngleParameter;
        paramNumber2.UseDegrees = paramNumber1.UseDegrees;
      }
      return duplicate;
    }
    finally
    {
      ((IGH_DocumentObject) param).Attributes = attributes;
    }
  }

  internal static IGH_Param CreateSurrogate(this IGH_Param param, System.Type type)
  {
    IGH_Attributes attributes = ((IGH_DocumentObject) param).Attributes;
    try
    {
      if (((IGH_DocumentObject) param).Attributes == null)
        ((IGH_DocumentObject) param).Attributes = (IGH_Attributes) (ValueType) new IGH_ParamExtension.NullAttributes();
      GH_LooseChunk ghLooseChunk = new GH_LooseChunk(nameof (param));
      if (!((GH_ISerializable) param).Write((GH_IWriter) ghLooseChunk))
        return (IGH_Param) null;
      IGH_Param instance = Activator.CreateInstance(type) as IGH_Param;
      if (!((GH_ISerializable) instance).Read((GH_IReader) ghLooseChunk))
        return (IGH_Param) null;
      if (((IGH_ActiveObject) instance).MutableNickName && CentralSettings.CanvasFullNames)
        ((IGH_InstanceDescription) instance).NickName = ((IGH_InstanceDescription) instance).Name;
      return instance;
    }
    finally
    {
      ((IGH_DocumentObject) param).Attributes = attributes;
    }
  }

  internal static void CopyFrom(this IGH_Param target, IGH_Param source)
  {
    ((IGH_InstanceDescription) target).Name = ((IGH_InstanceDescription) source).Name;
    ((IGH_InstanceDescription) target).NickName = CentralSettings.CanvasFullNames ? ((IGH_InstanceDescription) source).Name : ((IGH_InstanceDescription) source).NickName;
    ((IGH_InstanceDescription) target).Description = ((IGH_InstanceDescription) source).Description;
    ((IGH_InstanceDescription) target).Category = ((IGH_InstanceDescription) source).Category;
    ((IGH_InstanceDescription) target).SubCategory = ((IGH_InstanceDescription) source).SubCategory;
    target.Access = source.Access;
    target.Optional = source.Optional;
  }

  [StructLayout(LayoutKind.Sequential, Size = 1)]
  private struct NullAttributes : 
    IGH_Attributes,
    GH_ISerializable,
    IGH_ResponsiveObject,
    IGH_TooltipAwareObject
  {
    public PointF Pivot
    {
      get => PointF.Empty;
      set => throw new NotImplementedException();
    }

    public RectangleF Bounds
    {
      get => RectangleF.Empty;
      set => throw new NotImplementedException();
    }

    public bool AllowMessageBalloon => false;

    public bool HasInputGrip => false;

    public bool HasOutputGrip => false;

    public PointF InputGrip => PointF.Empty;

    public PointF OutputGrip => PointF.Empty;

    public IGH_DocumentObject DocObject => (IGH_DocumentObject) null;

    public IGH_Attributes Parent
    {
      get => (IGH_Attributes) null;
      set => throw new NotImplementedException();
    }

    public bool IsTopLevel => false;

    public IGH_Attributes GetTopLevel => (IGH_Attributes) null;

    public string PathName => string.Empty;

    public Guid InstanceGuid => Guid.Empty;

    public bool Selected
    {
      get => false;
      set => throw new NotImplementedException();
    }

    public bool TooltipEnabled => false;

    public void AppendToAttributeTree(List<IGH_Attributes> attributes)
    {
    }

    public void ExpireLayout()
    {
    }

    public bool InvalidateCanvas(GH_Canvas canvas, GH_CanvasMouseEvent e) => false;

    public bool IsMenuRegion(PointF point) => false;

    public bool IsPickRegion(PointF point) => false;

    public bool IsPickRegion(RectangleF box, GH_PickBox method) => false;

    public bool IsTooltipRegion(PointF canvasPoint) => false;

    public void NewInstanceGuid() => throw new NotImplementedException();

    public void NewInstanceGuid(Guid newID) => throw new NotImplementedException();

    public void PerformLayout() => throw new NotImplementedException();

    public void RenderToCanvas(GH_Canvas canvas, GH_CanvasChannel channel)
    {
    }

    public GH_ObjectResponse RespondToKeyDown(GH_Canvas sender, KeyEventArgs e)
    {
      return (GH_ObjectResponse) 0;
    }

    public GH_ObjectResponse RespondToKeyUp(GH_Canvas sender, KeyEventArgs e)
    {
      return (GH_ObjectResponse) 0;
    }

    public GH_ObjectResponse RespondToMouseDoubleClick(GH_Canvas sender, GH_CanvasMouseEvent e)
    {
      return (GH_ObjectResponse) 0;
    }

    public GH_ObjectResponse RespondToMouseDown(GH_Canvas sender, GH_CanvasMouseEvent e)
    {
      return (GH_ObjectResponse) 0;
    }

    public GH_ObjectResponse RespondToMouseMove(GH_Canvas sender, GH_CanvasMouseEvent e)
    {
      return (GH_ObjectResponse) 0;
    }

    public GH_ObjectResponse RespondToMouseUp(GH_Canvas sender, GH_CanvasMouseEvent e)
    {
      return (GH_ObjectResponse) 0;
    }

    public void SetupTooltip(PointF canvasPoint, GH_TooltipDisplayEventArgs e)
    {
    }

    public bool Read(GH_IReader reader) => true;

    public bool Write(GH_IWriter writer) => true;
  }
}
