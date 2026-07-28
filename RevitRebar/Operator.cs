
using Microsoft.VisualBasic.CompilerServices;
using RhinoInside.Revit.External.DB.Extensions;
using System.Text.RegularExpressions;

#nullable disable
namespace RevitRebar;

internal static class Operator
{
  public static Operator.CompareMethod CompareMethodFromPattern(string pattern)
  {
    bool not = false;
    return Operator.CompareMethodFromPattern(ref pattern, ref not);
  }

  public static Operator.CompareMethod CompareMethodFromPattern(ref string pattern, ref bool not)
  {
    if (pattern == null)
      return Operator.CompareMethod.Nothing;
    if (pattern == string.Empty)
      return Operator.CompareMethod.Equals;
    switch (pattern[0])
    {
      case ':':
        pattern = pattern.Substring(1);
        return !(pattern == string.Empty) ? Operator.CompareMethod.Wildcard : Operator.CompareMethod.Equals;
      case ';':
        pattern = pattern.Substring(1);
        return !(pattern == string.Empty) ? Operator.CompareMethod.Regex : Operator.CompareMethod.Equals;
      case '<':
        pattern = pattern.Substring(1);
        return !(pattern == string.Empty) ? Operator.CompareMethod.StartsWith : Operator.CompareMethod.Equals;
      case '>':
        pattern = pattern.Substring(1);
        return !(pattern == string.Empty) ? Operator.CompareMethod.EndsWith : Operator.CompareMethod.Equals;
      case '?':
        pattern = pattern.Substring(1);
        return !(pattern == string.Empty) ? Operator.CompareMethod.Contains : Operator.CompareMethod.Equals;
      case '~':
        not = !not;
        pattern = pattern.Substring(1);
        return Operator.CompareMethodFromPattern(ref pattern, ref not);
      default:
        return Operator.CompareMethod.Equals;
    }
  }

  public static bool IsSymbolNameLike(this string source, string pattern)
  {
    if (pattern == null || pattern == source)
      return true;
    bool not = false;
    switch (Operator.CompareMethodFromPattern(ref pattern, ref not))
    {
      case Operator.CompareMethod.Nothing:
        return not;
      case Operator.CompareMethod.Equals:
        return not ^ string.Equals(source, pattern, ElementNaming.ComparisonType);
      case Operator.CompareMethod.StartsWith:
        return not ^ source.StartsWith(pattern, ElementNaming.ComparisonType);
      case Operator.CompareMethod.EndsWith:
        return not ^ source.EndsWith(pattern, ElementNaming.ComparisonType);
      case Operator.CompareMethod.Contains:
        return not ^ source.IndexOf(pattern, ElementNaming.ComparisonType) >= 0;
      case Operator.CompareMethod.Wildcard:
        return not ^ LikeOperator.LikeString(source, pattern, Microsoft.VisualBasic.CompareMethod.Text);
      case Operator.CompareMethod.Regex:
        Regex regex = new Regex(pattern);
        return not ^ regex.IsMatch(source);
      default:
        return false;
    }
  }

  public enum CompareMethod
  {
    Nothing,
    Equals,
    StartsWith,
    EndsWith,
    Contains,
    Wildcard,
    Regex,
  }
}
