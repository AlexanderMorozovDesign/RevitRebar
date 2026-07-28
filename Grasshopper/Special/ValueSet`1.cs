
using GH_IO.Serialization;
using Grasshopper.GUI;
using Grasshopper.GUI.Base;
using Grasshopper.GUI.Canvas;
using Grasshopper.GUI.HTML;
using Grasshopper.Kernel;
using Grasshopper.Kernel.Attributes;
using Grasshopper.Kernel.Data;
using Grasshopper.Kernel.Types;
using RevitRebar;
using Rhino;
using Rhino.Geometry;
using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;

#nullable enable
namespace Grasshopper.Special;

[EditorBrowsable(EditorBrowsableState.Never)]
public abstract class ValueSet<T> : 
  GH_PersistentParam<
  #nullable disable
  T>,
  IGH_InitCodeAware,
  IGH_StateAwareObject,
  IGH_PreviewObject
  where T : class, IGH_Goo
{
  private static readonly Bitmap _Icon = ValueSet<T>.BuildIcon();
  private const ValueSet<T>.DataCulling DefaultCulling = ValueSet<T>.DataCulling.Nulls;
  private ValueSet<T>.DataCulling culling = ValueSet<T>.DataCulling.Nulls;
  private static readonly Dictionary<System.Type, Bitmap> TypeIcons = new Dictionary<System.Type, Bitmap>();
  public List<ValueSet<T>.ListItem> ListItems = new List<ValueSet<T>.ListItem>();

  protected override Bitmap Icon => ValueSet<T>._Icon;

  private static Bitmap BuildIcon()
  {
    Bitmap bitmap = new Bitmap(24, 24);
    using (Graphics graphics = Graphics.FromImage((Image) bitmap))
    {
      RectangleF bounds = new RectangleF(0.0f, 0.0f, 24f, 24f);
      bounds.Inflate(-0.5f, -0.5f);
      using (GH_Capsule capsule = GH_Capsule.CreateCapsule(bounds, (GH_Palette) 6))
      {
        capsule.Render(graphics, false, false, false);
        ValueSet<T>.ResizableAttributes.RenderCheckMark(graphics, bounds, Color.Black);
      }
    }
    return bitmap;
  }

  void IGH_InitCodeAware.SetInitCode(string code) => this.SearchPattern = code;

  protected ValueSet(
    string name,
    string nickname,
    string description,
    string category,
    string subcategory)
    : base(name, nickname, description, category, subcategory)
  {
    ((GH_Param<T>) this).Optional = true;
  }

  public ValueSet<T>.DataCulling Culling
  {
    get => this.culling & this.CullingMask;
    set => this.culling = value;
  }

  public virtual ValueSet<T>.DataCulling CullingMask
  {
    get
    {
      return ValueSet<>.DataCulling.Nulls | ValueSet<>.DataCulling.Invalids | ValueSet<>.DataCulling.Duplicates | ValueSet<>.DataCulling.Empty;
    }
  }

  protected virtual Bitmap GetItemIcon(T value, Size size)
  {
    System.Type type = value.GetType();
    Bitmap itemIcon;
    if (ValueSet<T>.TypeIcons.TryGetValue(type, out itemIcon))
      return itemIcon;
    Bitmap bitmap = (Bitmap) null;
    if (value is IGH_ItemDescription ghItemDescription)
      bitmap = ghItemDescription.GetTypeIcon(size);
    if (bitmap == null)
    {
      string typeName = value.TypeName;
      Assembly assembly = type.Assembly;
      bitmap = Instances.ComponentServer.ObjectProxies.Where<IGH_ObjectProxy>((Func<IGH_ObjectProxy, bool>) (x => x.Kind == 1 && typeof (IGH_Param).IsAssignableFrom(x.Type) && object.Equals((object) x.Type?.Assembly, (object) assembly) && string.Equals(x.Desc.Name, typeName, StringComparison.OrdinalIgnoreCase))).OrderBy<IGH_ObjectProxy, bool>((Func<IGH_ObjectProxy, bool>) (x => !x.SDKCompliant)).ThenBy<IGH_ObjectProxy, bool>((Func<IGH_ObjectProxy, bool>) (x => x.Obsolete)).FirstOrDefault<IGH_ObjectProxy>()?.Icon;
    }
    return ValueSet<T>.TypeIcons[type] = bitmap;
  }

  protected virtual string GetItemName(T value)
  {
    if (value is IGH_ItemDescription ghItemDescription)
      return ghItemDescription.Name;
    IGH_Goo ighGoo = (IGH_Goo) value;
    return ighGoo != null ? ighGoo.ToString() : value.ToString();
  }

  protected virtual string GetItemIdentity(T value)
  {
    switch (value)
    {
      case IGH_ItemDescription ghItemDescription:
        return ghItemDescription.Identity;
      case GH_Colour ghColour:
        Color color = ((GH_Goo<Color>) ghColour).Value;
        if (color.IsNamedColor)
        {
          color = ((GH_Goo<Color>) ghColour).Value;
          return color.Name;
        }
        string str;
        return !GH_ColorRGBA.TryGetName(((GH_Goo<Color>) ghColour).Value, ref str) ? string.Empty : str;
      case IGH_GeometricGoo ighGeometricGoo:
        return !ighGeometricGoo.IsReferencedGeometry ? string.Empty : $"{{{ighGeometricGoo.ReferenceID.ToString().Substring(0, 8)}…}}";
      default:
        return (object) value != null ? string.Empty : string.Empty;
    }
  }

  protected virtual string GetItemDescription(T value)
  {
    if (value is IGH_ItemDescription ghItemDescription)
      return ghItemDescription.Description;
    return !(value is IGH_GeometricGoo ighGeometricGoo) ? ((object) value != null ? string.Empty : string.Empty) : (!ighGeometricGoo.IsReferencedGeometry ? string.Empty : RhinoDoc.ActiveDoc?.Name ?? "Untitled.3dm");
  }

  public string SearchPattern { get; set; } = string.Empty;

  protected internal int LayoutLevel { get; set; } = 1;

  public IEnumerable<ValueSet<T>.ListItem> SelectedItems
  {
    get
    {
      return this.ListItems.Where<ValueSet<T>.ListItem>((Func<ValueSet<T>.ListItem, bool>) (x => x.Selected));
    }
  }

  public override void AppendAdditionalMenuItems(ToolStripDropDown menu)
  {
    ((GH_Param<T>) this).Menu_AppendWireDisplay(menu);
    ((GH_Param<T>) this).Menu_AppendDisconnectWires(menu);
    this.Menu_AppendPreProcessParameter(menu);
    ((GH_Param<T>) this).Menu_AppendPrincipalParameter(menu);
    ((GH_Param<T>) this).Menu_AppendReverseParameter(menu);
    ((GH_Param<T>) this).Menu_AppendFlattenParameter(menu);
    ((GH_Param<T>) this).Menu_AppendGraftParameter(menu);
    ((GH_Param<T>) this).Menu_AppendSimplifyParameter(menu);
    this.Menu_AppendPostProcessParameter(menu);
    if (((GH_Param<T>) this).Kind != 1 && ((GH_Param<T>) this).Kind != 2)
      return;
    GH_DocumentObject.Menu_AppendSeparator((ToolStrip) menu);
    ToolStripMenuItem toolStripMenuItem1 = this.Menu_CustomSingleValueItem();
    if (toolStripMenuItem1 != null)
    {
      toolStripMenuItem1.Enabled &= ((GH_Param<T>) this).SourceCount == 0;
      menu.Items.Add((ToolStripItem) toolStripMenuItem1);
    }
    else
      base.Menu_AppendPromptOne(menu);
    ToolStripMenuItem toolStripMenuItem2 = this.Menu_CustomMultiValueItem();
    if (toolStripMenuItem2 != null)
    {
      toolStripMenuItem2.Enabled &= ((GH_Param<T>) this).SourceCount == 0;
      menu.Items.Add((ToolStripItem) toolStripMenuItem2);
    }
    else
      base.Menu_AppendPromptMore(menu);
    this.Menu_AppendManageCollection(menu);
    GH_DocumentObject.Menu_AppendSeparator((ToolStrip) menu);
    base.Menu_AppendDestroyPersistent(menu);
    base.Menu_AppendInternaliseData(menu);
    if (((GH_DocumentObject) this).Exposure == -1)
      return;
    base.Menu_AppendExtractParameter(menu);
  }

  protected virtual void Menu_AppendPreProcessParameter(ToolStripDropDown menu)
  {
    ToolStripMenuItem toolStripMenuItem = GH_DocumentObject.Menu_AppendItem((ToolStrip) menu, "Layout");
    GH_DocumentObject.Menu_AppendItem((ToolStrip) toolStripMenuItem.DropDown, "List", (EventHandler) ((s, a) => this.Menu_LayoutLevel(1)), true, this.LayoutLevel == 1);
    GH_DocumentObject.Menu_AppendItem((ToolStrip) toolStripMenuItem.DropDown, "Details", (EventHandler) ((s, a) => this.Menu_LayoutLevel(2)), true, this.LayoutLevel == 2);
  }

  private void Menu_LayoutLevel(int value)
  {
    ((GH_DocumentObject) this).RecordUndoEvent("Set: Layout");
    this.LayoutLevel = value;
    ((GH_DocumentObject) this).OnObjectChanged((GH_ObjectEventType) 13);
    ((GH_DocumentObject) this).OnDisplayExpired(true);
  }

  private void Menu_Culling(ValueSet<T>.DataCulling value)
  {
    ((GH_DocumentObject) this).RecordUndoEvent("Set: Culling");
    if (this.Culling.HasFlag((Enum) value))
      this.Culling &= ~value;
    else
      this.Culling |= value;
    ((GH_DocumentObject) this).OnObjectChanged((GH_ObjectEventType) 13);
    if (((GH_Param<T>) this).Kind == 3)
      ((GH_Param<T>) this).ExpireOwner();
    ((GH_DocumentObject) this).ExpireSolution(true);
  }

  protected virtual void Menu_AppendPostProcessParameter(ToolStripDropDown menu)
  {
    ToolStripMenuItem toolStripMenuItem = GH_DocumentObject.Menu_AppendItem((ToolStrip) menu, "Cull");
    toolStripMenuItem.Checked = this.Culling != 0;
    if (this.CullingMask.HasFlag((Enum) ValueSet<>.DataCulling.Nulls))
      GH_DocumentObject.Menu_AppendItem((ToolStrip) toolStripMenuItem.DropDown, "Nulls", (EventHandler) ((s, a) => this.Menu_Culling(ValueSet<>.DataCulling.Nulls)), true, this.Culling.HasFlag((Enum) ValueSet<>.DataCulling.Nulls));
    if (this.CullingMask.HasFlag((Enum) ValueSet<>.DataCulling.Invalids))
      GH_DocumentObject.Menu_AppendItem((ToolStrip) toolStripMenuItem.DropDown, "Invalids", (EventHandler) ((s, a) => this.Menu_Culling(ValueSet<>.DataCulling.Invalids)), true, this.Culling.HasFlag((Enum) ValueSet<>.DataCulling.Invalids));
    if (this.CullingMask.HasFlag((Enum) ValueSet<>.DataCulling.Duplicates))
      GH_DocumentObject.Menu_AppendItem((ToolStrip) toolStripMenuItem.DropDown, "Duplicates", (EventHandler) ((s, a) => this.Menu_Culling(ValueSet<>.DataCulling.Duplicates)), true, this.Culling.HasFlag((Enum) ValueSet<>.DataCulling.Duplicates));
    if (!this.CullingMask.HasFlag((Enum) ValueSet<>.DataCulling.Empty))
      return;
    GH_DocumentObject.Menu_AppendItem((ToolStrip) toolStripMenuItem.DropDown, "Empty", (EventHandler) ((s, a) => this.Menu_Culling(ValueSet<>.DataCulling.Empty)), true, this.Culling.HasFlag((Enum) ValueSet<>.DataCulling.Empty));
  }

  protected override void Menu_AppendPromptOne(ToolStripDropDown menu)
  {
  }

  protected override void Menu_AppendPromptMore(ToolStripDropDown menu)
  {
  }

  protected override GH_GetterResult Prompt_Plural(ref List<T> values) => (GH_GetterResult) 2;

  protected override GH_GetterResult Prompt_Singular(ref T value) => (GH_GetterResult) 2;

  protected override void Menu_AppendDestroyPersistent(ToolStripDropDown menu)
  {
    GH_DocumentObject.Menu_AppendItem((ToolStrip) menu, "Clear selection", new EventHandler(this.Menu_DestroyPersistentData), this.PersistentDataCount > 0);
  }

  private void Menu_DestroyPersistentData(object sender, EventArgs e)
  {
    if (this.PersistentDataCount == 0)
      return;
    foreach (ValueSet<T>.ListItem listItem in this.ListItems)
      listItem.Selected = false;
    this.ResetPersistentData((IEnumerable<T>) null, "Clear selection");
  }

  protected override void Menu_AppendInternaliseData(ToolStripDropDown menu)
  {
    GH_DocumentObject.Menu_AppendItem((ToolStrip) menu, "Invert selection", new EventHandler(this.Menu_InvertSelectionClicked), this.ListItems.Count != this.PersistentDataCount);
    GH_DocumentObject.Menu_AppendItem((ToolStrip) menu, "Select all", new EventHandler(this.Menu_SelectAllClicked), this.ListItems.Count != this.PersistentDataCount);
    GH_DocumentObject.Menu_AppendItem((ToolStrip) menu, "Internalise selection", new EventHandler(this.Menu_InternaliseDataClicked), ((GH_Param<T>) this).SourceCount > 0);
  }

  private void Menu_InternaliseDataClicked(object sender, EventArgs e)
  {
    if (((GH_Param<T>) this).SourceCount == 0)
      return;
    ((GH_DocumentObject) this).RecordUndoEvent("Internalise selection");
    this.ListItems = this.SelectedItems.ToList<ValueSet<T>.ListItem>();
    foreach (IGH_Param source in (IEnumerable<IGH_Param>) ((GH_Param<T>) this).Sources)
      source.Recipients.Remove((IGH_Param) this);
    ((GH_Param<T>) this).Sources.Clear();
    ((GH_DocumentObject) this).OnObjectChanged((GH_ObjectEventType) 6);
    ((GH_DocumentObject) this).OnDisplayExpired(false);
  }

  protected override void Menu_AppendExtractParameter(ToolStripDropDown menu)
  {
  }

  protected void Menu_InvertSelectionClicked(object sender, EventArgs e)
  {
    foreach (ValueSet<T>.ListItem listItem in this.ListItems)
      listItem.Selected = !listItem.Selected;
    this.ResetPersistentData(this.SelectedItems.Select<ValueSet<T>.ListItem, T>((Func<ValueSet<T>.ListItem, T>) (x => x.Value)), "Invert selection");
  }

  protected void Menu_SelectAllClicked(object sender, EventArgs e)
  {
    foreach (ValueSet<T>.ListItem listItem in this.ListItems)
      listItem.Selected = true;
    this.ResetPersistentData(this.ListItems.Select<ValueSet<T>.ListItem, T>((Func<ValueSet<T>.ListItem, T>) (x => x.Value)), "Select all");
  }

  public override void CreateAttributes()
  {
    ((GH_DocumentObject) this).m_attributes = (IGH_Attributes) new ValueSet<T>.ResizableAttributes(this);
  }

  public override bool Read(GH_IReader reader)
  {
    if (!base.Read(reader))
      return false;
    string empty = string.Empty;
    reader.TryGetString("SearchPattern", ref empty);
    this.SearchPattern = empty;
    int num1 = 1;
    reader.TryGetInt32("Culling", ref num1);
    this.Culling = (ValueSet<T>.DataCulling) num1;
    int num2 = 1;
    reader.TryGetInt32("LayoutLevel", ref num2);
    this.LayoutLevel = RhinoMath.Clamp(num2, 1, 2);
    return true;
  }

  public override bool Write(GH_IWriter writer)
  {
    if (!base.Write(writer))
      return false;
    if (!string.IsNullOrEmpty(this.SearchPattern))
      writer.SetString("SearchPattern", this.SearchPattern);
    if (this.Culling != ValueSet<>.DataCulling.Nulls)
      writer.SetInt32("Culling", (int) this.Culling);
    if (this.LayoutLevel != 1)
      writer.SetInt32("LayoutLevel", this.LayoutLevel);
    return true;
  }

  public override void ClearData()
  {
    ((GH_Param<T>) this).ClearData();
    foreach (object obj in this.PersistentData)
    {
      if (obj is IGH_ReferencedData ighReferencedData)
        ighReferencedData.UnloadReferencedData();
      else if (obj is IGH_GeometricGoo ighGeometricGoo)
        ighGeometricGoo.ClearCaches();
    }
    this.ListItems.Clear();
  }

  protected void ResetPersistentData(IEnumerable<T> list, string name)
  {
    this.RecordPersistentDataEvent(name);
    this.PersistentData.Clear();
    if (list != null)
      this.PersistentData.AppendRange(list.Select<T, T>((Func<T, T>) (x => x.Duplicate() as T)));
    ((GH_DocumentObject) this).OnObjectChanged((GH_ObjectEventType) 10);
    ((GH_DocumentObject) this).ExpireSolution(true);
  }

  protected virtual void LoadVolatileData()
  {
    if (((GH_Param<T>) this).DataType != 2)
      return;
    foreach (List<T> branch in (IEnumerable<List<T>>) ((GH_Param<T>) this).m_data.Branches)
    {
      for (int index = 0; index < branch.Count; ++index)
      {
        T obj = branch[index];
        switch (obj)
        {
          case IGH_ReferencedData ighReferencedData when ighReferencedData.IsReferencedData && !ighReferencedData.IsReferencedDataLoaded && !ighReferencedData.LoadReferencedData():
            ((GH_ActiveObject) this).AddRuntimeMessage((GH_RuntimeMessageLevel) 10, $"A referenced {obj.TypeName} could not be found.");
            break;
          case IGH_GeometricGoo ighGeometricGoo when ighGeometricGoo.IsReferencedGeometry && !ighGeometricGoo.IsGeometryLoaded && !ighGeometricGoo.LoadGeometry():
            ((GH_ActiveObject) this).AddRuntimeMessage((GH_RuntimeMessageLevel) 10, $"A referenced {((IGH_Goo) ighGeometricGoo).TypeName} could not be found in the Rhino document.");
            break;
        }
      }
    }
  }

  protected virtual void PreProcessVolatileData()
  {
  }

  protected virtual void ProcessVolatileData()
  {
    int nonComparableCount = 0;
    HashSet<T> source1 = new HashSet<T>(((IEnumerable<IGH_Goo>) ((GH_Param<T>) this).VolatileData.AllData(true)).Where<IGH_Goo>((Func<IGH_Goo, bool>) (x =>
    {
      if (GooEqualityComparer.IsEquatable(x))
        return true;
      ++nonComparableCount;
      return false;
    })).Cast<T>(), (IEqualityComparer<T>) new GooEqualityComparer());
    if (nonComparableCount > 0)
      ((GH_ActiveObject) this).AddRuntimeMessage((GH_RuntimeMessageLevel) (int) byte.MaxValue, $"{nonComparableCount} non comparable elements filtered.");
    HashSet<IGH_Goo> persistentData = new HashSet<IGH_Goo>((IEnumerable<IGH_Goo>) ((IEnumerable<T>) this.PersistentData).Where<T>((Func<T, bool>) (x => GooEqualityComparer.IsEquatable((IGH_Goo) x))), (IEqualityComparer<IGH_Goo>) new GooEqualityComparer());
    Func<T, ValueSet<T>.ListItem> selector = (Func<T, ValueSet<T>.ListItem>) (goo => new ValueSet<T>.ListItem(goo, this.GetItemName(goo), this.GetItemIdentity(goo), persistentData.Contains((IGH_Goo) goo)));
    IEnumerable<ValueSet<T>.ListItem> source2 = source1.Select<T, ValueSet<T>.ListItem>(selector);
    if (Operator.CompareMethodFromPattern(this.SearchPattern) != Operator.CompareMethod.Equals)
      source2 = source2.Where<ValueSet<T>.ListItem>((Func<ValueSet<T>.ListItem, bool>) (x => string.IsNullOrEmpty(this.SearchPattern) || x.Name.IsSymbolNameLike(this.SearchPattern)));
    this.ListItems = source2.ToList<ValueSet<T>.ListItem>();
    HashSet<IGH_Goo> ighGooSet = new HashSet<IGH_Goo>((IEnumerable<IGH_Goo>) this.SelectedItems.Select<ValueSet<T>.ListItem, T>((Func<ValueSet<T>.ListItem, T>) (x => x.Value)), (IEqualityComparer<IGH_Goo>) new GooEqualityComparer());
    int pathCount = ((GH_Param<T>) this).m_data.PathCount;
    for (int index1 = 0; index1 < pathCount; ++index1)
    {
      IList list = ((GH_Param<T>) this).m_data[((GH_Param<T>) this).m_data[index1]];
      int count = list.Count;
      for (int index2 = 0; index2 < count; ++index2)
      {
        if (!ighGooSet.Contains((IGH_Goo) list[index2]))
          list[index2] = (object) null;
      }
    }
  }

  protected virtual void PostProcessVolatileData() => ((GH_Param<T>) this).PostProcessData();

  protected override void OnVolatileDataCollected()
  {
    ((GH_Param<T>) this).OnVolatileDataCollected();
    if (this.Culling == ValueSet<>.DataCulling.None)
      return;
    GH_Structure<T> ghStructure = new GH_Structure<T>();
    int pathCount = ((GH_Param<T>) this).m_data.PathCount;
    for (int index = 0; index < pathCount; ++index)
    {
      GH_Path path = ((GH_Param<T>) this).m_data.Paths[index];
      IEnumerable<IGH_Goo> source = ((GH_Param<T>) this).m_data[path].Cast<IGH_Goo>();
      if (this.Culling.HasFlag((Enum) ValueSet<>.DataCulling.Nulls))
        source = source.Where<IGH_Goo>((Func<IGH_Goo, bool>) (x => x != null));
      if (this.Culling.HasFlag((Enum) ValueSet<>.DataCulling.Invalids))
        source = source.Where<IGH_Goo>((Func<IGH_Goo, bool>) (x => x == null || x.IsValid));
      if (this.Culling.HasFlag((Enum) ValueSet<>.DataCulling.Duplicates))
        source = source.Distinct<IGH_Goo>((IEqualityComparer<IGH_Goo>) new GooEqualityComparer());
      if (!this.Culling.HasFlag((Enum) ValueSet<>.DataCulling.Empty) || source.Any<IGH_Goo>())
        ghStructure.AppendRange(source.Cast<T>(), path);
    }
    ((GH_Param<T>) this).m_data = ghStructure;
  }

  private static (int Match, double Ratio) FuzzyPartialMatch(string key, string value)
  {
    string str1 = key.Length <= value.Length ? key : value;
    string str2 = value.Length >= key.Length ? value : key;
    int num1 = int.MinValue;
    for (int startIndex = 0; startIndex < str2.Length - str1.Length + 1; ++startIndex)
    {
      int num2 = str1.Length - GH_StringMatcher.LevenshteinDistance(str1, str2.Substring(startIndex, str1.Length));
      if (num2 > num1)
        num1 = num2;
    }
    return (num1, (double) num1 / (double) str2.Length);
  }

  private static (int Match, double TokenRatio) FuzzyTokenMatch(string key, string value)
  {
    string[] strArray1 = key.Split(new char[1]{ ' ' }, StringSplitOptions.RemoveEmptyEntries);
    string[] strArray2 = value.Split(new char[1]{ ' ' }, StringSplitOptions.RemoveEmptyEntries);
    int num1 = 0;
    double num2 = 0.0;
    for (int index1 = 0; index1 < strArray1.Length; ++index1)
    {
      (int, double) other = (0, 0.0);
      for (int index2 = 0; index2 < strArray2.Length; ++index2)
      {
        (int, double) valueTuple = ValueSet<T>.FuzzyPartialMatch(strArray1[index1], strArray2[index2]);
        if (valueTuple.CompareTo(other) > 0)
          other = valueTuple;
      }
      num1 += other.Item1;
      num2 += other.Item2;
    }
    return (num1, num2 / (double) strArray1.Length);
  }

  private static (double Match, double TokenRatio, double Ratio) FuzzyTokenMatchRatio(
    string key,
    string value,
    bool caseSensitive)
  {
    (int Match, double TokenRatio) tuple1 = ValueSet<T>.FuzzyTokenMatch(key, value);
    if (caseSensitive)
      return ((double) tuple1.Match, tuple1.TokenRatio, (double) (tuple1.Match / value.Length));
    (int Match, double TokenRatio) tuple2 = ValueSet<T>.FuzzyTokenMatch(key.ToLowerInvariant(), value.ToLowerInvariant());
    tuple1.Match += tuple2.Match;
    tuple1.TokenRatio += tuple2.TokenRatio;
    return ((double) tuple1.Match * 0.5, tuple1.TokenRatio * 0.5, (double) tuple1.Match / (double) value.Length);
  }

  protected virtual void SortItems()
  {
    this.ListItems = this.ListItems.OrderBy<ValueSet<T>.ListItem, string>((Func<ValueSet<T>.ListItem, string>) (x => x.Name)).ThenBy<ValueSet<T>.ListItem, string>((Func<ValueSet<T>.ListItem, string>) (x => x.Identity)).ToList<ValueSet<T>.ListItem>();
  }

  public override void PostProcessData()
  {
    this.LoadVolatileData();
    this.PreProcessVolatileData();
    this.ProcessVolatileData();
    this.SortItems();
    if (!string.IsNullOrEmpty(this.SearchPattern) && Operator.CompareMethodFromPattern(this.SearchPattern) == Operator.CompareMethod.Equals)
      this.ListItems = this.ListItems.OrderByDescending<ValueSet<T>.ListItem, (double, double, double)>((Func<ValueSet<T>.ListItem, (double, double, double)>) (x => ValueSet<T>.FuzzyTokenMatchRatio(this.SearchPattern, x.Name ?? string.Empty, false))).ThenBy<ValueSet<T>.ListItem, string>((Func<ValueSet<T>.ListItem, string>) (x => x.Identity)).ToList<ValueSet<T>.ListItem>();
    this.PostProcessVolatileData();
  }

  public override void RegisterRemoteIDs(GH_GuidTable id_list)
  {
    foreach (ValueSet<T>.ListItem selectedItem in this.SelectedItems)
    {
      if (selectedItem.Value is IGH_GeometricGoo ighGeometricGoo)
        id_list.Add(ighGeometricGoo.ReferenceID, (IGH_ActiveObject) this);
    }
  }

  protected override string HtmlHelp_Source()
  {
    return new GH_HtmlFormatter((IGH_InstanceDescription) this)
    {
      Title = ((GH_InstanceDescription) this).Name,
      Description = "<p>This component is a special interface object that allows for quick picking an item from a list.</p><p>Double click on it and use the name input box to enter an exact name, alternativelly you can enter a name pattern. If a pattern is used, this param list will be filled up with all the items that match it.</p><p>Several kind of patterns are supported, the method used depends on the first pattern character:</p><dl><dt><b><</b></dt><dd>Starts with</dd><dt><b>></b></dt><dd>Ends with</dd><dt><b>?</b></dt><dd>Contains, same as a regular search</dd><dt><b>:</b></dt><dd>Wildcards, see Microsoft.VisualBasic <a target=\"_blank\" href=\"https://docs.microsoft.com/en-us/dotnet/visual-basic/language-reference/operators/like-operator#pattern-options\">LikeOperator</a></dd><dt><b>;</b></dt><dd>Regular expresion, see <a target=\"_blank\" href=\"https://docs.microsoft.com/en-us/dotnet/standard/base-types/regular-expression-language-quick-reference\">here</a> as reference</dd></dl>"
    }.HtmlFormat();
  }

  string IGH_StateAwareObject.SaveState()
  {
    if (string.IsNullOrEmpty(this.SearchPattern) && this.PersistentData.IsEmpty)
      return string.Empty;
    GH_LooseChunk ghLooseChunk = new GH_LooseChunk(nameof (ValueSet<T>));
    ((GH_Chunk) ghLooseChunk).SetString("SearchPattern", this.SearchPattern);
    this.PersistentData.Write(((GH_Chunk) ghLooseChunk).CreateChunk("PersistentData"));
    return ghLooseChunk.Serialize_Xml();
  }

  void IGH_StateAwareObject.LoadState(string state)
  {
    if (!string.IsNullOrEmpty(state))
    {
      try
      {
        GH_LooseChunk ghLooseChunk = new GH_LooseChunk(nameof (ValueSet<T>));
        ghLooseChunk.Deserialize_Xml(state);
        this.SearchPattern = ((GH_Chunk) ghLooseChunk).GetString("SearchPattern");
        this.PersistentData.Read(((GH_Chunk) ghLooseChunk).FindChunk("PersistentData"));
        ((GH_DocumentObject) this).ExpireSolution(false);
        return;
      }
      catch
      {
      }
    }
    this.SearchPattern = string.Empty;
    this.PersistentData.Clear();
  }

  bool IGH_PreviewObject.Hidden { get; set; }

  bool IGH_PreviewObject.IsPreviewCapable => true;

  BoundingBox IGH_PreviewObject.ClippingBox => ((GH_Param<T>) this).Preview_ComputeClippingBox();

  void IGH_PreviewObject.DrawViewportMeshes(IGH_PreviewArgs args)
  {
    ((GH_Param<T>) this).Preview_DrawMeshes(args);
  }

  void IGH_PreviewObject.DrawViewportWires(IGH_PreviewArgs args)
  {
    ((GH_Param<T>) this).Preview_DrawWires(args);
  }

  [Flags]
  public enum DataCulling
  {
    None = 0,
    Nulls = 1,
    Invalids = 2,
    Duplicates = 4,
    Empty = -2147483648, // 0x80000000
  }

  public class ListItem
  {
    public readonly T Value;
    public readonly string Name;
    public readonly string Identity;
    public bool Selected;
    public RectangleF BoxName;

    public ListItem(T goo, string name, string identity, bool selected = false)
    {
      this.Value = goo;
      this.Name = ValueSet<T>.ListItem.ToSingleLine(name);
      this.Identity = ValueSet<T>.ListItem.ToSingleLine(identity);
      this.Selected = selected;
    }

    private static string ToSingleLine(string value)
    {
      if (value == null)
        return (string) null;
      string[] strArray = value.Split(new string[1]
      {
        Environment.NewLine
      }, StringSplitOptions.RemoveEmptyEntries);
      switch (strArray.Length)
      {
        case 0:
          return string.Empty;
        case 1:
          return value;
        default:
          return strArray[0] + " ⤶";
      }
    }
  }

  private class ResizableAttributes : GH_ResizableAttributes<ValueSet<T>>
  {
    private static readonly Font TypeNameFont = GH_FontServer.NewFont(GH_FontServer.StandardAdjusted, FontStyle.Italic);
    private const int CaptionHeight = 20;
    private const int FootnoteHeight = 18;
    private const int ScrollerWidth = 8;
    private float ScrollRatio;
    private ValueSet<T>.ResizableAttributes.ScrollMode ActiveScrollMode;
    private float Scrolling = float.NaN;
    private float ScrollingY = float.NaN;
    private int LastItemIndex;
    private static readonly Guid GenericDataParamComponentGuid = new Guid("{8EC86459-BF01-4409-BAEE-174D0D2B13D0}");
    private static readonly Bitmap DefaultItemIcon = Instances.ComponentServer.EmitObjectIcon(ValueSet<T>.ResizableAttributes.GenericDataParamComponentGuid);

    public override bool HasInputGrip => true;

    public override bool HasOutputGrip => true;

    public override bool AllowMessageBalloon => true;

    protected override Padding SizingBorders => new Padding(4, 6, 4, 6);

    protected override Size MinimumSize => new Size(50 + this.PaddingLeft, 25 + this.ItemHeight * 5);

    public ResizableAttributes(ValueSet<T> owner)
      : base(owner)
    {
      RectangleF bounds = ((GH_Attributes<ValueSet<T>>) this).Bounds;
      PointF location = bounds.Location;
      double width = (double) Math.Max(200 + this.PaddingLeft, base.MinimumSize.Width);
      bounds = ((GH_Attributes<ValueSet<T>>) this).Bounds;
      double height = (double) Math.Max(bounds.Height, (float) base.MinimumSize.Height);
      SizeF size = new SizeF((float) width, (float) height);
      ((GH_Attributes<ValueSet<T>>) this).Bounds = new RectangleF(location, size);
    }

    protected override void Layout()
    {
      Size size1;
      RectangleF bounds1;
      if ((double) this.MaximumSize.Width < (double) ((GH_Attributes<ValueSet<T>>) this).Bounds.Width || (double) ((GH_Attributes<ValueSet<T>>) this).Bounds.Width < (double) base.MinimumSize.Width)
      {
        RectangleF bounds2 = ((GH_Attributes<ValueSet<T>>) this).Bounds;
        PointF location = bounds2.Location;
        bounds2 = ((GH_Attributes<ValueSet<T>>) this).Bounds;
        double width1 = (double) bounds2.Width;
        size1 = base.MinimumSize;
        double width2 = (double) size1.Width;
        int width3;
        if (width1 >= width2)
        {
          size1 = this.MaximumSize;
          width3 = size1.Width;
        }
        else
        {
          size1 = base.MinimumSize;
          width3 = size1.Width;
        }
        double width4 = (double) width3;
        bounds1 = ((GH_Attributes<ValueSet<T>>) this).Bounds;
        double height = (double) bounds1.Height;
        SizeF size2 = new SizeF((float) width4, (float) height);
        ((GH_Attributes<ValueSet<T>>) this).Bounds = new RectangleF(location, size2);
      }
      size1 = this.MaximumSize;
      double height1 = (double) size1.Height;
      bounds1 = ((GH_Attributes<ValueSet<T>>) this).Bounds;
      double height2 = (double) bounds1.Height;
      if (height1 >= height2)
      {
        bounds1 = ((GH_Attributes<ValueSet<T>>) this).Bounds;
        double height3 = (double) bounds1.Height;
        size1 = base.MinimumSize;
        double height4 = (double) size1.Height;
        if (height3 >= height4)
          goto label_11;
      }
      bounds1 = ((GH_Attributes<ValueSet<T>>) this).Bounds;
      PointF location1 = bounds1.Location;
      bounds1 = ((GH_Attributes<ValueSet<T>>) this).Bounds;
      double width5 = (double) bounds1.Width;
      bounds1 = ((GH_Attributes<ValueSet<T>>) this).Bounds;
      double height5 = (double) bounds1.Height;
      size1 = base.MinimumSize;
      double height6 = (double) size1.Height;
      int height7;
      if (height5 >= height6)
      {
        size1 = this.MaximumSize;
        height7 = size1.Height;
      }
      else
      {
        size1 = base.MinimumSize;
        height7 = size1.Height;
      }
      double height8 = (double) height7;
      SizeF size3 = new SizeF((float) width5, (float) height8);
      ((GH_Attributes<ValueSet<T>>) this).Bounds = new RectangleF(location1, size3);
label_11:
      RectangleF rectangleF;
      ref RectangleF local = ref rectangleF;
      bounds1 = ((GH_Attributes<ValueSet<T>>) this).Bounds;
      double x = (double) bounds1.X + 2.0;
      bounds1 = ((GH_Attributes<ValueSet<T>>) this).Bounds;
      double y = (double) bounds1.Y + 20.0;
      bounds1 = ((GH_Attributes<ValueSet<T>>) this).Bounds;
      double width6 = (double) bounds1.Width - 4.0;
      double itemHeight = (double) this.ItemHeight;
      local = new RectangleF((float) x, (float) y, (float) width6, (float) itemHeight);
      for (int index = 0; index < ((GH_Attributes<ValueSet<T>>) this).Owner.ListItems.Count; ++index)
      {
        ((GH_Attributes<ValueSet<T>>) this).Owner.ListItems[index].BoxName = rectangleF;
        rectangleF = new RectangleF(rectangleF.X, rectangleF.Y + rectangleF.Height, rectangleF.Width, rectangleF.Height);
      }
      ((GH_Attributes<ValueSet<T>>) this).Layout();
    }

    private int ItemHeight
    {
      get => 2 + 16 /*0x10*/ * ((GH_Attributes<ValueSet<T>>) this).Owner.LayoutLevel;
    }

    private int PaddingLeft
    {
      get
      {
        return ((GH_DocumentObject) ((GH_Attributes<ValueSet<T>>) this).Owner).IconDisplayMode != null ? 30 : 0;
      }
    }

    private Rectangle AdjustedBounds
    {
      get => GH_Convert.ToRectangle(((GH_Attributes<ValueSet<T>>) this).Bounds);
    }

    private Rectangle CaptionBounds
    {
      get
      {
        Rectangle adjustedBounds = this.AdjustedBounds;
        int x = adjustedBounds.X + 2 + this.PaddingLeft;
        adjustedBounds = this.AdjustedBounds;
        int y = adjustedBounds.Y + 1;
        adjustedBounds = this.AdjustedBounds;
        int width = adjustedBounds.Width - 4 - this.PaddingLeft;
        return new Rectangle(x, y, width, 18);
      }
    }

    private Rectangle FootnoteBounds
    {
      get
      {
        RectangleF bounds = ((GH_Attributes<ValueSet<T>>) this).Bounds;
        int x = (int) bounds.X + 2 + this.PaddingLeft;
        bounds = ((GH_Attributes<ValueSet<T>>) this).Bounds;
        int y = (int) bounds.Bottom - 18;
        bounds = ((GH_Attributes<ValueSet<T>>) this).Bounds;
        int width = (int) bounds.Width - 4 - this.PaddingLeft;
        return new Rectangle(x, y, width, 18);
      }
    }

    private Rectangle ListBounds
    {
      get
      {
        Rectangle adjustedBounds = this.AdjustedBounds;
        int x = adjustedBounds.X + this.PaddingLeft;
        adjustedBounds = this.AdjustedBounds;
        int y = adjustedBounds.Y + 20;
        adjustedBounds = this.AdjustedBounds;
        int width = adjustedBounds.Width - this.PaddingLeft;
        adjustedBounds = this.AdjustedBounds;
        int height = adjustedBounds.Height - 20 - 18;
        return new Rectangle(x, y, width, height);
      }
    }

    private Rectangle ScrollerBounds
    {
      get
      {
        int num1 = ((GH_Attributes<ValueSet<T>>) this).Owner.ListItems.Count * this.ItemHeight;
        if (num1 > 0)
        {
          Rectangle listBounds = this.ListBounds;
          float num2 = (float) listBounds.Height / (float) num1;
          if ((double) num2 < 1.0)
          {
            float height = Math.Max((float) listBounds.Height * num2, (float) this.ItemHeight);
            float num3 = ((float) listBounds.Height - height) * this.ScrollRatio;
            return GH_Convert.ToRectangle(new RectangleF((float) (listBounds.Right - 8 - 2), (float) listBounds.Top + num3, 8f, height));
          }
        }
        return Rectangle.Empty;
      }
    }

    protected override void Render(GH_Canvas canvas, Graphics graphics, GH_CanvasChannel channel)
    {
      if (channel != 10)
      {
        if (channel == 20)
        {
          RectangleF bounds1 = ((GH_Attributes<ValueSet<T>>) this).Bounds;
          if (!canvas.Viewport.IsVisible(ref bounds1, 10f))
            return;
          GH_Palette ghPalette = GH_CapsuleRenderEngine.GetImpliedPalette((IGH_ActiveObject) ((GH_Attributes<ValueSet<T>>) this).Owner);
          if (ghPalette == null)
          {
            ValueSet<T> owner = ((GH_Attributes<ValueSet<T>>) this).Owner;
            if ((owner != null ? (!((IGH_PreviewObject) owner).IsPreviewCapable ? 1 : 0) : 1) != 0)
              ghPalette = (GH_Palette) 1;
          }
          using (GH_Capsule capsule = GH_Capsule.CreateCapsule(bounds1, ghPalette))
          {
            capsule.AddInputGrip(((GH_Attributes<ValueSet<T>>) this).InputGrip.Y);
            capsule.AddOutputGrip(((GH_Attributes<ValueSet<T>>) this).OutputGrip.Y);
            GH_Capsule ghCapsule = capsule;
            Graphics graphics1 = graphics;
            int num1 = ((GH_Attributes<ValueSet<T>>) this).Selected ? 1 : 0;
            int num2 = ((GH_ActiveObject) ((GH_Attributes<ValueSet<T>>) this).Owner).Locked ? 1 : 0;
            ValueSet<T> owner = ((GH_Attributes<ValueSet<T>>) this).Owner;
            int num3 = owner != null ? (((IGH_PreviewObject) owner).Hidden ? 1 : 0) : 1;
            ghCapsule.Render(graphics1, num1 != 0, num2 != 0, num3 != 0);
            Rectangle boxContent = capsule.Box_Content;
            boxContent.X += 3;
            boxContent.Y += 2;
            boxContent.Width = 24;
            boxContent.Height -= 4;
            if (((GH_DocumentObject) ((GH_Attributes<ValueSet<T>>) this).Owner).IconDisplayMode == 1 && ((GH_ActiveObject) ((GH_Attributes<ValueSet<T>>) this).Owner).IconCapableUI)
            {
              Bitmap bitmap = ((GH_ActiveObject) ((GH_Attributes<ValueSet<T>>) this).Owner).Locked ? ((GH_DocumentObject) ((GH_Attributes<ValueSet<T>>) this).Owner).Icon_24x24_Locked : ((GH_DocumentObject) ((GH_Attributes<ValueSet<T>>) this).Owner).Icon_24x24;
              capsule.RenderEngine.RenderIcon(graphics, (Image) bitmap, (RectangleF) boxContent, 1, 0);
              if (((GH_DocumentObject) ((GH_Attributes<ValueSet<T>>) this).Owner).Obsolete)
                GH_GraphicsUtil.RenderObjectOverlay(graphics, (IGH_DocumentObject) ((GH_Attributes<ValueSet<T>>) this).Owner, (RectangleF) boxContent);
            }
            else if (((GH_DocumentObject) ((GH_Attributes<ValueSet<T>>) this).Owner).IconDisplayMode == 2)
            {
              using (GH_Capsule textCapsule = GH_Capsule.CreateTextCapsule(boxContent, boxContent, (GH_Palette) 7, ((GH_InstanceDescription) ((GH_Attributes<ValueSet<T>>) this).Owner).NickName, GH_FontServer.LargeAdjusted, (GH_Orientation) 10, 3, 6))
                textCapsule.Render(graphics, ((GH_Attributes<ValueSet<T>>) this).Selected, ((GH_ActiveObject) ((GH_Attributes<ValueSet<T>>) this).Owner).Locked, false);
            }
          }
          int zoomFadeLow = GH_Canvas.ZoomFadeLow;
          if (zoomFadeLow <= 0)
            return;
          int layoutLevel = ((GH_Attributes<ValueSet<T>>) this).Owner.LayoutLevel;
          canvas.SetSmartTextRenderingHint();
          GH_PaletteStyle impliedStyle = GH_CapsuleRenderEngine.GetImpliedStyle(ghPalette, (IGH_Attributes) this);
          Color color = Color.FromArgb(zoomFadeLow, impliedStyle.Text);
          using (SolidBrush solidBrush = new SolidBrush(string.IsNullOrEmpty(((GH_Attributes<ValueSet<T>>) this).Owner.SearchPattern) ? Color.FromArgb(zoomFadeLow / 2, impliedStyle.Text) : color))
            graphics.DrawString(string.IsNullOrEmpty(((GH_Attributes<ValueSet<T>>) this).Owner.SearchPattern) ? "Search…" : ((GH_Attributes<ValueSet<T>>) this).Owner.SearchPattern, GH_FontServer.LargeAdjusted, (Brush) solidBrush, (RectangleF) this.CaptionBounds, GH_TextRenderingConstants.StringFormat(StringAlignment.Center, StringAlignment.Near));
          Rectangle listBounds = this.ListBounds;
          Brush brush;
          if (GH_Canvas.ZoomFadeMedium > 0)
          {
            graphics.FillRectangle(Brushes.White, listBounds);
            brush = Brushes.WhiteSmoke;
          }
          else
            brush = (Brush) new SolidBrush(Color.FromArgb(70, impliedStyle.Fill));
          Region clip1 = graphics.Clip;
          graphics.SetClip(listBounds, CombineMode.Intersect);
          Matrix transform1 = graphics.Transform;
          Rectangle scrollerBounds = this.ScrollerBounds;
          if (!scrollerBounds.IsEmpty)
          {
            float dy = (float) -(((GH_Attributes<ValueSet<T>>) this).Owner.ListItems.Count * this.ItemHeight - listBounds.Height) * this.ScrollRatio;
            graphics.TranslateTransform(0.0f, dy);
          }
          try
          {
            using (SolidBrush solidBrush1 = new SolidBrush(color))
            {
              using (SolidBrush solidBrush2 = new SolidBrush(Color.FromArgb(GH_Canvas.ZoomFadeLow, 80 /*0x50*/, 80 /*0x50*/, 80 /*0x50*/)))
              {
                using (SolidBrush solidBrush3 = new SolidBrush(Color.FromArgb(GH_Canvas.ZoomFadeMedium, Color.Gray)))
                {
                  using (StringFormat stringFormat = new StringFormat(StringFormatFlags.NoWrap)
                  {
                    Trimming = StringTrimming.EllipsisCharacter,
                    LineAlignment = StringAlignment.Center
                  })
                  {
                    using (StringFormat format = new StringFormat(StringFormatFlags.NoWrap)
                    {
                      Trimming = StringTrimming.EllipsisPath,
                      LineAlignment = StringAlignment.Center,
                      Alignment = StringAlignment.Far
                    })
                    {
                      RectangleF rect = new RectangleF((float) listBounds.X, (float) listBounds.Y, (float) listBounds.Width, (float) this.ItemHeight);
                      for (int index = 0; index < ((GH_Attributes<ValueSet<T>>) this).Owner.ListItems.Count; ++index)
                      {
                        if (graphics.IsVisible(rect))
                        {
                          ValueSet<T>.ListItem listItem = ((GH_Attributes<ValueSet<T>>) this).Owner.ListItems[index];
                          if (index % 2 != 0)
                            graphics.FillRectangle(brush, rect);
                          RectangleF rectangleF1;
                          ref RectangleF local1 = ref rectangleF1;
                          double x1 = (double) rect.X + 22.0;
                          double y1 = (double) rect.Y + 1.0;
                          double num4 = (double) rect.Width - 22.0;
                          scrollerBounds = this.ScrollerBounds;
                          double width1 = (double) scrollerBounds.Width;
                          double width2 = num4 - width1;
                          double height1 = (double) rect.Height - 2.0;
                          local1 = new RectangleF((float) x1, (float) y1, (float) width2, (float) height1);
                          rectangleF1.Width -= (float) (layoutLevel * 12 + 4);
                          if (GH_Canvas.ZoomFadeMedium > 0 && (double) listBounds.Width > 250.0)
                          {
                            RectangleF layoutRectangle1 = rectangleF1;
                            layoutRectangle1.Width -= 2f;
                            layoutRectangle1.Height /= (float) layoutLevel;
                            string identity = listItem.Identity;
                            if (identity != null && identity != string.Empty)
                              graphics.DrawString(identity, GH_FontServer.StandardAdjusted, (Brush) solidBrush3, layoutRectangle1, format);
                            if (layoutLevel > 1)
                            {
                              string itemDescription = ((GH_Attributes<ValueSet<T>>) this).Owner.GetItemDescription(listItem.Value);
                              if (itemDescription != null && itemDescription != string.Empty)
                              {
                                RectangleF layoutRectangle2 = layoutRectangle1;
                                layoutRectangle2.Y += 16f;
                                graphics.DrawString(itemDescription, GH_FontServer.StandardAdjusted, (Brush) solidBrush3, layoutRectangle2, format);
                              }
                            }
                          }
                          if (listItem.Selected)
                          {
                            if (GH_Canvas.ZoomFadeMedium > 0)
                            {
                              RectangleF rectangleF2 = rect;
                              rectangleF2.Inflate(-1f, -1f);
                              GH_GraphicsUtil.RenderHighlightBox(graphics, GH_Convert.ToRectangle(rectangleF2), 2, true, true);
                            }
                            RectangleF bounds2 = new RectangleF(rect.X + 1f, rect.Y, 22f, rect.Height);
                            ValueSet<T>.ResizableAttributes.RenderCheckMark(graphics, bounds2, color);
                          }
                          if (GH_Canvas.ZoomFadeMedium > 0 && (double) listBounds.Width > 250.0)
                          {
                            int num5 = layoutLevel * 12;
                            Bitmap bitmap = ((GH_Attributes<ValueSet<T>>) this).Owner.GetItemIcon(listItem.Value, new Size(num5, num5)) ?? ValueSet<T>.ResizableAttributes.DefaultItemIcon;
                            Rectangle rectangle;
                            ref Rectangle local2 = ref rectangle;
                            double num6 = (double) rect.X + (double) rect.Width - 2.0 - (double) num5 - 2.0;
                            scrollerBounds = this.ScrollerBounds;
                            double width3 = (double) scrollerBounds.Width;
                            int x2 = (int) (num6 - width3);
                            int y2 = (int) ((double) rect.Y + (double) (this.ItemHeight / 2) - (double) (num5 / 2));
                            int width4 = num5;
                            int height2 = num5;
                            local2 = new Rectangle(x2, y2, width4, height2);
                            GH_GraphicsUtil.RenderFadedImage(graphics, (Image) bitmap, rectangle, GH_Canvas.ZoomFadeMedium);
                          }
                          Region clip2 = graphics.Clip;
                          graphics.SetClip(rect, CombineMode.Intersect);
                          Matrix transform2 = graphics.Transform;
                          graphics.TranslateTransform(rect.X, rect.Y);
                          this.RenderItem(listItem, graphics, rect.Size, ((Brush) solidBrush1, stringFormat), ((Brush) solidBrush2, stringFormat), layoutLevel);
                          graphics.Transform = transform2;
                          graphics.Clip = clip2;
                        }
                        rect.Y += rect.Height;
                      }
                    }
                  }
                }
              }
            }
          }
          finally
          {
            graphics.Transform = transform1;
            graphics.Clip = clip1;
          }
          this.RenderScrollBar(canvas, graphics, impliedStyle.Text);
          if (GH_Canvas.ZoomFadeMedium > 0)
          {
            using (Pen pen = new Pen(impliedStyle.Edge))
              graphics.DrawRectangle(pen, listBounds.X, listBounds.Y, listBounds.Width, listBounds.Height);
            GH_GraphicsUtil.ShadowHorizontal(graphics, listBounds.Left, listBounds.Right, listBounds.Top, 10, true, 50);
          }
          else
          {
            GH_GraphicsUtil.EtchFadingHorizontal(graphics, listBounds.Left, listBounds.Right, listBounds.Top, (int) (0.8 * (double) zoomFadeLow), (int) (0.3 * (double) zoomFadeLow));
            GH_GraphicsUtil.EtchFadingHorizontal(graphics, listBounds.Left, listBounds.Right, listBounds.Bottom + 1, (int) (0.8 * (double) zoomFadeLow), (int) (0.3 * (double) zoomFadeLow));
          }
          graphics.DrawString($"{((GH_Attributes<ValueSet<T>>) this).Owner.ListItems.Count} items", GH_FontServer.StandardAdjusted, Brushes.Gray, (RectangleF) this.FootnoteBounds, GH_TextRenderingConstants.FarCenter);
          return;
        }
      }
      else if (((GH_Param<T>) ((GH_Attributes<ValueSet<T>>) this).Owner).SourceCount > 0)
        ((GH_Attributes<ValueSet<T>>) this).RenderIncomingWires(canvas.Painter, (IEnumerable<IGH_Param>) ((GH_Param<T>) ((GH_Attributes<ValueSet<T>>) this).Owner).Sources, ((GH_Param<T>) ((GH_Attributes<ValueSet<T>>) this).Owner).WireDisplay);
      ((GH_Attributes<ValueSet<T>>) this).Render(canvas, graphics, channel);
    }

    private void RenderItem(
      ValueSet<T>.ListItem item,
      Graphics graphics,
      SizeF itemSize,
      (Brush Brush, StringFormat Format) name,
      (Brush Brush, StringFormat Format) typeName,
      int layoutLevel)
    {
      RectangleF layoutRectangle1 = new RectangleF(22f, 1f, itemSize.Width - 22f, (itemSize.Height - 2f) / (float) layoutLevel);
      string s = item.Name;
      switch (s)
      {
        case null:
          s = "<null>";
          name.Brush = Brushes.LightGray;
          break;
        case "":
          s = "<empty>";
          name.Brush = Brushes.LightGray;
          break;
      }
      graphics.DrawString(s, GH_FontServer.StandardAdjusted, name.Brush, layoutRectangle1, name.Format);
      if (layoutLevel <= 1)
        return;
      RectangleF layoutRectangle2 = new RectangleF()
      {
        X = layoutRectangle1.X,
        Y = layoutRectangle1.Y + 16f,
        Width = layoutRectangle1.Width,
        Height = layoutRectangle1.Height
      };
      graphics.DrawString(item.Value.TypeName, ValueSet<T>.ResizableAttributes.TypeNameFont, typeName.Brush, layoutRectangle2, typeName.Format);
    }

    public static void RenderCheckMark(Graphics graphics, RectangleF bounds, Color color)
    {
      int x = (int) ((double) bounds.X + 0.5 * (double) bounds.Width) - 2;
      int y = (int) ((double) bounds.Y + 0.5 * (double) bounds.Height);
      PointF[] points = new PointF[6]
      {
        new PointF((float) x, (float) y),
        new PointF((float) x - 3.5f, (float) y - 3.5f),
        new PointF((float) x - 6.5f, (float) y - 0.5f),
        new PointF((float) x, (float) y + 6f),
        new PointF((float) x + 9.5f, (float) y - 3.5f),
        new PointF((float) x + 6.5f, (float) y - 6.5f)
      };
      using (Pen pen = new Pen(color, 1f))
      {
        pen.LineJoin = LineJoin.Round;
        graphics.FillPolygon((Brush) new SolidBrush(Color.FromArgb(150, color)), points);
        graphics.DrawPolygon(pen, points);
      }
    }

    private void RenderScrollBar(GH_Canvas canvas, Graphics graphics, Color color)
    {
      if (((GH_Attributes<ValueSet<T>>) this).Owner.ListItems.Count * this.ItemHeight <= 0)
        return;
      Rectangle scrollerBounds = this.ScrollerBounds;
      if (scrollerBounds.IsEmpty)
        return;
      using (Pen pen = new Pen(Color.FromArgb(Math.Min(GH_Canvas.ZoomFadeMedium, 100), color), 8f)
      {
        StartCap = LineCap.Round,
        EndCap = LineCap.Round
      })
      {
        PointF pt1 = new PointF((float) (scrollerBounds.X + scrollerBounds.Width / 2), (float) (scrollerBounds.Top + 5));
        PointF pt2 = new PointF((float) (scrollerBounds.X + scrollerBounds.Width / 2), (float) (scrollerBounds.Bottom - 5));
        graphics.DrawLine(pen, pt1, pt2);
      }
    }

    public override GH_ObjectResponse RespondToMouseDown(GH_Canvas canvas, GH_CanvasMouseEvent e)
    {
      if ((double) canvas.Viewport.Zoom >= (double) GH_Viewport.ZoomDefault * 0.60000002384185791)
      {
        Point pt = new Point((int) e.CanvasLocation.X, (int) e.CanvasLocation.Y);
        if (e.Button == MouseButtons.Left)
        {
          RectangleF rectangleF;
          ref RectangleF local1 = ref rectangleF;
          double x1 = (double) ((GH_Attributes<ValueSet<T>>) this).Bounds.X + (double) base.SizingBorders.Left;
          double y1 = (double) ((GH_Attributes<ValueSet<T>>) this).Bounds.Y + (double) base.SizingBorders.Top;
          RectangleF bounds = ((GH_Attributes<ValueSet<T>>) this).Bounds;
          double width1 = (double) bounds.Width;
          Padding sizingBorders = base.SizingBorders;
          double horizontal = (double) sizingBorders.Horizontal;
          double width2 = width1 - horizontal;
          bounds = ((GH_Attributes<ValueSet<T>>) this).Bounds;
          double height1 = (double) bounds.Height;
          sizingBorders = base.SizingBorders;
          double vertical = (double) sizingBorders.Vertical;
          double height2 = height1 - vertical;
          local1 = new RectangleF((float) x1, (float) y1, (float) width2, (float) height2);
          if (rectangleF.Contains(e.CanvasLocation))
          {
            if (this.ScrollerBounds.Contains(pt))
            {
              this.ActiveScrollMode = ValueSet<T>.ResizableAttributes.ScrollMode.Scrolling;
              this.ScrollingY = e.CanvasY;
              this.Scrolling = this.ScrollRatio;
              return (GH_ObjectResponse) 1;
            }
            if (this.ListBounds.Contains(pt) && (double) canvas.Viewport.Zoom >= (double) GH_Viewport.ZoomDefault * 0.800000011920929)
            {
              if (((GH_Attributes<ValueSet<T>>) this).Owner.ListItems.Count > 0)
              {
                PointF canvasLocation = e.CanvasLocation;
                Rectangle rectangle = this.ScrollerBounds;
                if (!rectangle.IsEmpty)
                {
                  ref PointF local2 = ref canvasLocation;
                  double y2 = (double) local2.Y;
                  int num1 = ((GH_Attributes<ValueSet<T>>) this).Owner.ListItems.Count * this.ItemHeight;
                  rectangle = this.ListBounds;
                  int height3 = rectangle.Height;
                  double num2 = (double) (num1 - height3) * (double) this.ScrollRatio;
                  local2.Y = (float) (y2 + num2);
                }
                bool flag1 = (Control.ModifierKeys & Keys.Control) != 0;
                bool flag2 = (Control.ModifierKeys & Keys.Shift) != 0;
                int val1 = 0;
                bool flag3 = this.LastItemIndex < ((GH_Attributes<ValueSet<T>>) this).Owner.ListItems.Count && ((GH_Attributes<ValueSet<T>>) this).Owner.ListItems[this.LastItemIndex].Selected;
                for (int index = 0; index < ((GH_Attributes<ValueSet<T>>) this).Owner.ListItems.Count; ++index)
                {
                  if (((GH_Attributes<ValueSet<T>>) this).Owner.ListItems[index].BoxName.Contains(canvasLocation))
                  {
                    ValueSet<T>.ListItem listItem = ((GH_Attributes<ValueSet<T>>) this).Owner.ListItems[index];
                    listItem.Selected = !listItem.Selected;
                    val1 = index;
                  }
                  else if (!flag1)
                    ((GH_Attributes<ValueSet<T>>) this).Owner.ListItems[index].Selected = false;
                }
                if (flag2)
                {
                  int num3 = Math.Min(val1, this.LastItemIndex);
                  int num4 = Math.Max(val1, this.LastItemIndex);
                  for (int index = num3; index <= num4; ++index)
                    ((GH_Attributes<ValueSet<T>>) this).Owner.ListItems[index].Selected = flag3;
                }
                this.LastItemIndex = val1;
                ((GH_Attributes<ValueSet<T>>) this).Owner.ResetPersistentData(((GH_Attributes<ValueSet<T>>) this).Owner.SelectedItems.Select<ValueSet<T>.ListItem, T>((Func<ValueSet<T>.ListItem, T>) (x => x.Value)), "Change selection");
              }
              return (GH_ObjectResponse) 3;
            }
          }
        }
        if (e.Button == MouseButtons.Right && this.ListBounds.Contains(pt) && Control.ModifierKeys.HasFlag((Enum) Keys.Shift))
        {
          this.ActiveScrollMode = ValueSet<T>.ResizableAttributes.ScrollMode.Panning;
          Instances.CursorServer.AttachCursor((Control) canvas, "GH_HandPan");
          this.ScrollingY = e.CanvasY;
          this.Scrolling = this.ScrollRatio;
          return (GH_ObjectResponse) 1;
        }
      }
      return base.RespondToMouseDown(canvas, e);
    }

    public override GH_ObjectResponse RespondToMouseUp(GH_Canvas canvas, GH_CanvasMouseEvent e)
    {
      if (this.ActiveScrollMode == ValueSet<T>.ResizableAttributes.ScrollMode.None)
        return base.RespondToMouseUp(canvas, e);
      this.ActiveScrollMode = ValueSet<T>.ResizableAttributes.ScrollMode.None;
      Instances.CursorServer.ResetCursor((Control) canvas);
      this.Scrolling = float.NaN;
      this.ScrollingY = float.NaN;
      return (GH_ObjectResponse) 2;
    }

    public override GH_ObjectResponse RespondToMouseMove(GH_Canvas canvas, GH_CanvasMouseEvent e)
    {
      if (this.ActiveScrollMode == ValueSet<T>.ResizableAttributes.ScrollMode.None)
        return base.RespondToMouseMove(canvas, e);
      if (!float.IsNaN(this.Scrolling))
      {
        this.ScrollRatio = Math.Max(0.0f, Math.Min(this.Scrolling + (float) (((double) e.CanvasY - (double) this.ScrollingY) / (this.ActiveScrollMode == ValueSet<T>.ResizableAttributes.ScrollMode.Scrolling ? (double) (this.ListBounds.Height - this.ScrollerBounds.Height) : (double) -(((GH_Attributes<ValueSet<T>>) this).Owner.ListItems.Count * this.ItemHeight - this.ListBounds.Height))), 1f));
        ((GH_Attributes<ValueSet<T>>) this).ExpireLayout();
        ((Control) canvas).Refresh();
      }
      return (GH_ObjectResponse) 3;
    }

    public override GH_ObjectResponse RespondToMouseDoubleClick(
      GH_Canvas canvas,
      GH_CanvasMouseEvent e)
    {
      if ((double) canvas.Viewport.Zoom >= (double) GH_Viewport.ZoomDefault * 0.60000002384185791 && e.Button == MouseButtons.Left)
      {
        RectangleF rectangleF;
        ref RectangleF local = ref rectangleF;
        double x = (double) ((GH_Attributes<ValueSet<T>>) this).Bounds.X + (double) base.SizingBorders.Left;
        RectangleF bounds = ((GH_Attributes<ValueSet<T>>) this).Bounds;
        double y = (double) bounds.Y + (double) base.SizingBorders.Top;
        bounds = ((GH_Attributes<ValueSet<T>>) this).Bounds;
        double width = (double) bounds.Width - (double) base.SizingBorders.Horizontal;
        bounds = ((GH_Attributes<ValueSet<T>>) this).Bounds;
        double height = (double) bounds.Height - (double) base.SizingBorders.Vertical;
        local = new RectangleF((float) x, (float) y, (float) width, (float) height);
        if (rectangleF.Contains(e.CanvasLocation) && this.CaptionBounds.Contains(new Point((int) e.CanvasLocation.X, (int) e.CanvasLocation.Y)))
        {
          new ValueSet<T>.ResizableAttributes.SearchInputBox(this).ShowTextInputBox((Control) canvas, ((GH_Attributes<ValueSet<T>>) this).Owner.SearchPattern, true, true, canvas.Viewport.XFormMatrix((GH_Viewport.GH_DisplayMatrix) 0));
          return (GH_ObjectResponse) 3;
        }
      }
      return (GH_ObjectResponse) 0;
    }

    public override GH_ObjectResponse RespondToKeyDown(GH_Canvas sender, KeyEventArgs e)
    {
      return ((GH_Attributes<ValueSet<T>>) this).RespondToKeyDown(sender, e);
    }

    private enum ScrollMode
    {
      None,
      Scrolling,
      Panning,
    }

    private class SearchInputBox : GH_TextBoxInputBase
    {
      private readonly ValueSet<T>.ResizableAttributes ParentAttributes;

      public SearchInputBox(ValueSet<T>.ResizableAttributes parentAttributes)
      {
        this.ParentAttributes = parentAttributes;
        Rectangle captionBounds = parentAttributes.CaptionBounds;
        captionBounds.X += 2;
        captionBounds.Width -= 4;
        ++captionBounds.Y;
        captionBounds.Height -= 2;
        this.Bounds = captionBounds;
        this.Font = GH_FontServer.StandardAdjusted;
      }

      protected override void HandleTextInputAccepted(string text)
      {
        this.ParentAttributes.ScrollRatio = 0.0f;
        if (((GH_Attributes<ValueSet<T>>) this.ParentAttributes).Owner.SearchPattern == text)
        {
          ((GH_DocumentObject) ((GH_Attributes<ValueSet<T>>) this.ParentAttributes).Owner).OnDisplayExpired(true);
        }
        else
        {
          ((GH_DocumentObject) ((GH_Attributes<ValueSet<T>>) this.ParentAttributes).Owner).RecordUndoEvent("Set Search Pattern");
          ((GH_Attributes<ValueSet<T>>) this.ParentAttributes).Owner.SearchPattern = text;
          ((GH_DocumentObject) ((GH_Attributes<ValueSet<T>>) this.ParentAttributes).Owner).OnObjectChanged((GH_ObjectEventType) int.MaxValue);
          ((GH_DocumentObject) ((GH_Attributes<ValueSet<T>>) this.ParentAttributes).Owner).ExpireSolution(true);
        }
      }
    }
  }
}
