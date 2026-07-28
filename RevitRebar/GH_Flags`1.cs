
using System;
using System.Reflection;

#nullable disable
namespace RevitRebar;

public abstract class GH_Flags<T> : GH_Enum<T>, IGH_Flags where T : struct, Enum
{
  static GH_Flags()
  {
    if (typeof (T).GetCustomAttribute<FlagsAttribute>() == null)
      throw new InvalidOperationException($"Type {typeof (T)} does not have {"FlagsAttribute"}.");
  }

  public GH_Flags()
  {
  }

  public GH_Flags(T value)
    : base(value)
  {
  }

  public bool HasFlag(IGH_Flags flag)
  {
    return flag is GH_Flags<T> ghFlags ? this.Value.HasFlag((Enum) ghFlags.Value) : throw new InvalidCastException();
  }

  public void SetFlag(IGH_Flags flag, bool value)
  {
    if (!(flag is GH_Flags<T> ghFlags))
      throw new InvalidCastException();
    int num1 = (int) (ValueType) this.Value;
    int num2 = (int) (ValueType) ghFlags.Value;
    this.Value = (T) (ValueType) (value ? num1 | num2 : num1 & ~num2);
  }
}
