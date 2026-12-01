using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Restaurant.Application.DTOs;
using Restaurant.Application.Interfaces;
using Restaurant.Domain.Common;

namespace Restaurant.WebAPI.Controllers;

[ApiController]
[Route("api/v1/bills")]
[Authorize(Roles = SystemConstants.Roles.AdminManagerOrCashier)]
public class BillViewerController : ControllerBase
{
    private readonly IBillViewerService _billViewerService;
    private readonly ILogger<BillViewerController> _logger;

    public BillViewerController(IBillViewerService billViewerService, ILogger<BillViewerController> logger)
    {
        _billViewerService = billViewerService;
        _logger = logger;
    }

    [HttpPost("query")]
    public async Task<IActionResult> QueryBills([FromBody] BillQueryRequest request)
    {
        try
        {
            var data = await _billViewerService.QueryBillsAsync(request);
            return Ok(new { success = true, data });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error querying bills");
            return BadRequest(new { success = false, message = "Lỗi khi truy vấn danh sách hóa đơn." });
        }
    }

    [HttpGet]
    public async Task<IActionResult> GetAllBills([FromQuery] string? search, [FromQuery] int? status)
    {
        try
        {
            var data = await _billViewerService.QueryBillsAsync(new BillQueryRequest 
            { 
                SearchKeyword = search,
                OrderStatus = status,
                FromDate = DateTime.Today.AddDays(-60),
                PageSize = 100
            });
            return Ok(new { success = true, data });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting all bills");
            return BadRequest(new { success = false, message = "Lỗi khi lấy danh sách hóa đơn." });
        }
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetBillDetails(int id)
    {
        try
        {
            var data = await _billViewerService.GetBillDetailsAsync(id);
            if (data == null) return NotFound(new { success = false, message = "Không tìm thấy hóa đơn." });
            return Ok(new { success = true, data });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting bill details for {BillId}", id);
            return BadRequest(new { success = false, message = "Lỗi khi lấy chi tiết hóa đơn." });
        }
    }

    [HttpGet("{id}/k80")]
    public async Task<IActionResult> GetBillK80Receipt(int id)
    {
        try
        {
            var data = await _billViewerService.GetBillK80ReceiptAsync(id);
            if (data == null) return NotFound(new { success = false, message = "Không tìm thấy mẫu in cho hóa đơn." });
            return Ok(new { success = true, data });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting K80 receipt for {BillId}", id);
            return BadRequest(new { success = false, message = "Lỗi khi tạo mẫu in hóa đơn." });
        }
    }

    [HttpGet("/api/pos/orders")]
    [HttpGet("/api/v1/orders")]
    public async Task<IActionResult> GetOrdersHistory([FromQuery] string? search)
    {
        try
        {
            var req = new BillQueryRequest
            {
                SearchKeyword = search,
                Page = 1,
                PageSize = 200
            };
            var data = await _billViewerService.QueryBillsAsync(req);
            return Ok(data);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting orders history");
            return BadRequest(new { success = false, message = "Lỗi khi lấy lịch sử đơn hàng." });
        }
    }
}
