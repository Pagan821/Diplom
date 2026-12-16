using System.Text.Json;
using CinemaAggregator.Data;
using CinemaAggregator.Dtos;
using CinemaAggregator.Models;
using Microsoft.EntityFrameworkCore;

namespace CinemaAggregator.Services;

public class SubscriptionService
{
    private readonly AppDbContext _db;
    private readonly IPaymentGateway _gateway;
    private readonly ILogger<SubscriptionService> _logger;

    public SubscriptionService(AppDbContext db, IPaymentGateway gateway,
        ILogger<SubscriptionService> logger)
    {
        _db = db;
        _gateway = gateway;
        _logger = logger;
    }

    public async Task<List<SubscriptionPlan>> GetPlansAsync()
        => await _db.SubscriptionPlans.Where(p => p.IsActive).ToListAsync();

    public List<string> GetCoveredPlatforms(SubscriptionPlan plan)
    {
        try { return JsonSerializer.Deserialize<List<string>>(plan.CoveredPlatformsJson) ?? new(); }
        catch { return new(); }
    }

    public async Task<CreateSubscriptionResult> CreateSubscriptionAsync(
        Guid userId, Guid planId, string returnUrl)
    {
        var plan = await _db.SubscriptionPlans.FindAsync(planId)
            ?? throw new KeyNotFoundException("Тариф не найден");

        var subscription = new UserSubscription
        {
            UserId = userId,
            PlanId = planId,
            Status = "pending",
            AutoRenew = true
        };
        _db.UserSubscriptions.Add(subscription);
        await _db.SaveChangesAsync();

        var paymentInfo = await _gateway.CreatePaymentAsync(
            plan.Price,
            $"Подписка «{plan.Name}» на {plan.DurationDays} дней",
            returnUrl
        );

        _db.Payments.Add(new Payment
        {
            SubscriptionId = subscription.Id,
            Amount = plan.Price,
            Status = "pending",
            TransactionId = paymentInfo.PaymentId
        });
        await _db.SaveChangesAsync();

        return new CreateSubscriptionResult(
            subscription.Id,
            paymentInfo.PaymentId,
            paymentInfo.ConfirmationUrl,
            plan.Name,
            plan.Price
        );
    }

    public async Task<PaymentStatusResult> ConfirmPaymentAsync(string paymentId)
    {
        var yooStatus = await _gateway.GetPaymentStatusAsync(paymentId);

        var payment = await _db.Payments
            .Include(p => p.Subscription)
            .FirstOrDefaultAsync(p => p.TransactionId == paymentId)
            ?? throw new KeyNotFoundException("Платёж не найден");

        if (yooStatus == "succeeded")
        {
            payment.Status = "succeeded";
            var subscription = payment.Subscription;
            var plan = await _db.SubscriptionPlans.FindAsync(subscription.PlanId)!;

            subscription.Status = "active";
            subscription.StartDate = DateTime.UtcNow;
            subscription.EndDate = DateTime.UtcNow.AddDays(plan!.DurationDays);

            await _db.SaveChangesAsync();
            _logger.LogInformation("Подписка {SubId} активирована", subscription.Id);
            return new PaymentStatusResult("active", subscription.Id);
        }

        if (yooStatus == "canceled")
        {
            payment.Status = "cancelled";
            await _db.SaveChangesAsync();
            return new PaymentStatusResult("cancelled");
        }

        return new PaymentStatusResult("pending");
    }

    public async Task<CancelResult> CancelSubscriptionAsync(Guid subscriptionId, Guid userId)
    {
        _logger.LogInformation("Попытка отмены подписки: subscriptionId={SubId}, userId={UserId}",
            subscriptionId, userId);

        // Сырой SQL — обходит возможные проблемы LINQ-трансляции при сравнении uuid
        var subscription = await _db.UserSubscriptions
            .FromSqlRaw("SELECT * FROM \"UserSubscriptions\" WHERE \"Id\" = {0}", subscriptionId)
            .FirstOrDefaultAsync();

        if (subscription == null)
        {
            _logger.LogWarning("Подписка с Id={SubId} не найдена в базе", subscriptionId);
            throw new KeyNotFoundException("Подписка не найдена");
        }

        _logger.LogInformation("Найдена подписка. UserId в БД={DbUserId}, переданный UserId={UserId}",
            subscription.UserId, userId);

        if (subscription.UserId != userId)
        {
            _logger.LogWarning("UserId не совпадает! В БД: {DbUserId}, в запросе: {UserId}",
                subscription.UserId, userId);
            throw new KeyNotFoundException("Подписка не найдена");
        }

        subscription.AutoRenew = false;
        subscription.Status = "cancelled";
        await _db.SaveChangesAsync();

        _logger.LogInformation("Подписка {SubId} успешно отменена", subscriptionId);

        return new CancelResult("cancelled", subscription.EndDate);
    }

    public async Task<(string PaymentId, string ConfirmationUrl)> RenewSubscriptionAsync(Guid subscriptionId)
    {
        var subscription = await _db.UserSubscriptions
            .Include(s => s.Plan)
            .FirstOrDefaultAsync(s => s.Id == subscriptionId)
            ?? throw new KeyNotFoundException("Подписка не найдена");

        var plan = subscription.Plan;
        var paymentInfo = await _gateway.CreatePaymentAsync(
            plan.Price,
            $"Продление подписки «{plan.Name}»",
            "http://localhost:5000/api/v1/subscription/callback"
        );

        _db.Payments.Add(new Payment
        {
            SubscriptionId = subscription.Id,
            Amount = plan.Price,
            Status = "pending",
            TransactionId = paymentInfo.PaymentId
        });
        await _db.SaveChangesAsync();

        return (paymentInfo.PaymentId, paymentInfo.ConfirmationUrl);
    }
}