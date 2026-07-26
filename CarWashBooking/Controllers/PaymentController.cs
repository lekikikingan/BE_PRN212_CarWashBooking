using System.Security.Claims;
using CarWasendhBooking.Models.DTOs;
using CarWasendhBooking.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CarWasendhBooking.Controllers;

[ApiController]
[Route("api/payments")]
[Authorize(Roles = "CUSTOMER")] // Note: standard role names in Roles table seed are "CUSTOMER" and "ADMIN" in uppercase
public class PaymentController : ControllerBase
{
    private readonly IPaymentService _paymentService;

    public PaymentController(IPaymentService paymentService)
    {
        _paymentService = paymentService;
    }

    /**
     * // comment by Tài: Lấy tổng điểm thưởng hiện có của customer
     * @author Tài
     * @version 1.0
     */
    [HttpGet("reward-points")]
    public async Task<IActionResult> GetRewardPoints()
    {
        try
        {
            var userId = GetCurrentUserId();
            var result = await _paymentService.GetRewardPointsAsync(userId);
            return Ok(new
            {
                success = true,
                message = "Lấy điểm thưởng thành công",
                data = result
            });
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(401, new
            {
                success = false,
                message = ex.Message,
                errorCode = "UNAUTHORIZED"
            });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new
            {
                success = false,
                message = ex.Message,
                errorCode = "USER_NOT_FOUND"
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

    /**
     * // comment by Tài: Thanh toán cho booking
     * @author Tài
     * @version 1.0
     */
    [HttpPost("pay")]
    public async Task<IActionResult> Pay([FromBody] PayRequest request)
    {
        try
        {
            var userId = GetCurrentUserId();
            var result = await _paymentService.ProcessPaymentAsync(userId, request);
            return Ok(new
            {
                success = true,
                message = "Payment successful",
                data = result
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
            // Trả về HTTP 404 Not Found nếu không tìm thấy booking hoặc gói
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
        catch (ArgumentException ex)
        {
            // Trả về HTTP 400 Bad Request nếu điểm thưởng không hợp lệ (số âm, vượt quá điểm hiện có, vượt quá giá gói)
            return BadRequest(new
            {
                success = false,
                message = ex.Message,
                errorCode = "BAD_REQUEST"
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
