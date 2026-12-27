using System.Globalization;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Binders;

namespace KrushiMitra.Web.Services;

/// <summary>
/// A number box left empty on a form means zero, not "value is invalid": optional costs, damaged kilos and the like
/// must not stop a save. Where zero is not acceptable the field's own [Range] rule still says so.
/// </summary>
public class BlankNumberBinderProvider : IModelBinderProvider
{
    public IModelBinder? GetBinder(ModelBinderProviderContext context)
    {
        var type = context.Metadata.ModelType;
        var logs = (ILoggerFactory)context.Services.GetService(typeof(ILoggerFactory))!;
        const NumberStyles styles = NumberStyles.Float | NumberStyles.AllowThousands;
        IModelBinder? inner = type == typeof(decimal) ? new DecimalModelBinder(styles, logs)
            : type == typeof(double) ? new DoubleModelBinder(styles, logs)
            : type == typeof(int) ? new SimpleTypeModelBinder(type, logs) : null;
        return inner == null ? null : new Binder(inner, Activator.CreateInstance(type)!);
    }

    sealed class Binder(IModelBinder inner, object zero) : IModelBinder
    {
        public Task BindModelAsync(ModelBindingContext context)
        {
            var value = context.ValueProvider.GetValue(context.ModelName);
            // only posted forms: an empty ?page= in an address keeps the page's own default
            if (value == ValueProviderResult.None || !string.IsNullOrWhiteSpace(value.FirstValue) || !context.HttpContext.Request.HasFormContentType)
                return inner.BindModelAsync(context);
            context.ModelState.SetModelValue(context.ModelName, value);
            context.Result = ModelBindingResult.Success(zero);
            return Task.CompletedTask;
        }
    }
}
