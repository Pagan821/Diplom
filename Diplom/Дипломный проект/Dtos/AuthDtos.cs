namespace CinemaAggregator.Dtos;

public record RegisterEmailRequest(string Email, string Username, string Password);
public record RegisterPhoneRequest(string Phone, string Username, string Password);
public record VerifyCodeRequest(string Identifier, string Code);
public record LoginRequest(string Identifier, string Password);
public record RefreshRequest(string RefreshToken);
public record LogoutRequest(string RefreshToken);
public record ForgotPasswordRequest(string Identifier);
public record ResetPasswordRequest(string Identifier, string Code, string NewPassword);
public record AuthResponse(string AccessToken, string RefreshToken, int ExpiresIn);
public record MeResponse(Guid Id, string? Email, string? Phone, string Username, string Role);