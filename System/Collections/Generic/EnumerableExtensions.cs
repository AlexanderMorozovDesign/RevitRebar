
using System.Linq;

#nullable enable
namespace System.Collections.Generic;

internal static class EnumerableExtensions
{
  public static 
  #nullable disable
  IEnumerable<T> As<T>(this IEnumerable values)
  {
    foreach (object obj1 in values)
      yield return !(obj1 is T obj2) ? default (T) : obj2;
  }

  public static T FirstOr<T>(this IEnumerable<T> values, T value)
  {
    if (values is IList<T> objList)
    {
      if (objList.Count > 0)
        return objList[0];
    }
    else
    {
      using (IEnumerator<T> enumerator = values.GetEnumerator())
      {
        if (enumerator.MoveNext())
          return enumerator.Current;
      }
    }
    return value;
  }

  public static IEnumerable<int> IndexOf<T>(this IEnumerable<T> values, T value, int index)
  {
    if (index < 0)
      throw new ArgumentOutOfRangeException(nameof (index), string.Empty);
    if (index > 0)
      values = values.Skip<T>(index);
    foreach (T obj in values)
    {
      if (obj.Equals((object) (T) value))
        yield return index;
      ++index;
    }
  }

  public static IEnumerable<TResult> ZipOrLast<TFirst, TSecond, TResult>(
    this IEnumerable<TFirst> first,
    IEnumerable<TSecond> second,
    Func<TFirst, TSecond, TResult> resultSelector)
  {
    if (first == null)
      throw new ArgumentNullException(nameof (first));
    if (second == null)
      throw new ArgumentNullException(nameof (second));
    if (resultSelector == null)
      throw new ArgumentNullException(nameof (resultSelector));
    using (IEnumerator<TFirst> e1 = first.GetEnumerator())
    {
      IEnumerator<TSecond> e2 = second.GetEnumerator();
      bool next1 = true;
      bool next2 = true;
      TFirst last1 = default (TFirst);
      TSecond last2 = default (TSecond);
      while (((!next1 ? 0 : ((next1 = e1.MoveNext()) ? 1 : 0)) | (!next2 ? 0 : ((next2 = e2.MoveNext()) ? 1 : 0))) != 0)
        yield return resultSelector(next1 ? (last1 = e1.Current) : last1, next2 ? (last2 = e2.Current) : last2);
      last1 = default (TFirst);
      last2 = default (TSecond);
      e2 = (IEnumerator<TSecond>) null;
    }
  }

  public static IEnumerable<(TFirst, TSecond)> ZipOrLast<TFirst, TSecond>(
    this IEnumerable<TFirst> first,
    IEnumerable<TSecond> second)
  {
    if (first == null)
      throw new ArgumentNullException(nameof (first));
    if (second == null)
      throw new ArgumentNullException(nameof (second));
    using (IEnumerator<TFirst> e1 = first.GetEnumerator())
    {
      IEnumerator<TSecond> e2 = second.GetEnumerator();
      bool next1 = true;
      bool next2 = true;
      TFirst last1 = default (TFirst);
      TSecond last2 = default (TSecond);
      while (((!next1 ? 0 : ((next1 = e1.MoveNext()) ? 1 : 0)) | (!next2 ? 0 : ((next2 = e2.MoveNext()) ? 1 : 0))) != 0)
        yield return (next1 ? (last1 = e1.Current) : last1, next2 ? (last2 = e2.Current) : last2);
      last1 = default (TFirst);
      last2 = default (TSecond);
      e2 = (IEnumerator<TSecond>) null;
    }
  }

  public static IEnumerable<(T0, T1, T2, T3, T4, T5)> ZipOrLast<T0, T1, T2, T3, T4, T5>(
    this IEnumerable<T0> enumerable0,
    IEnumerable<T1> enumerable1,
    IEnumerable<T2> enumerable2,
    IEnumerable<T3> enumerable3,
    IEnumerable<T4> enumerable4,
    IEnumerable<T5> enumerable5)
  {
    if (enumerable0 == null)
      throw new ArgumentNullException(nameof (enumerable0));
    if (enumerable1 == null)
      throw new ArgumentNullException(nameof (enumerable1));
    if (enumerable2 == null)
      throw new ArgumentNullException(nameof (enumerable2));
    if (enumerable3 == null)
      throw new ArgumentNullException(nameof (enumerable3));
    if (enumerable4 == null)
      throw new ArgumentNullException(nameof (enumerable4));
    if (enumerable5 == null)
      throw new ArgumentNullException(nameof (enumerable5));
    using (IEnumerator<T0> e0 = enumerable0.GetEnumerator())
    {
      using (IEnumerator<T1> e1 = enumerable1.GetEnumerator())
      {
        using (IEnumerator<T2> e2 = enumerable2.GetEnumerator())
        {
          using (IEnumerator<T3> e3 = enumerable3.GetEnumerator())
          {
            using (IEnumerator<T4> e4 = enumerable4.GetEnumerator())
            {
              IEnumerator<T5> e5 = enumerable5.GetEnumerator();
              bool next0 = true;
              bool next1 = true;
              bool next2 = true;
              bool next3 = true;
              bool next4 = true;
              bool next5 = true;
              T0 last0 = default (T0);
              T1 last1 = default (T1);
              T2 last2 = default (T2);
              T3 last3 = default (T3);
              T4 last4 = default (T4);
              T5 last5 = default (T5);
              while (((!next0 ? 0 : ((next0 = e0.MoveNext()) ? 1 : 0)) | (!next1 ? 0 : ((next1 = e1.MoveNext()) ? 1 : 0)) | (!next2 ? 0 : ((next2 = e2.MoveNext()) ? 1 : 0)) | (!next3 ? 0 : ((next3 = e3.MoveNext()) ? 1 : 0)) | (!next4 ? 0 : ((next4 = e4.MoveNext()) ? 1 : 0)) | (!next5 ? 0 : ((next5 = e5.MoveNext()) ? 1 : 0))) != 0)
                yield return (next0 ? (last0 = e0.Current) : last0, next1 ? (last1 = e1.Current) : last1, next2 ? (last2 = e2.Current) : last2, next3 ? (last3 = e3.Current) : last3, next4 ? (last4 = e4.Current) : last4, next5 ? (last5 = e5.Current) : last5);
              last0 = default (T0);
              last1 = default (T1);
              last2 = default (T2);
              last3 = default (T3);
              last4 = default (T4);
              last5 = default (T5);
              e5 = (IEnumerator<T5>) null;
            }
          }
        }
      }
    }
  }
}
