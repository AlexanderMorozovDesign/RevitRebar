
using Grasshopper.Kernel;
using Grasshopper.Kernel.Types;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

#nullable disable
namespace RevitRebar;

public static class GH_Enumerate
{
  public static IEnumerable<T> GetValues<T>() where T : new()
  {
    Type type = typeof (T);
    if (!typeof (IGH_Enumerate).IsAssignableFrom(typeof (T)))
      throw new ArgumentException($"{type} does not implement interface {typeof (IGH_Enumerate)}", nameof (T));
    PropertyInfo property = type.GetProperty("EnumValues", BindingFlags.Static | BindingFlags.Public | BindingFlags.FlattenHierarchy, (Binder) null, typeof (IEnumerable<T>), Type.EmptyTypes, (ParameterModifier[]) null);
    if (property != (PropertyInfo) null)
      return (IEnumerable<T>) property?.GetValue((object) null);
    return typeof (GH_Enum).IsAssignableFrom(typeof (T)) ? (IEnumerable<T>) GH_Enum.GetNamedValues(typeof (T)).Keys.Select<int, T>((Func<int, T>) (x =>
    {
      T values = new T();
      ((GH_Goo<int>) ((object) values as GH_Enum)).Value = x;
      return values;
    })).ToArray<T>() : (IEnumerable<T>) null;
  }

  internal static IGH_ActiveObject CreatePickerObject<T>()
  {
    Type type1 = typeof (T);
    if (!typeof (IGH_Enumerate).IsAssignableFrom(typeof (T)))
      throw new ArgumentException($"{type1.Name} does not implement interface {typeof (IGH_Enumerate).FullName}", nameof (T));
    PropertyInfo property = type1.GetProperty("PickerObjectType", BindingFlags.Static | BindingFlags.Public | BindingFlags.FlattenHierarchy, (Binder) null, typeof (Type), Type.EmptyTypes, (ParameterModifier[]) null);
    if ((object) property != null)
    {
      Type type2 = property.GetValue((object) null) as Type;
      if ((object) type2 != null)
        return Activator.CreateInstance(type2) as IGH_ActiveObject;
    }
    return (IGH_ActiveObject) null;
  }
}
