using System.ComponentModel.DataAnnotations;

namespace QuickBite.Application.Common;

/// <summary>
/// For every text a caller sends. Checks the length, and refuses the null character (\0), which JSON
/// allows but PostgreSQL cannot store. Without this, such a text would be a 500 instead of a 400.
/// </summary>
public sealed class TextAttribute(int maxLength) : StringLengthAttribute(maxLength)
{
    protected override ValidationResult? IsValid(object? value, ValidationContext context) =>
        value is string text && text.Contains('\0')
            ? new ValidationResult($"The field {context.DisplayName} contains a character that is not allowed.", [context.MemberName!])
            : base.IsValid(value, context);
}
