namespace EmployeeApp.Application.Common;

public static class PagingExtensions
{
    /// <summary>Returns the 1-based <paramref name="page"/> of <paramref name="pageSize"/> items.</summary>
    public static IQueryable<T> Paginate<T>(this IQueryable<T> source, int page, int pageSize)
        => source.Skip((page - 1) * pageSize).Take(pageSize);

    public static IEnumerable<T> Paginate<T>(this IEnumerable<T> source, int page, int pageSize)
        => source.Skip((page - 1) * pageSize).Take(pageSize);
}
