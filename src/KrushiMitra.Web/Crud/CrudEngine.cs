using System.Globalization;
using System.Reflection;
using KrushiMitra.Domain.Common;
using KrushiMitra.Persistence;
using Microsoft.EntityFrameworkCore;

namespace KrushiMitra.Web.Crud;

public enum FK { Text, TextArea, Int, Decimal, Date, Bool, Select, Enum }
public record Field(string Name, string Label, FK Kind, bool Required = false, double Min = 0, double Max = 1e12, int MaxLen = 200, Type? EnumType = null, string? Options = null);

public interface ICrudModule
{
    string Slug { get; } string Title { get; } string Module { get; } string Icon { get; } bool Global { get; } string? Feature { get; }
    IReadOnlyList<Field> Fields { get; } IReadOnlyList<string> ListColumns { get; }
    Task<List<Dictionary<string, string>>> ListAsync(AppDbContext db, string? q);
    Task<Dictionary<string, string>?> GetAsync(AppDbContext db, Guid id);
    Task<Dictionary<string, string>> SaveAsync(AppDbContext db, Guid? id, IDictionary<string, string> form); // returns errors (empty = saved)
    Task<bool> DeleteAsync(AppDbContext db, Guid id);
    Task<List<(string Value, string Label)>> OptionsAsync(AppDbContext db, string key);
}

public class CrudModule<T> : ICrudModule where T : BaseEntity, new()
{
    public string Slug { get; init; } = ""; public string Title { get; init; } = ""; public string Module { get; init; } = ""; public string Icon { get; init; } = "📄";
    public bool Global { get; init; } public string? Feature { get; init; }
    public IReadOnlyList<Field> Fields { get; init; } = Array.Empty<Field>(); public IReadOnlyList<string> ListColumns { get; init; } = Array.Empty<string>();
    public Func<IQueryable<T>, IQueryable<T>>? Scope { get; init; } public Action<T>? Init { get; init; }
    public Func<IQueryable<T>, IOrderedQueryable<T>>? Order { get; init; }
    public Dictionary<string, Func<AppDbContext, Task<List<(string, string)>>>> OptionSources { get; init; } = new();
    public string[]? SearchFields { get; init; }

    static readonly Dictionary<string, PropertyInfo> Props = typeof(T).GetProperties().ToDictionary(p => p.Name);
    IQueryable<T> Q(AppDbContext db) { IQueryable<T> q = db.Set<T>().AsNoTracking(); if (Scope != null) q = Scope(q); return q; }

    public async Task<List<(string, string)>> OptionsAsync(AppDbContext db, string key) => OptionSources.TryGetValue(key, out var f) ? await f(db) : new();

    string Fmt(object? v) => v switch { null => "", DateTime d => d.ToString("yyyy-MM-dd"), bool b => b ? "true" : "false", decimal m => m.ToString("0.##", CultureInfo.InvariantCulture), Enum e => e.ToString(), IFormattable f => f.ToString(null, CultureInfo.InvariantCulture), _ => v.ToString() ?? "" };
    Dictionary<string, string> ToRow(T e) { var d = new Dictionary<string, string> { ["Id"] = e.Id.ToString() }; foreach (var f in Fields) d[f.Name] = Fmt(Props[f.Name].GetValue(e)); return d; }

    public async Task<List<Dictionary<string, string>>> ListAsync(AppDbContext db, string? q)
    {
        IQueryable<T> query = Q(db); IOrderedQueryable<T> ordered = Order != null ? Order(query) : query.OrderByDescending(e => e.CreatedAtUtc);
        var rows = (await ordered.Take(500).ToListAsync()).Select(ToRow).ToList();
        if (!string.IsNullOrWhiteSpace(q) && SearchFields != null) rows = rows.Where(r => SearchFields.Any(s => r.GetValueOrDefault(s, "").Contains(q, StringComparison.OrdinalIgnoreCase))).ToList();
        return rows;
    }
    public async Task<Dictionary<string, string>?> GetAsync(AppDbContext db, Guid id) { var e = await Q(db).FirstOrDefaultAsync(x => x.Id == id); return e == null ? null : ToRow(e); }

