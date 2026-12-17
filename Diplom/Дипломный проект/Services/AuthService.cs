using System.Security.Cryptography;
using System.Text;
using CinemaAggregator.Data;
using CinemaAggregator.Dtos;
using CinemaAggregator.Models;
using Microsoft.EntityFrameworkCore;

namespace CinemaAggregator.Services;

public class AuthService
{
    private readonly AppDbContext _db;
    private readonly ITokenService _tokens;
    private readonly ISmsProvider _sms;
    private readonly IEmailProvider _email;
    private readonly ILogger<AuthService> _logger;

    public AuthService(AppDbContext db, ITokenService tokens,
        ISmsProvider sms, IEmailProvider email, ILogger<AuthService> logger)
    {
        _db = db; _tokens = tokens; _sms = sms; _email = email; _logger = logger;
    }

    private static string HashCode(string code)
        => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(code)));

    private static string GenerateCode()
        => RandomNumberGenerator.GetInt32(100000, 999999).ToString();

    private static void ValidatePassword(string password)
    {
        if (string.IsNullOrWhiteSpace(password) || password.Length < 8)
            throw new ArgumentException("Пароль должен быть не менее 8 символов");
        if (!password.Any(char.IsDigit) || !password.Any(char.IsLetter))
            throw new ArgumentException("Пароль должен содержать буквы и цифры");
    }

    public async Task<Guid> RegisterByEmailAsync(RegisterEmailRequest req)
    {
        ValidatePassword(req.Password);
        if (await _db.Users.AnyAsync(u => u.Email == req.Email))
            throw new InvalidOperationException("Email уже зарегистрирован");
        if (await _db.Users.AnyAsync(u => u.Username == req.Username))
            throw new InvalidOperationException("Username уже занят");

        var user = new User
        {
            Email = req.Email,
            Username = req.Username,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(req.Password),
            EmailConfirmed = false
        };
        _db.Users.Add(user);
        await _db.SaveChangesAsync();

        var code = GenerateCode();
        _db.VerificationCodes.Add(new VerificationCode
        {
            UserId = user.Id,
            CodeHash = HashCode(code),
            Type = "email",
            ExpiresAt = DateTime.UtcNow.AddMinutes(10)
        });
        await _db.SaveChangesAsync();
        await _email.SendCodeAsync(req.Email, code);

        return user.Id;
    }

    public async Task<Guid> RegisterByPhoneAsync(RegisterPhoneRequest req)
    {
        ValidatePassword(req.Password);
        if (await _db.Users.AnyAsync(u => u.Phone == req.Phone))
            throw new InvalidOperationException("Телефон уже зарегистрирован");
        if (await _db.Users.AnyAsync(u => u.Username == req.Username))
            throw new InvalidOperationException("Username уже занят");

        var user = new User
        {
            Phone = req.Phone,
            Username = req.Username,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(req.Password),
            PhoneConfirmed = false
        };
        _db.Users.Add(user);
        await _db.SaveChangesAsync();

        var code = GenerateCode();
        _db.VerificationCodes.Add(new VerificationCode
        {
            UserId = user.Id,
            CodeHash = HashCode(code),
            Type = "sms",
            ExpiresAt = DateTime.UtcNow.AddMinutes(10)
        });
        await _db.SaveChangesAsync();
        await _sms.SendCodeAsync(req.Phone, code);

        return user.Id;
    }

    public async Task VerifyCodeAsync(VerifyCodeRequest req)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u =>
            u.Email == req.Identifier || u.Phone == req.Identifier);
        if (user == null) throw new KeyNotFoundException("Пользователь не найден");

        var codeHash = HashCode(req.Code);
        var record = await _db.VerificationCodes.FirstOrDefaultAsync(c =>
            c.UserId == user.Id && c.CodeHash == codeHash && !c.Used && c.ExpiresAt > DateTime.UtcNow);
        if (record == null) throw new InvalidOperationException("Неверный или истёкший код");

        record.Used = true;
        if (record.Type == "email") user.EmailConfirmed = true;
        if (record.Type == "sms") user.PhoneConfirmed = true;
        await _db.SaveChangesAsync();
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest req, string? ip, string? userAgent)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u =>
            u.Email == req.Identifier || u.Phone == req.Identifier);
        if (user == null) throw new UnauthorizedAccessException("Неверный логин или пароль");

        if (user.LockedUntil.HasValue && user.LockedUntil > DateTime.UtcNow)
            throw new UnauthorizedAccessException("Аккаунт временно заблокирован");

        if (!BCrypt.Net.BCrypt.Verify(req.Password, user.PasswordHash))
        {
            var attempt = await _db.LoginAttempts.FirstOrDefaultAsync(a => a.Identifier == req.Identifier);
            if (attempt == null)
            {
                attempt = new LoginAttempt { Identifier = req.Identifier, IpAddress = ip, FailedCount = 1 };
                _db.LoginAttempts.Add(attempt);
            }
            else
            {
                attempt.FailedCount++;
                attempt.LastAttempt = DateTime.UtcNow;
            }
            if (attempt.FailedCount >= 5)
                user.LockedUntil = DateTime.UtcNow.AddMinutes(15);
            await _db.SaveChangesAsync();
            throw new UnauthorizedAccessException("Неверный логин или пароль");
        }

        var refreshToken = _tokens.GenerateRefreshToken();
        _db.UserSessions.Add(new UserSession
        {
            UserId = user.Id,
            RefreshTokenHash = _tokens.HashRefreshToken(refreshToken),
            UserAgent = userAgent,
            IpAddress = ip,
            ExpiresAt = DateTime.UtcNow.AddDays(30)
        });
        await _db.SaveChangesAsync();

        var accessToken = _tokens.GenerateAccessToken(user);
        return new AuthResponse(accessToken, refreshToken, 900);
    }

    public async Task<AuthResponse> RefreshAsync(RefreshRequest req)
    {
        var hash = _tokens.HashRefreshToken(req.RefreshToken);
        var session = await _db.UserSessions.Include(s => s.User)
            .FirstOrDefaultAsync(s => s.RefreshTokenHash == hash && s.ExpiresAt > DateTime.UtcNow)
            ?? throw new UnauthorizedAccessException("Недействительный refresh-токен");

        var newRefresh = _tokens.GenerateRefreshToken();
        session.RefreshTokenHash = _tokens.HashRefreshToken(newRefresh);
        session.ExpiresAt = DateTime.UtcNow.AddDays(30);

        var accessToken = _tokens.GenerateAccessToken(session.User);
        await _db.SaveChangesAsync();
        return new AuthResponse(accessToken, newRefresh, 900);
    }

    public async Task LogoutAsync(LogoutRequest req)
    {
        var hash = _tokens.HashRefreshToken(req.RefreshToken);
        var session = await _db.UserSessions.FirstOrDefaultAsync(s => s.RefreshTokenHash == hash);
        if (session != null)
        {
            _db.UserSessions.Remove(session);
            await _db.SaveChangesAsync();
        }
    }

    public async Task ForgotPasswordAsync(ForgotPasswordRequest req)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u =>
            u.Email == req.Identifier || u.Phone == req.Identifier);
        if (user == null) return; // не раскрываем существование аккаунта

        var code = GenerateCode();
        _db.VerificationCodes.Add(new VerificationCode
        {
            UserId = user.Id,
            CodeHash = HashCode(code),
            Type = "password_reset",
            ExpiresAt = DateTime.UtcNow.AddMinutes(10)
        });
        await _db.SaveChangesAsync();

        if (!string.IsNullOrEmpty(user.Email)) await _email.SendCodeAsync(user.Email, code);
        if (!string.IsNullOrEmpty(user.Phone)) await _sms.SendCodeAsync(user.Phone, code);
    }

    public async Task ResetPasswordAsync(ResetPasswordRequest req)
    {
        ValidatePassword(req.NewPassword);
        var user = await _db.Users.FirstOrDefaultAsync(u =>
            u.Email == req.Identifier || u.Phone == req.Identifier);
        if (user == null) throw new KeyNotFoundException("Пользователь не найден");

        var codeHash = HashCode(req.Code);
        var record = await _db.VerificationCodes.FirstOrDefaultAsync(c =>
            c.UserId == user.Id && c.CodeHash == codeHash && c.Type == "password_reset"
            && !c.Used && c.ExpiresAt > DateTime.UtcNow);
        if (record == null) throw new InvalidOperationException("Неверный или истёкший код");

        record.Used = true;
        user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(req.NewPassword);

        var sessions = await _db.UserSessions.Where(s => s.UserId == user.Id).ToListAsync();
        _db.UserSessions.RemoveRange(sessions);
        await _db.SaveChangesAsync();
    }
}