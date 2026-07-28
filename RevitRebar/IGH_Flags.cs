
#nullable disable
namespace RevitRebar;

public interface IGH_Flags
{
  bool HasFlag(IGH_Flags flag);

  void SetFlag(IGH_Flags flag, bool value);
}
