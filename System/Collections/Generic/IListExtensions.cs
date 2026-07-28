
#nullable disable
namespace System.Collections.Generic;

internal static class IListExtensions
{
  public static T ElementAtOrLast<T>(this IList<T> list, int index)
  {
    int count = list.Count;
    if (index < count)
      return list[index];
    return count != 0 ? list[count - 1] : default (T);
  }
}
