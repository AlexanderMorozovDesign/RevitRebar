
using CreateRefPlane.Properties;
using GH_IO;
using Grasshopper;
using Grasshopper.Kernel;
using Grasshopper.Kernel.Types;
using Grasshopper.Special;
using RhinoInside.Revit.GH.Parameters;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Reflection;

#nullable enable
namespace RevitRebar;

[EditorBrowsable(EditorBrowsableState.Never)]
public abstract class GH_Enum : 
  GH_Integer,
  IGH_Goo,
  GH_ISerializable,
  IGH_Enumerate,
  IGH_ItemDescription,
  IFormattable,
  IComparable,
  IComparable<
  #nullable disable
  GH_Enum>,
  IEquatable<GH_Enum>
{
  private static readonly Dictionary<Type, (Type Param, Type Goo)> EnumTypes = GH_Enum.LookForEnums(Assembly.GetExecutingAssembly());

  protected GH_Enum()
  {
  }

  protected GH_Enum(int value)
    : base(value)
  {
  }

  public override bool IsValid
  {
    get
    {
      return Enum.IsDefined(this.UnderlyingEnumType, (object) ((GH_Goo<int>) this).Value) || this.UnderlyingEnumType.GetCustomAttribute<FlagsAttribute>() != null;
    }
  }

  public virtual bool IsEmpty => false;

  public abstract Type UnderlyingEnumType { get; }

  public override IGH_Goo Duplicate() => (IGH_Goo) ((object) this).MemberwiseClone();

  private static Dictionary<Type, (Type Param, Type Goo)> LookForEnums(Assembly assembly)
  {
    Dictionary<Type, (Type, Type)> dictionary = new Dictionary<Type, (Type, Type)>();
    foreach (Type type1 in assembly.ExportedTypes.Where<Type>((Func<Type, bool>) (x => typeof (IGH_Enumerate).IsAssignableFrom(x))))
    {
      if (!type1.IsAbstract)
      {
        bool flag = false;
        for (Type type2 = type1; type2 != typeof (object); type2 = type2.BaseType)
        {
          if (type2.IsConstructedGenericType)
          {
            Type genericArgument = type2.GetGenericArguments()[0];
            foreach (Type type3 in assembly.ExportedTypes.Where<Type>((Func<Type, bool>) (x => ((IEnumerable<Type>) x.GetInterfaces()).Contains<Type>(typeof (IGH_Param)))))
            {
              if (type3.IsClass)
              {
                for (Type type4 = type3; type4 != typeof (GH_ActiveObject); type4 = type4.BaseType)
                {
                  if (type4.IsConstructedGenericType && type4.GetGenericTypeDefinition() == typeof (Param_Enum<>) && type4.GetGenericArguments()[0] == type1)
                  {
                    dictionary.Add(genericArgument, (type3, type1));
                    flag = true;
                    break;
                  }
                }
                if (flag)
                  break;
              }
            }
            if (!flag)
            {
              dictionary.Add(genericArgument, (typeof (Param_Enum<>).MakeGenericType(type1), type1));
              flag = true;
            }
          }
          if (flag)
            break;
        }
      }
    }
    foreach (KeyValuePair<Type, (Type, Type)> keyValuePair in dictionary)
    {
      if (keyValuePair.Value.Item1.IsGenericType)
      {
        IGH_ObjectProxy instance = Activator.CreateInstance(keyValuePair.Value.Item1) as IGH_ObjectProxy;
        if (!Instances.ComponentServer.IsObjectCached(instance.Guid))
          Instances.ComponentServer.AddProxy(instance);
      }
    }
    return dictionary;
  }

  public static bool TryGetParamTypes(Type type, out (Type Param, Type Goo) paramTypes)
  {
    return GH_Enum.EnumTypes.TryGetValue(type, out paramTypes);
  }

  string IGH_Goo.ToString()
  {
    return $"{((GH_Goo<int>) this).TypeName} : {this.Text} : {((GH_Goo<int>) this).Value}";
  }

  public virtual string Text
  {
    get
    {
      if (!((GH_Goo<int>) this).IsValid)
        return "<invalid>";
      return this.IsEmpty ? "<empty>" : this.ToString((string) null, (IFormatProvider) CultureInfo.CurrentUICulture);
    }
  }

  public static IReadOnlyDictionary<int, string> GetNamedValues(Type enumType)
  {
    return enumType.IsSubclassOf(typeof (GH_Enum)) ? enumType.GetProperty("NamedValues", BindingFlags.Static | BindingFlags.Public | BindingFlags.FlattenHierarchy, (Binder) null, typeof (IReadOnlyDictionary<int, string>), Type.EmptyTypes, (ParameterModifier[]) null).GetValue((object) null) as IReadOnlyDictionary<int, string> : throw new ArgumentException("enumType must be a subclass of " + typeof (GH_Enum).FullName, nameof (enumType));
  }

  public static GH_Enum FromString(Type enumType, string name)
  {
    if ((object) enumType == null)
      throw new ArgumentNullException(nameof (enumType));
    if (!enumType.IsSubclassOf(typeof (GH_Enum)))
      throw new ArgumentException("enumType must be a subclass of " + typeof (GH_Enum).FullName, nameof (enumType));
    if (name == null)
      return (GH_Enum) null;
    if (name == string.Empty)
    {
      GH_Enum instance = Activator.CreateInstance(enumType) as GH_Enum;
      return instance.IsEmpty ? instance : throw new ArgumentException(nameof (name));
    }
    GH_Enum instance1 = Activator.CreateInstance(enumType) as GH_Enum;
    ((GH_Goo<int>) instance1).Value = (int) Enum.Parse(instance1.UnderlyingEnumType, name);
    return instance1;
  }

  public static GH_Enum FromInt32(Type enumType, int value)
  {
    if ((object) enumType == null)
      throw new ArgumentNullException(nameof (enumType));
    GH_Enum ghEnum = enumType.IsSubclassOf(typeof (GH_Enum)) ? Activator.CreateInstance(enumType) as GH_Enum : throw new ArgumentException("enumType must be a subclass of " + typeof (GH_Enum).FullName, nameof (enumType));
    ((GH_Goo<int>) ghEnum).Value = value;
    return ((GH_Goo<int>) ghEnum).IsValid ? ghEnum : throw new ArgumentException(nameof (value));
  }

  public static GH_Enum FromDouble(Type enumType, double value)
  {
    if ((object) enumType == null)
      throw new ArgumentNullException(nameof (enumType));
    GH_Enum ghEnum = enumType.IsSubclassOf(typeof (GH_Enum)) ? Activator.CreateInstance(enumType) as GH_Enum : throw new ArgumentException("enumType must be a subclass of " + typeof (GH_Enum).FullName, nameof (enumType));
    if (double.IsNaN(value))
    {
      if (ghEnum.IsEmpty)
        return ghEnum;
    }
    else
    {
      try
      {
        ((GH_Goo<int>) ghEnum).Value = Convert.ToInt32(value);
        if (((GH_Goo<int>) ghEnum).IsValid)
          return ghEnum;
      }
      catch (OverflowException ex)
      {
      }
    }
    throw new ArgumentException(nameof (value));
  }

  public override bool CastFrom(object source)
  {
    switch (source)
    {
      case GH_Integer ghInteger:
        source = (object) ((GH_Goo<int>) ghInteger).Value;
        break;
      case GH_Number ghNumber:
        source = (object) ((GH_Goo<double>) ghNumber).Value;
        break;
      case GH_String ghString:
        source = (object) ((GH_Goo<string>) ghString).Value;
        break;
    }
    try
    {
      GH_Enum ghEnum;
      switch (source)
      {
        case int num1:
          ghEnum = GH_Enum.FromInt32(((object) this).GetType(), num1);
          break;
        case double num2:
          ghEnum = GH_Enum.FromDouble(((object) this).GetType(), num2);
          break;
        case string name:
          ghEnum = GH_Enum.FromString(((object) this).GetType(), name);
          break;
        default:
          return base.CastFrom(source);
      }
      ((GH_Goo<int>) this).Value = ((GH_Goo<int>) ghEnum).Value;
      return true;
    }
    catch (ArgumentException ex)
    {
      return false;
    }
  }

  public override IGH_GooProxy EmitProxy() => (IGH_GooProxy) new GH_Enum.Proxy(this);

  Bitmap IGH_ItemDescription.GetTypeIcon(Size size) => Resources.UnknownIcon;

  string IGH_ItemDescription.Name => this.Text;

  string IGH_ItemDescription.Identity => ((GH_Goo<int>) this).Value.ToString("D");

  string IGH_ItemDescription.Description => ((GH_Goo<int>) this).TypeDescription;

  public override int GetHashCode() => ((GH_Goo<int>) this).Value.GetHashCode();

  public override string ToString()
  {
    return this.ToString((string) null, (IFormatProvider) CultureInfo.CurrentCulture);
  }

  public string ToString(string format, IFormatProvider formatProvider)
  {
    if (string.IsNullOrEmpty(format))
      format = "G";
    if (format.ToUpper() == "G" && formatProvider is CultureInfo cultureInfo && !cultureInfo.Equals((object) CultureInfo.InvariantCulture))
    {
      if (this.IsEmpty)
        return string.Empty;
      if (!((GH_Goo<int>) this).IsValid)
        return (string) null;
      if (this.UnderlyingEnumType.GetCustomAttribute<FlagsAttribute>() != null)
        return ((GH_Goo<int>) this).ScriptVariable().ToString();
      try
      {
        return GH_Enum.GetNamedValues(((object) this).GetType())[((GH_Goo<int>) this).Value];
      }
      catch (KeyNotFoundException ex)
      {
        return $"#{((GH_Goo<int>) this).Value:D}";
      }
    }
    else
    {
      object obj = ((GH_Goo<int>) this).ScriptVariable();
      if (obj is IFormattable formattable)
        return formattable.ToString(format, formatProvider);
      return obj?.ToString();
    }
  }

  public static bool TryParse<T>(string value, out T result) where T : GH_Enum
  {
    return GH_Enum.TryParse<T>(value, (IFormatProvider) CultureInfo.CurrentCulture, out result);
  }

  public static bool TryParse<T>(string value, IFormatProvider formatProvider, out T result) where T : GH_Enum
  {
    if (value == null)
    {
      result = default (T);
      return false;
    }
    if (value == string.Empty)
    {
      result = Activator.CreateInstance(typeof (T)) as T;
      if (!result.IsEmpty)
        throw new ArgumentException(nameof (value));
      return true;
    }
    if (formatProvider is CultureInfo cultureInfo && !cultureInfo.Equals((object) CultureInfo.InvariantCulture))
    {
      if (value[0] == '#')
      {
        result = Activator.CreateInstance(typeof (T)) as T;
        ((GH_Goo<int>) (object) result).Value = (int) Enum.Parse(result.UnderlyingEnumType, value.Substring(1));
        return true;
      }
      int num;
      if (!GH_Enum.GetNamedValues(typeof (T)).ToDictionary<KeyValuePair<int, string>, string, int>((Func<KeyValuePair<int, string>, string>) (x => x.Value), (Func<KeyValuePair<int, string>, int>) (x => x.Key)).TryGetValue(value, out num))
        throw new ArgumentException($"'{value}' is not one of the named constants defined for the type {typeof (T)}", nameof (value));
      result = Activator.CreateInstance(typeof (T)) as T;
      result.Value = num;
      return true;
    }
    result = Activator.CreateInstance(typeof (T)) as T;
    ((GH_Goo<int>) (object) result).Value = (int) Enum.Parse(result.UnderlyingEnumType, value);
    return true;
  }

  int IComparable.CompareTo(object obj) => ((IComparable<GH_Enum>) this).CompareTo(obj as GH_Enum);

  int IComparable<GH_Enum>.CompareTo(GH_Enum other)
  {
    if (other == null)
      throw new ArgumentNullException(nameof (other));
    if (((object) this).GetType() != ((object) other).GetType())
      throw new ArgumentException("other is not a " + ((object) this).GetType().Name, nameof (other));
    return ((GH_Goo<int>) this).Value - ((GH_Goo<int>) other).Value;
  }

  public override bool Equals(object obj) => obj is GH_Enum other && this.Equals(other);

  public bool Equals(GH_Enum other)
  {
    return ((object) other).GetType() == ((object) this).GetType() && ((GH_Goo<int>) this).Value.Equals(((GH_Goo<int>) other).Value);
  }

  private class Proxy : IGH_GooProxy
  {
    private readonly GH_Enum owner;

    IGH_Goo IGH_GooProxy.ProxyOwner => (IGH_Goo) this.owner;

    bool IGH_GooProxy.IsParsable => true;

    string IGH_GooProxy.UserString { get; set; }

    public Proxy(GH_Enum o)
    {
      this.owner = o;
      ((IGH_GooProxy) this).UserString = this.FormatInstance();
    }

    public void Construct()
    {
    }

    public string FormatInstance()
    {
      return Enum.Format(this.owner.UnderlyingEnumType, (object) ((GH_Goo<int>) this.owner).Value, "G");
    }

    public bool FromString(string str)
    {
      return Enum.TryParse<int>(str, out ((GH_Goo<int>) this.owner).m_value);
    }

    public string MutateString(string str) => str.Trim();

    public override string ToString() => this.Text;

    public bool Valid => ((GH_Goo<int>) this.owner).IsValid;

    public Type Type => this.owner.UnderlyingEnumType;

    public string Text => this.owner.Text;
  }
}
