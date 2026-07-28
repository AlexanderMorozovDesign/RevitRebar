
using Grasshopper.Kernel.Types;
using System;
using System.Collections.Generic;
using System.Linq;

#nullable disable
namespace Grasshopper.Kernel;

public static class GH_PersistentParamExtension
{
  public static GH_PersistentParam<T> SetDefaultVale<T>(
    this GH_PersistentParam<T> param,
    object value)
    where T : class, IGH_Goo, new()
  {
    T obj = new T();
    if (!obj.CastFrom(value))
      throw new InvalidCastException();
    param.PersistentData.Clear();
    param.PersistentData.Append(obj);
    return param;
  }

  public static GH_PersistentParam<T> SetDefaultValues<T>(
    this GH_PersistentParam<T> param,
    params object[] value)
    where T : class, IGH_Goo, new()
  {
    IEnumerable<T> objs = ((IEnumerable<object>) value).Select<object, T>((Func<object, T>) (x =>
    {
      T obj = new T();
      return obj.CastFrom(x) ? obj : throw new InvalidCastException();
    }));
    param.PersistentData.Clear();
    param.PersistentData.AppendRange(objs);
    return param;
  }
}
