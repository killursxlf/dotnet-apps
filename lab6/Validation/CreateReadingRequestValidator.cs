using FluentValidation;
using IoTTelemetryLab.Contracts;
using IoTTelemetryLab.Settings;
using Microsoft.Extensions.Options;

namespace IoTTelemetryLab.Validation;

public class CreateReadingRequestValidator : AbstractValidator<CreateReadingRequest>
{
    public CreateReadingRequestValidator(IOptions<TelemetrySettings> options)
    {
        var limits = options.Value;

        RuleFor(x => x.Value)
            .Cascade(CascadeMode.Stop)
            .NotNull().WithMessage("Значення показу обов'язкове.")
            .InclusiveBetween(limits.MinValue, limits.MaxValue)
                .WithMessage("Значення показу має бути від {From} до {To}.");

        RuleFor(x => x.Direction)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Напрямок вітру обов’язковий.")
            .Must(direction => direction is "N" or "E" or "S" or "W")
            .WithMessage("Дозволені напрямки вітру: N, E, S, W.");

        RuleFor(x => x.Timestamp)
            .Must(ts => ts <= DateTime.UtcNow.AddMinutes(1))
            .When(x => x.Timestamp.HasValue)
            .WithMessage("Час показу не може бути в майбутньому.");
    }
}
