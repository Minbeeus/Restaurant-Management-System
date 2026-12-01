using Restaurant.Domain.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Restaurant.Application.DTOs;
using Restaurant.Application.Interfaces;

namespace Restaurant.WebAPI.Controllers;

[ApiController]
[Route("api/v1/tables")]
public class TablesController : ControllerBase
{
    private readonly ITableService _tableService;
    private readonly IConfiguration _configuration;
    private readonly ILogger<TablesController> _logger;

    public TablesController(ITableService tableService, IConfiguration configuration, ILogger<TablesController> logger)
    {
        _tableService = tableService;
        _configuration = configuration;
        _logger = logger;
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> GetAll([FromQuery] int? areaId = null, [FromQuery] int? status = null)
    {
        var tables = await _tableService.GetAllAsync();
        
        if (areaId.HasValue)
        {
            tables = tables.Where(t => t.AreaId == areaId.Value).ToList();
        }
        
        if (status.HasValue)
        {
            tables = tables.Where(t => t.Status == status.Value).ToList();
        }

        return Ok(tables);
    }

    [HttpGet("area/{areaId}")]
    [AllowAnonymous]
    public async Task<IActionResult> GetByAreaId(int areaId)
    {
        var tables = await _tableService.GetByAreaIdAsync(areaId);
        return Ok(tables);
    }

    [HttpGet("{id}")]
    [AllowAnonymous]
    public async Task<IActionResult> GetById(int id)
    {
        var table = await _tableService.GetByIdAsync(id);
        if (table == null) return NotFound(new { message = "Không tìm thấy bàn ăn." });

        return Ok(table);
    }

    [HttpPost]
    [Authorize(Roles = SystemConstants.Roles.AdminOrManager)]
    public async Task<IActionResult> Create([FromBody] CreateTableRequest request)
    {
        try
        {
            var result = await _tableService.CreateAsync(request);
            return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPut("{id}")]
    [Authorize(Roles = SystemConstants.Roles.AdminOrManager)]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateTableRequest request)
    {
        try
        {
            var result = await _tableService.UpdateAsync(id, request);
            if (result == null) return NotFound(new { message = "Không tìm thấy bàn ăn." });

            return Ok(result);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpDelete("{id}")]
    [Authorize(Roles = SystemConstants.Roles.AdminOrManager)]
    public async Task<IActionResult> Delete(int id)
    {
        var success = await _tableService.DeleteAsync(id);
        if (!success) return NotFound(new { message = "Không tìm thấy bàn ăn." });

        return NoContent();
    }

    [HttpGet("{id}/qr-code")]
    [AllowAnonymous]
    public async Task<IActionResult> GetQrCode(int id, [FromQuery] string? baseUrl = null)
    {
        try
        {
            string? effectiveBaseUrl = null;

            // 1. Ưu tiên cao nhất: Client Frontend chủ động gửi baseUrl thực tế đang mở (từ NavigationManager.BaseUri)
            if (!string.IsNullOrWhiteSpace(baseUrl) && Uri.TryCreate(baseUrl, UriKind.Absolute, out var clientUri))
            {
                effectiveBaseUrl = $"{clientUri.Scheme}://{clientUri.Authority}";
            }

            // 2. Tự động nhận diện từ Referer hoặc Origin header của trình duyệt
            if (string.IsNullOrWhiteSpace(effectiveBaseUrl))
            {
                var referer = Request.Headers["Referer"].ToString();
                if (!string.IsNullOrWhiteSpace(referer) && Uri.TryCreate(referer, UriKind.Absolute, out var refererUri))
                {
                    effectiveBaseUrl = $"{refererUri.Scheme}://{refererUri.Authority}";
                }
                else
                {
                    var origin = Request.Headers["Origin"].ToString();
                    if (!string.IsNullOrWhiteSpace(origin) && Uri.TryCreate(origin, UriKind.Absolute, out var originUri))
                    {
                        effectiveBaseUrl = $"{originUri.Scheme}://{originUri.Authority}";
                    }
                }
            }

            // 3. Đọc từ biến cấu hình FrontendBaseUrl / PublicAppUrl (nếu quản trị viên chỉ định domain cố định)
            if (string.IsNullOrWhiteSpace(effectiveBaseUrl))
            {
                var configuredUrl = _configuration["FrontendBaseUrl"] ?? _configuration["PublicAppUrl"];
                if (!string.IsNullOrWhiteSpace(configuredUrl))
                {
                    effectiveBaseUrl = configuredUrl.TrimEnd('/');
                }
            }

            // 4. Nhận diện từ Reverse Proxy headers (Nginx / Cloudflare / IIS)
            if (string.IsNullOrWhiteSpace(effectiveBaseUrl))
            {
                var forwardedProto = Request.Headers["X-Forwarded-Proto"].FirstOrDefault() ?? Request.Scheme;
                var forwardedHost = Request.Headers["X-Forwarded-Host"].FirstOrDefault() ?? Request.Host.Value;
                effectiveBaseUrl = $"{forwardedProto}://{forwardedHost}";
            }

            effectiveBaseUrl = effectiveBaseUrl.TrimEnd('/');

            var table = await _tableService.GetByIdAsync(id);
            if (table == null)
            {
                return NotFound(new { message = $"Không tìm thấy bàn ăn có mã #{id}." });
            }

            var qrImageBytes = await _tableService.GetTableQrCodeImageAsync(id, effectiveBaseUrl);
            if (qrImageBytes == null || qrImageBytes.Length == 0)
            {
                _logger.LogWarning("Không thể sinh mã QR cho bàn {TableId} với baseUrl {BaseUrl}", id, effectiveBaseUrl);
                return StatusCode(500, new { message = "Không thể sinh mã QR cho bàn ăn." });
            }

            var safeTableName = string.Concat(table.Name.Split(Path.GetInvalidFileNameChars())).Replace(" ", "_");
            return File(qrImageBytes, "image/png", $"QR_Ban_{safeTableName}.png");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi sinh mã QR cho bàn {TableId}", id);
            return StatusCode(500, new { message = "Lỗi hệ thống khi sinh mã QR, vui lòng thử lại sau." });
        }
    }
}
