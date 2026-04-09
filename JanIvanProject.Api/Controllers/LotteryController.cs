using JanIvanProject.Api.Filters;
using JanIvanProject.Api.Models.Dto;
using JanIvanProject.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace JanIvanProject.Api.Controllers;

[ApiController]
[Route("api")]
public class LotteryController : ControllerBase
{
    private readonly ITicketService _ticketService;
    private readonly IDrawService _drawService;
    private readonly IPayoutService _payoutService;

    public LotteryController(
        ITicketService ticketService,
        IDrawService drawService,
        IPayoutService payoutService)
    {
        _ticketService = ticketService;
        _drawService = drawService;
        _payoutService = payoutService;
    }

    [HttpPost("buy-ticket")]
    public async Task<ActionResult<BuyTicketResponse>> BuyTicket(
        [FromBody] BuyTicketRequest request)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var result = await _ticketService.BuyTicketAsync(request);

        if (!result.Success)
            return BadRequest(result);

        return Ok(result);
    }

    [HttpGet("user-status")]
    public async Task<ActionResult<UserStatusResponse>> GetUserStatus(
        [FromQuery] string walletAddress)
    {
        if (string.IsNullOrWhiteSpace(walletAddress))
            return BadRequest("Wallet address is required.");

        var result = await _ticketService.GetUserStatusAsync(walletAddress);

        if (result == null)
            return NotFound(new { Message = "User not found." });

        return Ok(result);
    }

    [HttpGet("pot")]
    public async Task<ActionResult<PotResponse>> GetPot()
    {
        var result = await _ticketService.GetPotAsync();
        return Ok(result);
    }

    [HttpGet("history")]
    public async Task<ActionResult<HistoryResponse>> GetHistory()
    {
        var result = await _drawService.GetHistoryAsync();
        return Ok(result);
    }

    [HttpPost("draw")]
    [AdminApiKey]
    public async Task<ActionResult<DrawResponse>> ExecuteDraw()
    {
        var result = await _drawService.ExecuteDrawAsync();

        if (!result.Success)
            return BadRequest(result);

        if (result.DrawId.HasValue)
        {
            await _payoutService.ProcessPayoutsAsync(result.DrawId.Value);
        }

        return Ok(result);
    }
}
