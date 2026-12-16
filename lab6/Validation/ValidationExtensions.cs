using FluentValidation.Results;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace IoTTelemetryLab.Validation;

public static class ValidationExtensions
{
    public static void AddTo(this ValidationResult result, ModelStateDictionary modelState)
    {
        foreach (var error in result.Errors)
        {
            modelState.AddModelError(error.PropertyName, error.ErrorMessage);
        }
    }
}
