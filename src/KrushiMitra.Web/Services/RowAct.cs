namespace KrushiMitra.Web.Services;

/// <summary>Which of the two row buttons to draw; the controller checks the permission again.</summary>
public record RowAct(string Kind, Guid Id, bool Edit, bool Delete);
