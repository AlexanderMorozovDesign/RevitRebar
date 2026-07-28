
using Grasshopper.Kernel.Data;
using Grasshopper.Kernel.Types;
using Microsoft.CSharp.RuntimeBinder;
using Rhino.Geometry;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

#nullable disable
namespace Grasshopper.Special;

[StructLayout(LayoutKind.Sequential, Size = 1)]
internal struct GooEqualityComparer : IEqualityComparer<IGH_Goo>
{
  private static bool IsEquatable(Type type)
  {
    return (object) type != null && ((IEnumerable<Type>) type.GetInterfaces()).Any<Type>((Func<Type, bool>) (i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof (IEquatable<>)));
  }

  public static bool IsEquatable(IGH_Goo goo)
  {
    if (!GooEqualityComparer.IsEquatable(goo?.GetType()))
    {
      object obj1;
      switch (goo)
      {
        case IGH_GeometricGoo _:
        case IGH_QuickCast _:
        case GH_StructurePath _:
        case GH_Culture _:
        case IComparable _:
          goto label_9;
        case null:
          obj1 = (object) null;
          break;
        default:
          obj1 = goo.ScriptVariable();
          break;
      }
      object obj2 = obj1;
      if (obj2 == null)
        return false;
      return GooEqualityComparer.IsEquatable(obj2.GetType()) || obj2 is IComparable || obj2 is ValueType;
    }
label_9:
    return true;
  }

  public bool Equals(IGH_Goo x, IGH_Goo y)
  {
    if (x == y)
      return true;
    if (x == null || y == null)
      return false;
    Type type1 = x.GetType();
    if ((object) type1 != null)
    {
      Type type2 = y.GetType();
      if ((object) type2 != null && type1 == type2)
      {
        if (GooEqualityComparer.IsEquatable(type1))
        {
          // Original code used `dynamic` dispatch here (compiled to a CallSite/Binder
          // pair the decompiler could not reconstruct as valid C#); this is the
          // functional equivalent: resolve the strongly-typed IEquatable<T>.Equals
          // overload at runtime and convert the result to bool.
          dynamic dx = (object) x;
          dynamic dy = (object) y;
          return (bool) dx.Equals(dy);
        }
        if (x is IGH_GeometricGoo ighGeometricGoo1 && y is IGH_GeometricGoo ighGeometricGoo2)
        {
          if (ighGeometricGoo1.IsReferencedGeometry || ighGeometricGoo2.IsReferencedGeometry)
            return ighGeometricGoo1.ReferenceID == ighGeometricGoo2.ReferenceID;
        }
        else
        {
          if (x is GH_StructurePath ghStructurePath1 && y is GH_StructurePath ghStructurePath2)
            return GH_Path.op_Equality(((GH_Goo<GH_Path>) ghStructurePath1).Value, ((GH_Goo<GH_Path>) ghStructurePath2).Value);
          if (x is GH_Culture ghCulture1 && y is GH_Culture ghCulture2)
            return ((GH_Goo<CultureInfo>) ghCulture1).Value == ((GH_Goo<CultureInfo>) ghCulture2).Value;
        }
        if (x is IGH_QuickCast ighQuickCast1 && y is IGH_QuickCast ighQuickCast2)
          return ighQuickCast1.QC_CompareTo(ighQuickCast2) == 0;
        if (x is IComparable comparable1 && y is IComparable comparable2)
          return comparable1.CompareTo((object) comparable2) == 0;
        object x1 = x.ScriptVariable();
        if (x1 != null)
        {
          object y1 = y.ScriptVariable();
          if (y1 != null)
            return GooEqualityComparer.ScriptVariableEquals(x1, y1);
        }
      }
    }
    return false;
  }

  private static bool ScriptVariableEquals(object x, object y)
  {
    if (x == y)
      return true;
    if (x == null || y == null)
      return false;
    Type type1 = x.GetType();
    Type type2 = y.GetType();
    if (type1 == type2)
    {
      if (x is GeometryBase geometryBase1 && y is GeometryBase geometryBase2)
        return GeometryBase.GeometryEquals(geometryBase1, geometryBase2);
      if (GooEqualityComparer.IsEquatable(type1))
      {
        // See Equals(IGH_Goo, IGH_Goo) above for why this is `dynamic` instead of
        // the decompiler's raw (uncompilable) CallSite/Binder plumbing.
        dynamic dx = x;
        dynamic dy = y;
        return (bool) dx.Equals(dy);
      }
      switch (x)
      {
        case IComparable comparable2 when y is IComparable comparable1:
          return comparable2.CompareTo((object) comparable1) == 0;
        case ValueType valueType2 when y is ValueType valueType1:
          return valueType2.Equals((object) valueType1);
      }
    }
    return false;
  }

  public int GetHashCode(IGH_Goo goo)
  {
    if (goo == null)
      return 0;
    if (GooEqualityComparer.IsEquatable(goo.GetType()))
      return goo.GetHashCode();
    switch (goo)
    {
      case IGH_GeometricGoo ighGeometricGoo when ighGeometricGoo.IsReferencedGeometry:
        return ighGeometricGoo.ReferenceID.GetHashCode();
      case IGH_QuickCast ighQuickCast:
        return ighQuickCast.QC_Hash();
      case GH_StructurePath ghStructurePath:
        return ((GH_Goo<GH_Path>) ghStructurePath).Value.GetHashCode();
      case GH_Culture ghCulture:
        return ((GH_Goo<CultureInfo>) ghCulture).Value.LCID;
      case IComparable comparable1:
        return comparable1.GetHashCode();
      default:
        object obj = goo.ScriptVariable();
        if (obj != null)
        {
          if (GooEqualityComparer.IsEquatable(obj.GetType()))
            return obj.GetHashCode();
          switch (obj)
          {
            case IComparable comparable:
              return comparable.GetHashCode();
            case ValueType valueType:
              return valueType.GetHashCode();
          }
        }
        return 0;
    }
  }
}
