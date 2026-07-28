
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;

#nullable disable
namespace RevitRebar;

internal static class EmbeddedAssemblyLoader
{
  public static Assembly LoadEmbeddedDllFromTemp(string dllSimpleName)
  {
    if (!dllSimpleName.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
      dllSimpleName += ".dll";
    Assembly executingAssembly = Assembly.GetExecutingAssembly();
    string name = ((IEnumerable<string>) executingAssembly.GetManifestResourceNames()).FirstOrDefault<string>((Func<string, bool>) (rn => rn.EndsWith(dllSimpleName, StringComparison.OrdinalIgnoreCase)));
    if (name == null)
      throw new FileNotFoundException($"Embedded resource '{dllSimpleName}' not found.");
    using (Stream manifestResourceStream = executingAssembly.GetManifestResourceStream(name))
    {
      if (manifestResourceStream == null)
        throw new FileNotFoundException($"Resource stream '{name}' not found.");
      string str = Path.Combine(Path.GetTempPath(), dllSimpleName);
      using (FileStream destination = new FileStream(str, FileMode.Create, FileAccess.Write))
        manifestResourceStream.CopyTo((Stream) destination);
      return Assembly.LoadFrom(str);
    }
  }
}
