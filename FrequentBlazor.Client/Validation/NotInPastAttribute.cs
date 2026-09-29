using System.ComponentModel.DataAnnotations;

namespace FrequentBlazor.Client.Validation;

public class NotInPastAttribute : ValidationAttribute
{
    public NotInPastAttribute() : base("{0} must not be in the past.") { }

    protected override ValidationResult IsValid(object value, ValidationContext validationContext)
    {
        if (value is DateTime date && date.Date < DateTime.Today)
        {
            return new ValidationResult(FormatErrorMessage(validationContext.DisplayName), [validationContext.MemberName]);
        }

        return ValidationResult.Success;
    }
}
