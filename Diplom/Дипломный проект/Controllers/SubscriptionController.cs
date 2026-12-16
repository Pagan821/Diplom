using CinemaAggregator.Dtos;
using CinemaAggregator.Services;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;

namespace CinemaAggregator.Controllers;

[ApiController]
[Route("api/v1/subscription")]
[Produces("application/json")]
[Tags("Управление подпиской")]
public class SubscriptionController : ControllerBase
{
    private readonly SubscriptionService _service;

    public SubscriptionController(SubscriptionService service) => _service = service;

    /// <summary>
    /// Получить список доступных тарифов единой подписки
    /// </summary>
    /// <remarks>
    /// Возвращает все активные тарифы с ценами, длительностью и списком покрываемых сервисов.
    /// </remarks>
    [HttpGet("plans")]
    [ProducesResponseType(typeof(List<PlanResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<PlanResponse>>> GetPlans()
    {
        var plans = await _service.GetPlansAsync();
        return Ok(plans.Select(p => new PlanResponse(
            p.Id, p.Name, p.Price, p.DurationDays, p.Description,
            _service.GetCoveredPlatforms(p)
        )).ToList());
    }

    /// <summary>
    /// Оформить подписку и получить ссылку на оплату
    /// </summary>
    /// <remarks>
    /// Создаёт подписку в статусе pending и платёж в ЮKassa (тестовый режим).
    /// Возвращает paymentUrl — ссылку на платёжную форму.
    /// </remarks>
    /// <param name="body">Данные запроса: идентификатор выбранного тарифа</param>
    /// <param name="userId">Идентификатор пользователя (временно через заголовок X-User-Id)</param>
    [HttpPost("create")]
    [ProducesResponseType(typeof(SubscriptionResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(object), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> CreateSubscription(
        [FromBody] SubscriptionCreateRequest body,
        [FromHeader(Name = "X-User-Id")] Guid userId)
    {
        try
        {
            var result = await _service.CreateSubscriptionAsync(
                userId, body.PlanId,
                "http://localhost:5000/api/v1/subscription/callback");

            return Ok(new SubscriptionResponse(
                result.SubscriptionId, body.PlanId, result.PlanName,
                "pending", null, null, true, new(), result.ConfirmationUrl));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { error = ex.Message });
        }
    }

    /// <summary>
    /// Callback после оплаты (проверка статуса платежа в ЮKassa)
    /// </summary>
    /// <remarks>
    /// Вызывается ЮKassa после возврата пользователя с платёжной формы.
    /// Проверяет статус платежа и активирует подписку (status = active).
    /// </remarks>
    /// <param name="payment_id">ID платежа из ЮKassa (TransactionId из таблицы Payments)</param>
    [HttpGet("callback")]
    [ProducesResponseType(typeof(PaymentStatusResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(object), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> PaymentCallback([FromQuery] string payment_id)
    {
        try
        {
            var result = await _service.ConfirmPaymentAsync(payment_id);
            return Ok(result);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { error = ex.Message });
        }
    }

    /// <summary>
    /// Отменить подписку (отключить автопродление)
    /// </summary>
    /// <remarks>
    /// Отключает автопродление и переводит подписку в статус cancelled.
    /// Доступ сохраняется до даты окончания (end_date).
    /// </remarks>
    /// <param name="subscriptionId">Идентификатор подписки</param>
    /// <param name="userId">Идентификатор пользователя из заголовка X-User-Id</param>
    [HttpPost("{subscriptionId:guid}/cancel")]
    [ProducesResponseType(typeof(CancelResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(object), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Cancel(
        Guid subscriptionId,
        [FromHeader(Name = "X-User-Id")] Guid userId)
    {
        try
        {
            var result = await _service.CancelSubscriptionAsync(subscriptionId, userId);
            return Ok(result);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { error = ex.Message });
        }
    }

    /// <summary>
    /// Продлить подписку (создать новый платёж)
    /// </summary>
    /// <remarks>
    /// Создаёт новый платёж в ЮKassa для продления подписки.
    /// Возвращает paymentId и confirmationUrl для оплаты.
    /// </remarks>
    /// <param name="subscriptionId">Идентификатор подписки</param>
    [HttpPost("{subscriptionId:guid}/renew")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(object), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Renew(Guid subscriptionId)
    {
        try
        {
            var (paymentId, url) = await _service.RenewSubscriptionAsync(subscriptionId);
            return Ok(new { paymentId, confirmationUrl = url });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { error = ex.Message });
        }
    }
}