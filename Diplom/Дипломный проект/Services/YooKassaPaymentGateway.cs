using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace CinemaAggregator.Services;

public class YooKassaPaymentGateway : IPaymentGateway
{
    private readonly HttpClient _http;
    private readonly IConfiguration _config;
    private readonly ILogger<YooKassaPaymentGateway> _logger;

    public YooKassaPaymentGateway(IConfiguration config, ILogger<YooKassaPaymentGateway> logger)
    {
        _config = config;
        _logger = logger;
        _http = new HttpClient();
        var auth = Convert.ToBase64String(Encoding.UTF8.GetBytes(
            $"{_config["YooKassa:ShopId"]}:{_config["YooKassa:SecretKey"]}"));
        _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Basic", auth);
    }

    public async Task<PaymentCreationResult> CreatePaymentAsync(
        decimal amount, string description, string returnUrl)
    {
        var body = new
        {
            amount = new { value = amount.ToString("F2", System.Globalization.CultureInfo.InvariantCulture), currency = "RUB" },
            confirmation = new { type = "redirect", return_url = returnUrl },
            capture = true,
            description
        };

        var json = JsonSerializer.Serialize(body);
        var request = new HttpRequestMessage(HttpMethod.Post, "https://api.yookassa.ru/v3/payments");
        request.Headers.Add("Idempotence-Key", Guid.NewGuid().ToString());
        request.Content = new StringContent(json, Encoding.UTF8, "application/json");
        var response = await _http.SendAsync(request);

        if (!response.IsSuccessStatusCode)
        {
            var errorBody = await response.Content.ReadAsStringAsync();
            _logger.LogError("ЮKassa вернула {StatusCode}: {Body}", (int)response.StatusCode, errorBody);
            throw new HttpRequestException($"ЮKassa error {(int)response.StatusCode}: {errorBody}");
        }

        var result = await response.Content.ReadFromJsonAsync<JsonElement>();
        var paymentId = result.GetProperty("id").GetString()!;
        var confirmationUrl = result.GetProperty("confirmation")
            .GetProperty("confirmation_url").GetString()!;

        _logger.LogInformation("Создан тестовый платёж ЮKassa {PaymentId}", paymentId);
        return new PaymentCreationResult(paymentId, confirmationUrl, "pending");
    }

    public async Task<string> GetPaymentStatusAsync(string paymentId)
    {
        var response = await _http.GetAsync($"https://api.yookassa.ru/v3/payments/{paymentId}");
        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadFromJsonAsync<JsonElement>();
        return result.GetProperty("status").GetString()!;
    }
}