    public async Task<bool> DeleteAsync(AppDbContext db, Guid id)
    {
        IQueryable<T> q = db.Set<T>(); if (Scope != null) q = Scope(q);
        var e = await q.FirstOrDefaultAsync(x => x.Id == id); if (e == null) return false;
        db.Set<T>().Remove(e); await db.SaveChangesAsync(); return true;
    }

    public async Task<Dictionary<string, string>> SaveAsync(AppDbContext db, Guid? id, IDictionary<string, string> form)
    {
        var errors = new Dictionary<string, string>(); var values = new Dictionary<string, object?>();
        foreach (var f in Fields)
        {
            form.TryGetValue(f.Name, out var raw); raw = (raw ?? "").Trim();
            if (f.Kind == FK.Bool) { values[f.Name] = raw is "true" or "on" or "true,false"; continue; }
            var pt = Nullable.GetUnderlyingType(Props[f.Name].PropertyType) ?? Props[f.Name].PropertyType;
            var nullable = Nullable.GetUnderlyingType(Props[f.Name].PropertyType) != null || pt == typeof(string);
            if (raw.Length == 0) { if (f.Required) errors[f.Name] = "Val.Required"; else if (!nullable && pt != typeof(string)) values[f.Name] = Activator.CreateInstance(pt); else values[f.Name] = null; continue; }
            if (raw.Length > Math.Max(f.MaxLen, f.Kind == FK.TextArea ? 4000 : 0)) { errors[f.Name] = "Val.TooLong"; continue; }
            try
            {
                switch (f.Kind)
                {
                    case FK.Text: case FK.TextArea: values[f.Name] = raw; break;
                    case FK.Int: { var n = int.Parse(raw, CultureInfo.InvariantCulture); if (n < f.Min || n > f.Max) errors[f.Name] = "Val.Range"; values[f.Name] = n; break; }
                    case FK.Decimal: { var n = decimal.Parse(raw, CultureInfo.InvariantCulture); if ((double)n < f.Min || (double)n > f.Max) errors[f.Name] = "Val.Range"; values[f.Name] = n; break; }
                    case FK.Date: values[f.Name] = DateTime.Parse(raw, CultureInfo.InvariantCulture, DateTimeStyles.None); break;
                    case FK.Enum: { if (!Enum.TryParse(f.EnumType!, raw, true, out var ev) || !Enum.IsDefined(f.EnumType!, ev!)) errors[f.Name] = "Val.Invalid"; else values[f.Name] = ev; break; }
                    case FK.Select:
                    {
                        var opts = await OptionsAsync(db, f.Options!); // tenant-scoped query => foreign ids of other tenants are rejected
                        if (!opts.Any(o => o.Item1 == raw)) errors[f.Name] = "Val.Invalid"; else values[f.Name] = pt == typeof(Guid) ? Guid.Parse(raw) : raw;
                        break;
                    }
                }
            }
            catch (FormatException) { errors[f.Name] = "Val.Invalid"; }
            catch (OverflowException) { errors[f.Name] = "Val.Range"; }
        }
        if (errors.Count > 0) return errors;
        T entity;
        if (id == null) { entity = new T(); Init?.Invoke(entity); db.Set<T>().Add(entity); }
        else
        {
            IQueryable<T> q = db.Set<T>(); if (Scope != null) q = Scope(q);
            var found = await q.FirstOrDefaultAsync(x => x.Id == id); if (found == null) return new() { [""] = "Err.NotFound" }; entity = found;
        }
        foreach (var (k, v) in values) Props[k].SetValue(entity, v);
        await db.SaveChangesAsync();
        return errors;
    }
}
