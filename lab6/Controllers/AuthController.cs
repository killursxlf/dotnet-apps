using FluentValidation;
using IoTTelemetryLab.Contracts;
using IoTTelemetryLab.Data;
using IoTTelemetryLab.Models;
using IoTTelemetryLab.Security;
using IoTTelemetryLab.Services;
using IoTTelemetryLab.Validation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace IoTTelemetryLab.Controllers;

[ApiController]
[Route("api/auth")]
[AllowAnonymous]
public class AuthController : ControllerBase
{
    private readonly IUserRepository _users;
    private readonly IPasswordHasher<AppUser> _hasher;
    private readonly ITokenService _tokens;
    private readonly IValidator<RegisterRequest> _registerValidator;
    private readonly ILogger<AuthController> _logger;

    public AuthController(
        IUserRepository users,
        IPasswordHasher<AppUser> hasher,
        ITokenService tokens,
        IValidator<RegisterRequest> registerValidator,
        ILogger<AuthController> logger)
    {
        _users = users;
        _hasher = hasher;
        _tokens = tokens;
        _registerValidator = registerValidator;
        _logger = logger;
    }

    [HttpPost("login")]
    public async Task<ActionResult<LoginResponse>> Login(LoginRequest request, CancellationToken ct)
    {
        var userName = request.UserName.Trim().ToLowerInvariant();
        var user = await _users.FindByUserNameAsync(userName, ct);

        if (user is null ||
            _hasher.VerifyHashedPassword(user, user.PasswordHash, request.Password)
                == PasswordVerificationResult.Failed)
        {
            _logger.LogWarning("Невдала спроба входу для {UserName}", userName);
            return Problem(
                title: "Помилка автентифікації",
                detail: "Невірне ім'я користувача або пароль.",
                statusCode: StatusCodes.Status401Unauthorized);
        }

        var token = _tokens.CreateToken(user);
        _logger.LogInformation("Користувач {UserName} увійшов у систему", user.UserName);

        return new LoginResponse(token.Value, token.ExpiresAtUtc, user.UserName, user.Role);
    }

    [HttpPost("register")]
    public async Task<ActionResult<UserResponse>> Register(RegisterRequest request, CancellationToken ct)
    {
        var validation = await _registerValidator.ValidateAsync(request, ct);
        if (!validation.IsValid)
        {
            validation.AddTo(ModelState);
            return ValidationProblem(ModelState);
        }

        var userName = request.UserName!.Trim().ToLowerInvariant();

        if (await _users.UserNameExistsAsync(userName, ct))
        {
            return Problem(
                title: "Конфлікт даних",
                detail: $"Користувач '{userName}' уже існує.",
                statusCode: StatusCodes.Status409Conflict);
        }

        var user = new AppUser { UserName = userName, Role = Roles.User };
        user.PasswordHash = _hasher.HashPassword(user, request.Password!);
        await _users.AddAsync(user, ct);

        _logger.LogInformation("Зареєстровано користувача {UserName}", userName);
        return StatusCode(StatusCodes.Status201Created, new UserResponse(user.Id, user.UserName, user.Role));
    }
}
