using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebPoker.PaymentServices;
using WebPoker.DepositRequest;

namespace WebPoker.Controllers;

[ApiController, Authorize, Route("api/payment")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class PaymentController(PaymentMethod payments, IWebHostEnvironment environment) : ControllerBase
{
    [HttpPost("deposit")]
    public async Task<IActionResult> Deposit([FromBody] DepositRequest.DepositRequest request)
    {
        if (!environment.IsDevelopment()) return NotFound();
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var playerId))
            return Unauthorized();

        try
        {
            var payment = await payments.PayAsync(playerId, request.BankCardId, request.Amount, request.Cvv);
            return Ok(new { payment.TransactionId, payment.CodeExpiresAt, Status = payment.Status.ToString() });
        }
        catch (PaymentException error)
        {
            return BadRequest(error.Message);
        }
    }

    [HttpPost("confirm")]
    public async Task<IActionResult> Confirm([FromBody] ConfirmRequest request)
    {
        if (!environment.IsDevelopment()) return NotFound();
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var playerId))
            return Unauthorized();

        try
        {
            var payment = await payments.ConfirmPaymentAsync(playerId, request.TransactionId, request.Code);
            return Ok(new { payment.TransactionId, Chips = payment.AmountAmd, Status = payment.Status.ToString() });
        }
        catch (PaymentException error)
        {
            return BadRequest(error.Message);
        }
    }
}
