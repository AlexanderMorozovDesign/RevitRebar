
using System.Drawing;

#nullable disable
namespace Grasshopper.Special;

internal interface IGH_ItemDescription
{
  Bitmap GetTypeIcon(Size size);

  string Name { get; }

  string Identity { get; }

  string Description { get; }
}
