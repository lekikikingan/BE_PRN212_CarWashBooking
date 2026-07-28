using CarWasendhBooking.Models.Common;
using CarWasendhBooking.Models.DTOs;
using CarWasendhBooking.Models.Entities;
using CarWasendhBooking.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CarWasendhBooking.Controllers;

/// <summary>
/// Controller quản lý giao dịch dành cho Admin (Module MD-06).
/// US-21 (Xem danh sách giao dịch), US-22 (Lọc giao dịch theo trạng thái/ngày), US-23 (Xác nhận hoàn thành booking).
/// </summary>
[ApiController]
[Route("api/admin/transactions")]
[Authorize(Roles = "ADMIN")]
public class AdminTransactionController : ControllerBase
{
    private readonly IAdminTransactionService _service;

    public AdminTransactionController(IAdminTransactionService service) => _service = service;

    /// <summary>
    /// API Xem và lọc danh sách giao dịch (US-21 / BR-21, US-22 / BR-22).
    /// Endpoint: GET /api/admin/transactions?status=&amp;fromDate=&amp;toDate=
    /// </summary>
    /// <param name="search">
    /// String (tùy chọn) - NGUỒN: Query Parameter - Từ khóa tìm theo tên/email/số điện thoại khách hàng (khớp một phần).
    /// </param>
    /// <param name="status">
    /// String (tùy chọn) - NGUỒN: Query Parameter - Trạng thái cần lọc: PAID, COMPLETED, CANCELLED.
    /// </param>
    /// <param name="month">Int (tùy chọn) - NGUỒN: Query Parameter - Tháng cần lọc (1–12), dùng năm hiện tại.</param>
    /// <param name="today">Bool (tùy chọn) - NGUỒN: Query Parameter - True = chỉ lấy giao dịch hôm nay, ưu tiên hơn month.</param>
    /// <returns>
    /// ApiResponse&lt;List&lt;TransactionItemDto&gt;&gt;. Chỉ gồm booking PAID/COMPLETED thỏa điều kiện lọc.
    /// - 200 OK: trả về danh sách; nếu rỗng kèm message "Không có giao dịch phù hợp".
    /// - 400 Bad Request: status không hợp lệ hoặc month ngoài khoảng 1–12.
    /// </returns>
    [HttpGet]
    public async Task<IActionResult> GetTransactions(
        [FromQuery] string? search,
        [FromQuery] string? status,
        [FromQuery] int? month,
        [FromQuery] bool today = false)
    {
        var filter = new TransactionFilterDto
        {
            Search = search,
            Month = month,
            Today = today
        };

        // BR-22 — Validate status filter (nếu có)
        if (!string.IsNullOrWhiteSpace(status))
        {
            if (!Enum.TryParse<BookingStatus>(status, ignoreCase: true, out var parsedStatus)
                || (parsedStatus != BookingStatus.Paid
                    && parsedStatus != BookingStatus.Completed
                    && parsedStatus != BookingStatus.Cancelled))
            {
                return BadRequest(ApiResponse<List<TransactionItemDto>>.Fail(
                    400, "Trạng thái lọc không hợp lệ"));
            }

            filter.Status = parsedStatus;
        }

        // Validate tháng
        if (month.HasValue && (month.Value < 1 || month.Value > 12))
        {
            return BadRequest(ApiResponse<List<TransactionItemDto>>.Fail(400, "Tháng không hợp lệ. Chỉ chấp nhận từ 1 đến 12"));
        }

        var transactions = await _service.GetTransactionsAsync(filter);

        if (transactions.Count == 0)
        {
            return Ok(ApiResponse<List<TransactionItemDto>>.Ok(transactions, "Không có giao dịch phù hợp"));
        }

        return Ok(ApiResponse<List<TransactionItemDto>>.Ok(transactions, "Lấy danh sách giao dịch thành công"));
    }

    /// <summary>
    /// API Xác nhận hoàn thành một booking đã thanh toán (US-23 / BR-23).
    /// Endpoint: PATCH /api/admin/transactions/{id}/complete
    /// </summary>
    /// <param name="id">Int - NGUỒN: Route Parameter - Mã booking cần xác nhận hoàn thành.</param>
    /// <returns>
    /// ApiResponse&lt;CompleteBookingResultDto&gt;.
    /// - 200 OK: cập nhật thành công (PAID → COMPLETED, ghi CompletedAt).
    /// - 404 Not Found: booking không tồn tại ("Không tìm thấy booking").
    /// - 409 Conflict: booking không ở trạng thái PAID ("Chỉ có thể xác nhận hoàn thành cho booking đã thanh toán").
    /// </returns>
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetTransactionDetail(int id)
    {
        var detail = await _service.GetTransactionDetailAsync(id);
        if (detail == null)
            return NotFound(ApiResponse<TransactionDetailDto>.Fail(404, "Không tìm thấy giao dịch"));
        return Ok(ApiResponse<TransactionDetailDto>.Ok(detail, "Lấy chi tiết giao dịch thành công"));
    }

    [HttpPatch("{id:int}/complete")]
    public async Task<IActionResult> CompleteBooking(int id)
    {
        try
        {
            var result = await _service.CompleteBookingAsync(id);

            if (result == null)
            {
                return NotFound(ApiResponse<CompleteBookingResultDto>.Fail(404, "Không tìm thấy booking"));
            }

            return Ok(ApiResponse<CompleteBookingResultDto>.Ok(result, "Xác nhận hoàn thành booking thành công"));
        }
        catch (InvalidOperationException ex)
        {
            // BR-23 EXCEPTION 1 — Booking không ở trạng thái PAID
            return Conflict(ApiResponse<CompleteBookingResultDto>.Fail(409, ex.Message));
        }
    }
}
