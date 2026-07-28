
using Grasshopper.Kernel.Types;
using RhinoInside.Revit.GH.Kernel.Attributes;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;

#nullable disable
namespace RevitRebar;

public abstract class GH_Enum<T> : GH_Enum where T : struct, Enum
{
  private static ReadOnlyDictionary<int, string> namedValues;

  public GH_Enum()
  {
  }

  public GH_Enum(T value) => ((GH_Goo<int>) this).m_value = (int) (ValueType) value;

  // `new`, not `override`: base GH_Goo<int>.Value is typed `int`, this is typed `T` -
  // different return type, so it can only hide the base member, not override it.
  public new T Value
  {
    get => (T) (ValueType) ((GH_Goo<int>) this).Value;
    set => ((GH_Goo<int>) this).Value = (int) (ValueType) value;
  }

  public override string TypeName
  {
    get
    {
      return (((object) this).GetType().GetTypeInfo().GetCustomAttribute(typeof (NameAttribute)) is NameAttribute customAttribute ? customAttribute.Name : (string) null) ?? typeof (T).Name;
    }
  }

  public override string TypeDescription
  {
    get
    {
      return (((object) this).GetType().GetTypeInfo().GetCustomAttribute(typeof (DescriptionAttribute)) is DescriptionAttribute customAttribute ? customAttribute.Description : (string) null) ?? $"A {((GH_Goo<int>) this).TypeName} value";
    }
  }

  public sealed override Type UnderlyingEnumType => typeof (T);

  public override bool CastFrom(object source)
  {
    if (!(source is T obj))
      return base.CastFrom(source);
    GH_Enum<T> instance = Activator.CreateInstance(((object) this).GetType()) as GH_Enum<T>;
    instance.Value = obj;
    if (!((GH_Goo<int>) instance).IsValid)
      return false;
    this.Value = instance.Value;
    return true;
  }

  // Decompiler mis-rendered this override as an explicit interface implementation
  // targeting the (non-interface) base class GH_Goo<int>; it is really just an
  // override of the base's generic CastTo<Q> method.
  [PreserveBaseOverrides]
  public override bool CastTo<Q>(ref Q target)
  {
    if (typeof (Q).IsAssignableFrom(typeof (T)))
    {
      target = (Q) (ValueType) this.Value;
      return true;
    }
    if (typeof (Q).IsAssignableFrom(typeof (GH_Integer)))
    {
      target = (Q) new GH_Integer(((GH_Goo<int>) this).Value);
      return true;
    }
    if (!typeof (Q).IsAssignableFrom(typeof (GH_Number)))
      return base.CastTo<Q>(ref target);
    target = (Q) new GH_Number((double) ((GH_Goo<int>) this).Value);
    return true;
  }

  public override object ScriptVariable() => (object) this.Value;

  public static IEnumerable<GH_Enum<T>> EnumValues
  {
    get
    {
      return (IEnumerable<GH_Enum<T>>) new SortedSet<GH_Enum<T>>(((IEnumerable<T>) (Enum.GetValues(typeof (T)) as T[])).Select<T, GH_Enum<T>>((Func<T, GH_Enum<T>>) (x =>
      {
        GH_Enum<T> instance = Activator.CreateInstance<GH_Enum<T>>();
        instance.Value = x;
        return instance;
      })));
    }
  }

  public static IReadOnlyDictionary<int, string> NamedValues
  {
    get
    {
      if (GH_Enum<T>.namedValues == null)
      {
        string[] names = Enum.GetNames(typeof (T));
        int[] values = Enum.GetValues(typeof (T)) as int[];
        Dictionary<int, string> dictionary = new Dictionary<int, string>(values.Length);
        int num = 0;
        foreach (int key in values)
        {
          try
          {
            dictionary.Add(key, names[num++]);
          }
          catch (ArgumentException ex)
          {
          }
        }
        GH_Enum<T>.namedValues = new ReadOnlyDictionary<int, string>((IDictionary<int, string>) dictionary);
      }
      return (IReadOnlyDictionary<int, string>) GH_Enum<T>.namedValues;
    }
  }
}
