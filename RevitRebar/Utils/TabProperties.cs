
using Autodesk.Revit.DB;
using Grasshopper;
using Grasshopper.Kernel;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;

#nullable disable
namespace RevitRebar.Utils;

// TEMPORARY DIAGNOSTICS: writes plugin load progress to %TEMP%\RevitRebar.log.
// Remove (or leave - it is cheap and silent) once the plugin shows up reliably.
internal static class DebugLog
{
  private static readonly string LogPath = Path.Combine(Path.GetTempPath(), "RevitRebar.log");

  public static void Write(string message)
  {
    try
    {
      File.AppendAllText(LogPath, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff") + "  " + message + Environment.NewLine);
    }
    catch
    {
    }
  }
}

public class TabProperties : GH_AssemblyPriority
{
  public override GH_LoadingInstruction PriorityLoad()
  {
    DebugLog.Write("PriorityLoad: start");
    try
    {
      this.EnsureDependencyLoaded("RhinoInside.Revit.GH", "RhinoInside.Revit.GH.gha");
      AppDomain.CurrentDomain.AssemblyResolve += new ResolveEventHandler(this.AssemblyResolveHandler);
      GH_ComponentServer componentServer = Instances.ComponentServer;
      // "RevitRebar" is the Grasshopper tab (category) the components register under.
      componentServer.AddCategoryShortName("RevitRebar", "RRebar");
      componentServer.AddCategorySymbolName("RevitRebar", 'R');
      DebugLog.Write("PriorityLoad: done");
      return (GH_LoadingInstruction) 0;
    }
    catch (Exception ex)
    {
      DebugLog.Write("PriorityLoad: EXCEPTION " + ex);
      return (GH_LoadingInstruction) 0;
    }
  }

  private Assembly AssemblyResolveHandler(object sender, ResolveEventArgs args)
  {
    string assemblyName = new AssemblyName(args.Name).Name + ".dll";
    Assembly executingAssembly = Assembly.GetExecutingAssembly();
    string name = ((IEnumerable<string>) executingAssembly.GetManifestResourceNames()).FirstOrDefault<string>((Func<string, bool>) (rn => rn.EndsWith(assemblyName, StringComparison.OrdinalIgnoreCase)));
    if (name == null)
      return (Assembly) null;
    using (Stream manifestResourceStream = executingAssembly.GetManifestResourceStream(name))
    {
      if (manifestResourceStream == null)
        return (Assembly) null;
      try
      {
        string str = Path.Combine(Path.GetTempPath(), assemblyName);
        using (FileStream destination = new FileStream(str, FileMode.Create, FileAccess.Write))
          manifestResourceStream.CopyTo((Stream) destination);
        return Assembly.LoadFrom(str);
      }
      catch
      {
        manifestResourceStream.Position = 0L;
        byte[] numArray = new byte[manifestResourceStream.Length];
        manifestResourceStream.Read(numArray, 0, numArray.Length);
        return Assembly.Load(numArray);
      }
    }
  }

  private void EnsureDependencyLoaded(string pluginName, string ghaFileName)
  {
    if (((IEnumerable<Assembly>) AppDomain.CurrentDomain.GetAssemblies()).Any<Assembly>((Func<Assembly, bool>) (a => a.GetName().Name.Equals(pluginName, StringComparison.OrdinalIgnoreCase))))
      return;

    // Revit 2026 note: this originally hardcoded the Revit year "2025", which would
    // silently fail to find Rhino.Inside.Revit on any other Revit version (2026 included).
    // Resolve the running Revit's year from the already-loaded RevitAPI assembly instead,
    // and probe both the current (ProgramData\...\Addins\<year>\...) and legacy
    // (AppData\...\<year>\...\R8\...) Rhino.Inside.Revit install layouts.
    string revitVersion = TabProperties.GetRevitVersionYear() ?? "2026";
    string programData = Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData);
    string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
    string[] candidates = new string[4]
    {
      // Rhino.Inside.Revit v1.36+ keeps the Grasshopper assembly in an R8\ (Rhino 8)
      // subfolder; older versions kept it flat. Probe ProgramData (all-users install)
      // first, then AppData (per-user install), new layout before legacy.
      Path.Combine(programData, "Autodesk", "Revit", "Addins", revitVersion, "RhinoInside.Revit", "R8", ghaFileName),
      Path.Combine(programData, "Autodesk", "Revit", "Addins", revitVersion, "RhinoInside.Revit", ghaFileName),
      Path.Combine(appData, "Autodesk", "Revit", "Addins", revitVersion, "RhinoInside.Revit", "R8", ghaFileName),
      Path.Combine(appData, "Autodesk", "Revit", "Addins", revitVersion, "RhinoInside.Revit", ghaFileName)
    };
    string str = candidates.FirstOrDefault<string>((Func<string, bool>) File.Exists);
    if (str == null)
      return;
    try
    {
      Assembly.LoadFrom(str);
    }
    catch (Exception)
    {
    }
  }

  private static string GetRevitVersionYear()
  {
    try
    {
      int major = typeof (Document).Assembly.GetName().Version.Major;
      return (2000 + major).ToString();
    }
    catch
    {
      return null;
    }
  }
}
