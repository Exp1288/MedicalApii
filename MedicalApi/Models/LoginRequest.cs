namespace MedicalApi.Models;

public class LoginRequest
{
    public string Username { get; set; } = "";
    public string Password { get; set; } = "";

    // Код из приложения-аутентификатора, нужен только если 2FA включена
    public string? TwoFactorCode { get; set; }
}