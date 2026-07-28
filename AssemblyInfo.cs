using System.Reflection;

// NOTE (Revit 2026 / net8.0-windows migration):
// - [assembly: System.Runtime.CompilerServices.Extension] was removed: the C# compiler
//   emits this attribute automatically as soon as the assembly contains any extension
//   method (this project has plenty). Declaring it explicitly causes CS1112.
// - [assembly: TargetPlatform("Windows7.0")] / [assembly: SupportedOSPlatform("Windows7.0")]
//   were removed: under net8.0-windows the SDK generates the equivalent attributes for
//   you (driven by the "-windows" suffix of <TargetFramework>).
[assembly: AssemblyCompany("AlexM")]
[assembly: AssemblyConfiguration("Release")]
[assembly: AssemblyDescription("Grasshopper components for creating Revit rebar via Rhino.Inside.Revit")]
[assembly: AssemblyFileVersion("1.0.0.0")]
[assembly: AssemblyInformationalVersion("1.0.0")]
[assembly: AssemblyProduct("RevitRebar")]
[assembly: AssemblyTitle("RevitRebar")]
[assembly: AssemblyVersion("1.0.0.0")]
