
using System.Collections.Generic;

#nullable disable
namespace Grasshopper.Kernel;

internal interface IGH_ConvertibleParam
{
  IEnumerable<string> ConvertsTo { get; }
}
