
#nullable disable
namespace System.Collections.Generic;

internal static class ListExtensions
{
  public static void AddRange<T>(this List<T> list, IEnumerable<T> collection, int collectionCount)
  {
    if (list.Capacity < list.Count + collectionCount)
      list.Capacity = list.Count + collectionCount;
    list.AddRange(collection);
  }
}
