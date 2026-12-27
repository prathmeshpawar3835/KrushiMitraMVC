using Microsoft.EntityFrameworkCore;

namespace KrushiMitra.Web.Services;

public record PageInfo(int Page, int Pages, int Total);

/// <summary>Rows the database has already cut to one page.</summary>
public class DbPage<T> : List<T>
{
    public DbPage(IEnumerable<T> rows) : base(rows) { }
}

/// <summary>Shows a long list a screenful at a time. Views call it where they loop, so totals and charts built from the
/// whole list stay right. "?all=1" gives everything, for printing.</summary>
public static class Paging
{
    public const int Size = 25;
    public static string Slot(string key) => "pager:" + key;

    /// <summary>For long lists: counts, then reads only the page that is shown. The query must be ordered.</summary>
    public static async Task<DbPage<T>> PageAsync<T>(this IQueryable<T> query, HttpContext ctx, string key = "page", int size = Size)
    {
        var total = await query.CountAsync();
        var pages = Math.Max(1, (total + size - 1) / size);
        var every = ctx.Request.Query["all"] == "1";
        var page = Math.Clamp(int.TryParse(ctx.Request.Query[key], out var n) ? n : 1, 1, pages);
        ctx.Items[Slot(key)] = new PageInfo(every ? 0 : page, pages, total);
        return new DbPage<T>(await (every ? query : query.Skip((page - 1) * size).Take(size)).ToListAsync());
    }

    public static IReadOnlyList<T> Paged<T>(this IEnumerable<T> items, HttpContext ctx, string key = "page", int size = Size)
    {
        if (items is DbPage<T> ready) return ready;
        var all = items as IReadOnlyList<T> ?? items.ToList();
        var pages = Math.Max(1, (all.Count + size - 1) / size);
        var every = ctx.Request.Query["all"] == "1";
        var page = Math.Clamp(int.TryParse(ctx.Request.Query[key], out var n) ? n : 1, 1, pages);
        ctx.Items[Slot(key)] = new PageInfo(every ? 0 : page, pages, all.Count);
        return every || pages == 1 ? all : all.Skip((page - 1) * size).Take(size).ToList();
    }
}
