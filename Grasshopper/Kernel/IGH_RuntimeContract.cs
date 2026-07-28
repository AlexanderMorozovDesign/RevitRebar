
#nullable disable
namespace Grasshopper.Kernel;

internal interface IGH_RuntimeContract
{
  bool RequiresFailed(IGH_DataAccess access, int index, object value, string message = null);
}
