using System.Security.Claims;
using CarWasendhBooking.Models.DTOs;
using CarWasendhBooking.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CarWasendhBooking.Controllers;

[ApiController]
[Route("api/bookings")]
[Authorize(Roles = "CUSTOMER")]
public class BookingController : ControllerBase
{
    private readonly IBookingService _bookingService;

    public BookingController(IBookingService bookingService)
    {
        _bookingService = bookingService;
    }

    /// US-10: Lấy danh sách 24 khung giờ của ngày, đánh dấu Available/Booked.
    [HttpGet("timeslots")]
    public async Task<IActionResult> GetTimeSlots([FromQuery] DateOnly? date)
    {
        if (date == null)
            return BadRequest(new { success = false, message = "date is required", errorCode = "BAD_REQUEST" });

        var today = DateOnly.FromDateTime(DateTime.Now);

        if (date.Value < today)
            return BadRequest(new { success = false, message = "You cannot book an appointment for a date in the past", errorCode = "BAD_REQUEST" });

        if (date.Value > today.AddDays(2))
            return BadRequest(new { success = false, message = "Only bookings up to 2 days in advance are allowed", errorCode = "BAD_REQUEST" });

        try
        {
            var slots = await _bookingService.GetTimeSlotsAsync(date.Value);
            return Ok(new { success = true, message = "Lấy danh sách khung giờ thành công", data = slots });
        }
        catch (Exception)
        {
            return StatusCode(500, new { success = false, message = "Đã xảy ra lỗi hệ thống.", errorCode = "INTERNAL_SERVER_ERROR" });
        }
    }

    /// US-11: Tạo booking mới.
    [HttpPost]
    public async Task<IActionResult> CreateBooking([FromBody] CreateBookingRequest request)
    {
        try
        {
            var userId = GetCurrentUserId();
            var result = await _bookingService.CreateBookingAsync(userId, request);
            return Ok(new { success = true, message = "Booking confirmed. Please complete payment.", data = result });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { success = false, message = ex.Message, errorCode = "BAD_REQUEST" });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { success = false, message = ex.Message, errorCode = "NOT_FOUND" });
        }
        catch (InvalidOperationException ex)
        {
            return StatusCode(409, new { success = false, message = ex.Message, errorCode = "CONFLICT" });
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(401, new { success = false, message = ex.Message, errorCode = "UNAUTHORIZED" });
        }
        catch (Exception)
        {
            return StatusCode(500, new { success = false, message = "Đã xảy ra lỗi hệ thống.", errorCode = "INTERNAL_SERVER_ERROR" });
        }
    }

    /// US-12: Xem lịch sử booking của customer hiện tại.
    [HttpGet]
    public async Task<IActionResult> GetBookingHistory()
    {
        try
        {
            var userId = GetCurrentUserId();
            var result = await _bookingService.GetBookingHistoryAsync(userId);

            if (result.Count == 0)
                return Ok(new { success = true, message = "You have no bookings yet", data = result });

            return Ok(new { success = true, message = "Lấy lịch sử booking thành công", data = result });
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(401, new { success = false, message = ex.Message, errorCode = "UNAUTHORIZED" });
        }
        catch (Exception)
        {
            return StatusCode(500, new { success = false, message = "Đã xảy ra lỗi hệ thống.", errorCode = "INTERNAL_SERVER_ERROR" });
        }
    }

    /**
     * // comment by Tài: Hủy lịch đặt xe
     * @author Tài
     * @version 1.0
     */
    [HttpPost("{bookingId}/cancel")]
    public async Task<IActionResult> CancelBooking(int bookingId)
    {
        try
        {
            var userId = GetCurrentUserId();
            await _bookingService.CancelBookingAsync(userId, bookingId);
            return Ok(new
            {
                success = true,
                message = "Booking cancelled successfully"
            });
        }
        catch (UnauthorizedAccessException ex)
        {
            // Trả về HTTP 403 Forbidden nếu không phải chủ sở hữu booking
            return StatusCode(403, new
            {
                success = false,
                message = ex.Message,
                errorCode = "FORBIDDEN"
            });
        }
        catch (KeyNotFoundException ex)
        {
            // Trả về HTTP 404 Not Found nếu không tìm thấy booking
            return NotFound(new
            {
                success = false,
                message = ex.Message,
                errorCode = "NOT_FOUND"
            });
        }
        catch (InvalidOperationException ex)
        {
            // Trả về HTTP 409 Conflict nếu booking không ở trạng thái PendingPayment
            return StatusCode(409, new
            {
                success = false,
                message = ex.Message,
                errorCode = "CONFLICT"
            });
        }
        catch (Exception)
        {
            return StatusCode(500, new
            {
                success = false,
                message = "Đã xảy ra lỗi hệ thống.",
                errorCode = "INTERNAL_SERVER_ERROR"
            });
        }
    }

    private int GetCurrentUserId()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out var userId))
        {
            throw new UnauthorizedAccessException("Phiên đăng nhập không hợp lệ hoặc đã hết hạn.");
        }
        return userId;
    }
}
