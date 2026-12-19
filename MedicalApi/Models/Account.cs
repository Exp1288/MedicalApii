namespace MedicalApi.Models;

public class Account
{
    public int Id { get; set; }

    // Логин, уникальный
    public string Username { get; set; } = "";

    // Хеш пароля (BCrypt), сам пароль нигде не хранится
    public string PasswordHash { get; set; } = "";

    // Роль: пока просто "user"
    public string Role { get; set; } = "user";

    // Для задачи 9 (защита от перебора)
    public int FailedLoginAttempts { get; set; }
    public DateTime? LockoutEnd { get; set; }

    // Для задачи 10 (2FA)
    public bool TwoFactorEnabled { get; set; }
    public string? TwoFactorSecret { get; set; }
}