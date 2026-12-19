using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using MedicalApi.Data;
using MedicalApi.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using OtpNet;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private const int MaxFailedAttempts = 5;
    private const int LockoutMinutes = 5;

    private readonly MedicalDbContext _db;
    private readonly IConfiguration _config;

    public AuthController(MedicalDbContext db, IConfiguration config)
    {
        _db = db;
        _config = config;
    }

    // POST /api/auth/register
    [HttpPost("register")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType<string>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<string>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Register(LoginRequest request)
    {
        string username = (request.Username ?? "").Trim();

        if (username.Length < 3)
        {
            return BadRequest("Логин должен быть не короче 3 символов");
        }
        if ((request.Password ?? "").Length < 6)
        {
            return BadRequest("Пароль должен быть не короче 6 символов");
        }

        bool exists = await _db.Accounts.AnyAsync(a => a.Username == username);
        if (exists)
        {
            return Conflict("Такой логин уже занят");
        }

        Account account = new Account
        {
            Username = username,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password),
            Role = "user"
        };

        _db.Accounts.Add(account);
        await _db.SaveChangesAsync();

        return StatusCode(StatusCodes.Status201Created);
    }

    // POST /api/auth/login
    [HttpPost("login")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<string>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<string>(StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> Login(LoginRequest request)
    {
        string username = (request.Username ?? "").Trim();

        Account? account = await _db.Accounts
            .FirstOrDefaultAsync(a => a.Username == username);

        if (account == null)
        {
            return Unauthorized("Неверный логин или пароль");
        }

        // Аккаунт заблокирован: пароль даже не проверяем
        if (account.LockoutEnd != null && account.LockoutEnd > DateTime.UtcNow)
        {
            int minutesLeft = (int)Math.Ceiling(
                (account.LockoutEnd.Value - DateTime.UtcNow).TotalMinutes);
            return StatusCode(StatusCodes.Status429TooManyRequests,
                $"Слишком много неверных попыток. Попробуйте через {minutesLeft} мин.");
        }

        bool passwordOk = BCrypt.Net.BCrypt.Verify(request.Password ?? "", account.PasswordHash);

        if (!passwordOk)
        {
            await RegisterFailedAttempt(account);
            return Unauthorized("Неверный логин или пароль");
        }

        // Второй фактор: код из приложения-аутентификатора
        if (account.TwoFactorEnabled)
        {
            if (string.IsNullOrWhiteSpace(request.TwoFactorCode))
            {
                return Unauthorized("Требуется код двухфакторной аутентификации (поле twoFactorCode)");
            }

            if (!VerifyCode(account.TwoFactorSecret!, request.TwoFactorCode))
            {
                // Неверный код тоже считается неудачной попыткой
                await RegisterFailedAttempt(account);
                return Unauthorized("Неверный код двухфакторной аутентификации");
            }
        }

        // Успешный вход: сбрасываем счётчик и блокировку
        account.FailedLoginAttempts = 0;
        account.LockoutEnd = null;
        await _db.SaveChangesAsync();

        string token = CreateToken(account);
        return Ok(new { token });
    }

    // POST /api/auth/2fa/setup  (нужен токен)
    // Создаёт секрет и возвращает его, чтобы добавить в приложение-аутентификатор
    [Authorize]
    [HttpPost("2fa/setup")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<string>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> SetupTwoFactor()
    {
        Account? account = await GetCurrentAccount();
        if (account == null)
        {
            return Unauthorized();
        }
        if (account.TwoFactorEnabled)
        {
            return BadRequest("Двухфакторная аутентификация уже включена");
        }

        byte[] secretBytes = KeyGeneration.GenerateRandomKey(20);
        string secret = Base32Encoding.ToString(secretBytes);

        account.TwoFactorSecret = secret;
        await _db.SaveChangesAsync();

        string uri = $"otpauth://totp/MedicalApi:{Uri.EscapeDataString(account.Username)}" +
                     $"?secret={secret}&issuer=MedicalApi";

        return Ok(new { secret, uri });
    }

    // POST /api/auth/2fa/enable  (нужен токен)
    // Подтверждаем, что приложение настроено: присылаем текущий код
    [Authorize]
    [HttpPost("2fa/enable")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<string>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> EnableTwoFactor(TwoFactorCodeRequest request)
    {
        Account? account = await GetCurrentAccount();
        if (account == null)
        {
            return Unauthorized();
        }
        if (account.TwoFactorEnabled)
        {
            return BadRequest("Двухфакторная аутентификация уже включена");
        }
        if (string.IsNullOrEmpty(account.TwoFactorSecret))
        {
            return BadRequest("Сначала вызовите /api/auth/2fa/setup");
        }
        if (!VerifyCode(account.TwoFactorSecret, request.Code))
        {
            return BadRequest("Неверный код");
        }

        account.TwoFactorEnabled = true;
        await _db.SaveChangesAsync();

        return Ok("Двухфакторная аутентификация включена");
    }

    private async Task RegisterFailedAttempt(Account account)
    {
        account.FailedLoginAttempts++;

        if (account.FailedLoginAttempts >= MaxFailedAttempts)
        {
            account.LockoutEnd = DateTime.UtcNow.AddMinutes(LockoutMinutes);
            account.FailedLoginAttempts = 0;
        }

        await _db.SaveChangesAsync();
    }

    private static bool VerifyCode(string secret, string code)
    {
        Totp totp = new Totp(Base32Encoding.ToBytes(secret));
        // Окно ±1 шаг (30 сек) на случай небольшой разницы во времени
        return totp.VerifyTotp(code.Trim(), out long _, new VerificationWindow(previous: 1, future: 1));
    }

    private async Task<Account?> GetCurrentAccount()
    {
        string? idText = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(idText, out int id))
        {
            return null;
        }
        return await _db.Accounts.FirstOrDefaultAsync(a => a.Id == id);
    }

    private string CreateToken(Account account)
    {
        List<Claim> claims = new List<Claim>
        {
            new Claim(ClaimTypes.NameIdentifier, account.Id.ToString()),
            new Claim(ClaimTypes.Name, account.Username),
            new Claim(ClaimTypes.Role, account.Role)
        };

        SymmetricSecurityKey key = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(_config["Jwt:Key"]!));
        SigningCredentials creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        int minutes = int.Parse(_config["Jwt:ExpireMinutes"]!);

        JwtSecurityToken token = new JwtSecurityToken(
            issuer: _config["Jwt:Issuer"],
            audience: _config["Jwt:Audience"],
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(minutes),
            signingCredentials: creds);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}