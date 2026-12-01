using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using Restaurant.Application.DTOs;
using Restaurant.Application.Interfaces;
using Restaurant.Application.Resources;
using Restaurant.Domain.Common;

namespace Restaurant.WebAPI.Controllers;

[ApiController]
[Route("api/v1/loyalty")]
[Authorize]
public class LoyaltyController : ControllerBase
{
    private readonly ILoyaltyService _loyaltyService;
    private readonly IStringLocalizer<SharedResources> _localizer;

    public LoyaltyController(ILoyaltyService loyaltyService, IStringLocalizer<SharedResources> localizer)
    {
        _loyaltyService = loyaltyService;
        _localizer = localizer;
    }

    [HttpGet("customers")]
    [Authorize(Roles = SystemConstants.Roles.AdminOrManager)]
    public async Task<IActionResult> GetCustomers()
    {
        var customers = await _loyaltyService.GetAllCustomersAsync();
        return Ok(customers);
    }

    [HttpPost("customers/{customerId:int}/point-adjustments")]
    [Authorize(Roles = SystemConstants.Roles.Admin)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> AdjustCustomerPointsAsync(int customerId,
        [FromBody] CustomerPointsAdjustmentRequest request,
        [FromHeader(Name = CustomerPointsAdjustmentRequest.IDEMPOTENCY_HEADER)] Guid operationId,
        CancellationToken cancellationToken)
    {
        if (operationId.Version != 4)
        {
            return BadRequest(new { success = false, data = (object?)null,
                error = new { code = "INVALID_IDEMPOTENCY_KEY", message = _localizer["Customer_Adjust_Key_Error"].Value },
                traceId = HttpContext.TraceIdentifier });
        }

        var customer = await _loyaltyService.AdjustCustomerPointsAsync(customerId, request, operationId,
            cancellationToken);
        return customer is null ? NotFound() : Ok(new { success = true, data = customer, error = (object?)null });
    }

    [HttpDelete("customers/{customerId:int}")]
    [Authorize(Roles = SystemConstants.Roles.Admin)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeactivateCustomerAsync(int customerId, CancellationToken cancellationToken)
    {
        var deactivated = await _loyaltyService.DeactivateCustomerAsync(customerId, cancellationToken);
        return deactivated ? NoContent() : NotFound();
    }

    [HttpPut("customers/{customerId:int}/reactivate")]
    [Authorize(Roles = SystemConstants.Roles.Admin)]
    public async Task<IActionResult> ReactivateCustomerAsync(int customerId, CancellationToken cancellationToken)
    {
        return await _loyaltyService.ReactivateCustomerAsync(customerId, cancellationToken)
            ? NoContent() : NotFound();
    }

    [HttpGet("customers/{customerId:int}/points-history")]
    [Authorize(Roles = SystemConstants.Roles.AdminOrManager)]
    public async Task<IActionResult> GetPointsHistoryAsync(int customerId, CancellationToken cancellationToken)
    {
        return Ok(await _loyaltyService.GetCustomerPointsHistoryAsync(customerId, cancellationToken));
    }

    [HttpGet("customers/by-phone/{phoneNumber}")]
    public async Task<IActionResult> GetCustomerByPhone(string phoneNumber)
    {
        var customer = await _loyaltyService.GetCustomerByPhoneAsync(phoneNumber);
        if (customer == null)
        {
            return NotFound(new
            {
                success = false,
                data = (object?)null,
                error = new
                {
                    code = "CUSTOMER_NOT_FOUND",
                    message = "Khách hàng không tồn tại."
                },
                timestamp = DateTime.UtcNow
            });
        }

        return Ok(new
        {
            success = true,
            data = customer,
            error = (object?)null,
            timestamp = DateTime.UtcNow
        });
    }

    [HttpPost("customers")]
    public async Task<IActionResult> CreateCustomer([FromBody] CreateCustomerRequest request)
    {
        var result = await _loyaltyService.CreateCustomerAsync(request);
        return Ok(new
        {
            success = true,
            data = result,
            error = (object?)null,
            timestamp = DateTime.UtcNow
        });
    }

    [HttpPost("redeem")]
    public IActionResult RedeemPoints([FromBody] RedeemPointsRequest request)
    {
        return BadRequest(new
        {
            success = false,
            data = (object?)null,
            error = new
            {
                code = "REDEEM_FAILED",
                message = "Vui lòng chỉ định CustomerId để đổi điểm."
            },
            timestamp = DateTime.UtcNow
        });
    }

    [HttpPost("redeem/{customerId}")]
    public async Task<IActionResult> RedeemPointsForCustomer(int customerId, [FromBody] RedeemPointsRequest request)
    {
        try
        {
            var success = await _loyaltyService.RedeemPointsAsync(customerId, request);
            if (!success)
            {
                return BadRequest(new
                {
                    success = false,
                    data = (object?)null,
                    error = new
                    {
                        code = "REDEEM_FAILED",
                        message = "Đổi điểm không thành công."
                    },
                    timestamp = DateTime.UtcNow
                });
            }

            return Ok(new
            {
                success = true,
                data = new { message = "Đổi điểm giảm giá thành công." },
                error = (object?)null,
                timestamp = DateTime.UtcNow
            });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new
            {
                success = false,
                data = (object?)null,
                error = new
                {
                    code = "INSUFFICIENT_LOYALTY_POINTS",
                    message = ex.Message
                },
                timestamp = DateTime.UtcNow
            });
        }
    }
}
