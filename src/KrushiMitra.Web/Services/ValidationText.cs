using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Resources;
using Microsoft.AspNetCore.Mvc.ModelBinding.Metadata;

namespace KrushiMitra.Web.Services;

/// <summary>Built-in form messages ("The Email field is required") in the chosen language: each rule gets a message
/// that is a translation key, and each field takes its name from the "Field.{Property}" rows.</summary>
public class ValidationText : IValidationMetadataProvider, IDisplayMetadataProvider
{
    static readonly ResourceManager Text = new("KrushiMitra.Web.Resources.SharedResource", typeof(SharedResource).Assembly);

    public void CreateValidationMetadata(ValidationMetadataProviderContext context)
    {
        foreach (var rule in context.ValidationMetadata.ValidatorMetadata.OfType<ValidationAttribute>())
        {
            // some rules (email, phone) pre-fill the framework's English sentence; only a message of our own is kept
            if (rule.ErrorMessageResourceName != null || (rule.ErrorMessage != null && !rule.ErrorMessage.StartsWith("The {0} "))) continue;
            var key = rule switch
            {
                RequiredAttribute => "Val.F.Required", EmailAddressAttribute => "Val.F.Email", RangeAttribute => "Val.F.Range",
                StringLengthAttribute { MinimumLength: > 0 } => "Val.F.Length", StringLengthAttribute or MaxLengthAttribute => "Val.F.MaxLength",
                MinLengthAttribute => "Val.F.MinLength", PhoneAttribute => "Val.F.Phone", CompareAttribute => "Val.F.Compare",
                RegularExpressionAttribute => "Val.F.Format", _ => null
            };
            if (key != null) rule.ErrorMessage = key;
        }
    }

    public void CreateDisplayMetadata(DisplayMetadataProviderContext context)
    {
        var name = context.Key.Name;
        if (context.Key.MetadataKind != ModelMetadataKind.Property || name == null || Text.GetString("Field." + name, CultureInfo.InvariantCulture) == null) return;
        context.DisplayMetadata.DisplayName = () => Text.GetString("Field." + name, CultureInfo.CurrentUICulture) ?? name;
    }
}

/// <summary>Sign-up problems as translation keys instead of fixed English sentences.</summary>
public class IdentityText : Microsoft.AspNetCore.Identity.IdentityErrorDescriber
{
    static Microsoft.AspNetCore.Identity.IdentityError E(string code) => new() { Code = code, Description = "Id." + code };
    public override Microsoft.AspNetCore.Identity.IdentityError DefaultError() => E(nameof(DefaultError));
    public override Microsoft.AspNetCore.Identity.IdentityError DuplicateUserName(string userName) => E(nameof(DuplicateEmail));
    public override Microsoft.AspNetCore.Identity.IdentityError DuplicateEmail(string email) => E(nameof(DuplicateEmail));
    public override Microsoft.AspNetCore.Identity.IdentityError InvalidEmail(string? email) => E(nameof(InvalidEmail));
    public override Microsoft.AspNetCore.Identity.IdentityError InvalidUserName(string? userName) => E(nameof(InvalidEmail));
    public override Microsoft.AspNetCore.Identity.IdentityError PasswordTooShort(int length) => E(nameof(PasswordTooShort));
    public override Microsoft.AspNetCore.Identity.IdentityError PasswordRequiresDigit() => E(nameof(PasswordRequiresDigit));
    public override Microsoft.AspNetCore.Identity.IdentityError PasswordRequiresLower() => E(nameof(PasswordRequiresLower));
    public override Microsoft.AspNetCore.Identity.IdentityError PasswordRequiresUpper() => E(nameof(PasswordRequiresUpper));
    public override Microsoft.AspNetCore.Identity.IdentityError PasswordRequiresNonAlphanumeric() => E(nameof(PasswordRequiresNonAlphanumeric));
}
