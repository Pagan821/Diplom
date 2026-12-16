namespace CinemaAggregator.Services;

public record PaymentCreationResult(string PaymentId, string ConfirmationUrl, string Status);

public interface IPaymentGateway
{
    Task<PaymentCreationResult> CreatePaymentAsync(decimal amount, string description, string returnUrl);
    Task<string> GetPaymentStatusAsync(string paymentId);
}