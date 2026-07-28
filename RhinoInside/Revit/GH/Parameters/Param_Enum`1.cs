
using CreateRefPlane.Properties;
using Grasshopper;
using Grasshopper.GUI;
using Grasshopper.Kernel;
using Grasshopper.Kernel.Special;
using Grasshopper.Kernel.Types;
using RevitRebar;
using Rhino;
using RhinoInside.Revit.GH.Kernel.Attributes;
using RhinoInside.Revit.GH.Types;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Reflection;
using System.Windows.Forms;

#nullable disable
namespace RhinoInside.Revit.GH.Parameters;

public class Param_Enum<T> : GH_PersistentParam<T>, IGH_ObjectProxy where T : class, IGH_Goo, RevitRebar.IGH_Enumerate, new()
{
  private static readonly Guid GenericDataParamComponentGuid = new Guid("{8EC86459-BF01-4409-BAEE-174D0D2B13D0}");
  private static readonly Guid? componentGuid = typeof (T).GetCustomAttribute<ComponentGuidAttribute>()?.Value;
  private static readonly GH_Exposure exposure;

  protected Param_Enum(
    string name,
    string abbreviation,
    string description,
    string category,
    string subcategory)
    : base(name, abbreviation, description, category, subcategory)
  {
  }

  protected override Bitmap Icon
  {
    get
    {
      return (Bitmap) Resources.ResourceManager.GetObject(typeof (T).Name) ?? (Bitmap) Resources.ResourceManager.GetObject(typeof (T).Name + "_ValueList") ?? Instances.ComponentServer.EmitObjectIcon(Param_Enum<T>.GenericDataParamComponentGuid);
    }
  }

  public override Guid ComponentGuid
  {
    get
    {
      return Param_Enum<T>.componentGuid ?? throw new NotSupportedException($"{typeof (T)} has no {nameof (ComponentGuid)}, please use {typeof (ComponentGuidAttribute)}");
    }
  }

  public override GH_Exposure Exposure => Param_Enum<T>.exposure;

  public Param_Enum()
    : base(typeof (T).Name, typeof (T).Name, string.Empty, string.Empty, string.Empty)
  {
    ((IGH_ObjectProxy) this).Exposure = ((GH_DocumentObject) this).Exposure;
    NameAttribute customAttribute1 = typeof (T).GetCustomAttribute<NameAttribute>();
    if (customAttribute1 != null)
      ((GH_InstanceDescription) this).Name = customAttribute1.Name;
    NickNameAttribute customAttribute2 = typeof (T).GetCustomAttribute<NickNameAttribute>();
    if (customAttribute2 != null)
      ((GH_InstanceDescription) this).NickName = customAttribute2.NickName;
    DescriptionAttribute customAttribute3 = typeof (T).GetCustomAttribute<DescriptionAttribute>();
    if (customAttribute3 != null)
      ((GH_InstanceDescription) this).Description = customAttribute3.Description;
    CategoryAttribute customAttribute4 = typeof (T).GetCustomAttribute<CategoryAttribute>();
    if (customAttribute4 == null)
      return;
    ((GH_InstanceDescription) this).Category = customAttribute4.Category;
    ((GH_InstanceDescription) this).SubCategory = customAttribute4.SubCategory;
  }

  protected override void Menu_AppendPromptOne(ToolStripDropDown menu)
  {
  }

  protected override void Menu_AppendPromptMore(ToolStripDropDown menu)
  {
  }

  protected override GH_GetterResult Prompt_Plural(ref List<T> values) => (GH_GetterResult) 2;

  protected override GH_GetterResult Prompt_Singular(ref T value) => (GH_GetterResult) 2;

  public override void AppendAdditionalMenuItems(ToolStripDropDown menu)
  {
    if (((GH_Param<T>) this).Kind > 2 || ((GH_Param<T>) this).DataType == 3)
    {
      base.AppendAdditionalMenuItems(menu);
    }
    else
    {
      ((GH_Param<T>) this).Menu_AppendWireDisplay(menu);
      ((GH_Param<T>) this).Menu_AppendDisconnectWires(menu);
      ((GH_Param<T>) this).Menu_AppendPrincipalParameter(menu);
      ((GH_Param<T>) this).Menu_AppendReverseParameter(menu);
      ((GH_Param<T>) this).Menu_AppendFlattenParameter(menu);
      ((GH_Param<T>) this).Menu_AppendGraftParameter(menu);
      ((GH_Param<T>) this).Menu_AppendSimplifyParameter(menu);
      T obj1 = ((GH_Param<T>) this).InstantiateT();
      if (((GH_Param<T>) this).SourceCount == 0 && this.PersistentDataCount == 1)
      {
        T obj2 = this.PersistentData[true];
        if ((object) obj2 != null)
          obj1 = obj2.Duplicate() as T;
      }
      IEnumerable<T> values = GH_Enumerate.GetValues<T>();
      if (values != null)
      {
        if ((values is ICollection<T> objs ? (objs.Count < 7 ? 1 : 0) : 0) != 0 || ((GH_Param<T>) this).Optional && typeof (IGH_Flags).IsAssignableFrom(typeof (T)))
        {
          GH_DocumentObject.Menu_AppendSeparator((ToolStrip) menu);
          foreach (T obj3 in values)
          {
            if (!obj3.IsEmpty)
            {
              T obj4 = obj3.Duplicate() as T;
              if (obj1 is IGH_Flags ighFlags1 && obj4 is IGH_Flags ighFlags2)
                GH_DocumentObject.Menu_AppendItem((ToolStrip) menu, obj4.Text, new EventHandler(this.Menu_NamedValueClicked), ((GH_Param<T>) this).SourceCount == 0, !this.PersistentData.IsEmpty && ighFlags1.HasFlag(ighFlags2)).Tag = (object) obj4;
              else
                GH_DocumentObject.Menu_AppendItem((ToolStrip) menu, obj4.Text, new EventHandler(this.Menu_NamedValueClicked), ((GH_Param<T>) this).SourceCount == 0, !this.PersistentData.IsEmpty && obj4.Equals((object) obj1)).Tag = (object) obj4;
            }
          }
          GH_DocumentObject.Menu_AppendSeparator((ToolStrip) menu);
        }
        else
        {
          ListBox listBox = new ListBox();
          foreach (T obj5 in values)
          {
            if (!obj5.IsEmpty)
            {
              T obj6 = obj5.Duplicate() as T;
              int num = listBox.Items.Add((object) obj6);
              if (obj5.Equals((object) obj1))
                listBox.SelectedIndex = num;
            }
          }
          listBox.DisplayMember = "Text";
          listBox.BorderStyle = BorderStyle.FixedSingle;
          listBox.SelectedIndexChanged += new EventHandler(this.ListBox_SelectedIndexChanged);
          listBox.Width = (int) (200.0 * (double) GH_GraphicsUtil.UiScale);
          listBox.Height = (int) (100.0 * (double) GH_GraphicsUtil.UiScale);
          GH_DocumentObject.Menu_AppendCustomItem(menu, (Control) listBox);
        }
      }
      this.Menu_AppendDestroyPersistent(menu);
      this.Menu_AppendInternaliseData(menu);
      if (((GH_DocumentObject) this).Exposure != -1)
        this.Menu_AppendExtractParameter(menu);
      GH_DocumentObject.Menu_AppendItem((ToolStrip) menu, "Expose picker", new EventHandler(this.Menu_ExposePicker), ((GH_Param<T>) this).SourceCount == 0);
    }
  }

  private void ListBox_SelectedIndexChanged(object sender, EventArgs e)
  {
    if (!(sender is ListBox listBox))
      return;
    if (listBox.SelectedIndex != -1 && listBox.Items[listBox.SelectedIndex] is T obj)
    {
      this.RecordPersistentDataEvent($"Set: {obj}");
      this.PersistentData.Clear();
      this.PersistentData.Append(obj.Duplicate() as T);
      ((GH_DocumentObject) this).OnObjectChanged((GH_ObjectEventType) 10);
    }
    ((GH_DocumentObject) this).ExpireSolution(true);
  }

  private void Menu_NamedValueClicked(object sender, EventArgs e)
  {
    if (!(sender is ToolStripMenuItem toolStripMenuItem) || !(toolStripMenuItem.Tag is T tag))
      return;
    T obj;
    if (((GH_Param<T>) this).Optional && this.PersistentDataCount == 1)
    {
      obj = this.PersistentData[true];
      if ((object) obj != null && tag is IGH_Flags ighFlags1 && obj is IGH_Flags ighFlags2)
      {
        ighFlags2.SetFlag(ighFlags1, !ighFlags2.HasFlag(ighFlags1));
        goto label_5;
      }
    }
    obj = tag.Duplicate() as T;
label_5:
    this.RecordPersistentDataEvent($"Set: {tag}");
    this.PersistentData.Clear();
    this.PersistentData.Append(obj);
    ((GH_DocumentObject) this).OnObjectChanged((GH_ObjectEventType) 10);
    ((GH_DocumentObject) this).ExpireSolution(true);
  }

  protected virtual IGH_ActiveObject CreatePickerObject()
  {
    IGH_ActiveObject pickerObject1 = GH_Enumerate.CreatePickerObject<T>();
    if (pickerObject1 != null)
      return pickerObject1;
    GH_ValueList ghValueList = new GH_ValueList();
    ((GH_InstanceDescription) ghValueList).Name = typeof (T).GetTypeInfo().GetCustomAttribute(typeof (NameAttribute)) is NameAttribute customAttribute ? customAttribute.Name : typeof (T).Name;
    ((GH_InstanceDescription) ghValueList).NickName = string.Empty;
    ((GH_InstanceDescription) ghValueList).Category = string.Empty;
    ((GH_InstanceDescription) ghValueList).SubCategory = string.Empty;
    ((GH_InstanceDescription) ghValueList).Description = $"A {((GH_Param<T>) this).TypeName} picker";
    GH_ValueList pickerObject2 = ghValueList;
    pickerObject2.ListItems.Clear();
    foreach (T obj in GH_Enumerate.GetValues<T>())
    {
      if (!obj.IsEmpty)
      {
        switch (obj.ScriptVariable())
        {
          case Enum @enum:
            pickerObject2.ListItems.Add(new GH_ValueListItem(obj.Text, $"{Convert.ToInt32((object) @enum)}"));
            continue;
          case int num1:
            pickerObject2.ListItems.Add(new GH_ValueListItem(obj.Text, $"{num1}"));
            continue;
          case double num2:
            pickerObject2.ListItems.Add(new GH_ValueListItem(obj.Text, $"{num2}"));
            continue;
          case string str:
            pickerObject2.ListItems.Add(new GH_ValueListItem(obj.Text, $"\"{str}\""));
            continue;
          default:
            continue;
        }
      }
    }
    return (IGH_ActiveObject) pickerObject2;
  }

  protected void Menu_ExposePicker(object sender, EventArgs e)
  {
    if (!(sender is ToolStripMenuItem))
      return;
    IGH_ActiveObject pickerObject = this.CreatePickerObject();
    if (pickerObject == null)
      return;
    bool flag = string.IsNullOrEmpty(((IGH_InstanceDescription) pickerObject).NickName);
    if (!((IGH_Param) this).ConnectNewObject((IGH_DocumentObject) pickerObject))
      return;
    if (flag)
      ((IGH_InstanceDescription) pickerObject).NickName = string.Empty;
    ((IGH_DocumentObject) pickerObject).ExpireSolution(true);
  }

  string IGH_ObjectProxy.Location => ((object) this).GetType().Assembly.Location;

  Guid IGH_ObjectProxy.LibraryGuid => Guid.Empty;

  bool IGH_ObjectProxy.SDKCompliant
  {
    get => ((GH_ActiveObject) this).SDKCompliancy(RhinoApp.ExeVersion, RhinoApp.ExeServiceRelease);
  }

  bool IGH_ObjectProxy.Obsolete => ((GH_DocumentObject) this).Obsolete;

  System.Type IGH_ObjectProxy.Type => ((object) this).GetType();

  GH_ObjectType IGH_ObjectProxy.Kind => (GH_ObjectType) 1;

  Guid IGH_ObjectProxy.Guid => ((GH_DocumentObject) this).ComponentGuid;

  Bitmap IGH_ObjectProxy.Icon => ((GH_DocumentObject) this).Icon;

  IGH_InstanceDescription IGH_ObjectProxy.Desc => (IGH_InstanceDescription) this;

  GH_Exposure IGH_ObjectProxy.Exposure { get; set; } = Param_Enum<T>.exposure;

  protected virtual Grasshopper.Kernel.IGH_DocumentObject CreateInstance() => (Grasshopper.Kernel.IGH_DocumentObject) new Param_Enum<T>();

  Grasshopper.Kernel.IGH_DocumentObject IGH_ObjectProxy.CreateInstance() => this.CreateInstance();

  IGH_ObjectProxy IGH_ObjectProxy.DuplicateProxy()
  {
    return (IGH_ObjectProxy) ((object) this).MemberwiseClone();
  }

  static Param_Enum()
  {
    ExposureAttribute customAttribute = typeof (T).GetCustomAttribute<ExposureAttribute>();
    Param_Enum<T>.exposure = customAttribute != null ? customAttribute.Value : (GH_Exposure) (object) -1;
  }
}
