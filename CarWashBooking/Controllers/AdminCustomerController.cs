using CarWasendhBooking.Models.Common;
using CarWasendhBooking.Models.DTOs;
using CarWasendhBooking.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CarWasendhBooking.Controllers;

/// <summary>
/// Controller quản lý khách hàng dành cho Admin (Module MD-06).
/// US-19 (Xem danh sách + Tìm kiếm/Lọc Customer), US-20 (Xem chi tiết Customer).
/// </summary>
[ApiController]
[Route("api/admin/customers")]
[Authorize(Roles = "ADMIN")]
public class AdminCustomerController : ControllerBase
{
    private readonly IAdminCustomerService _service;
    private readonly IBookingService _bookingService;

    public AdminCustomerController(IAdminCustomerService service, IBookingService bookingService)
    {
        _service = service;
        _bookingService = bookingService;
    }

    /// <summary>
    /// API Xem danh sách khách hàng, hỗ trợ tìm kiếm và lọc theo ngày đăng ký (US-19 / BR-19).
    /// Endpoint: GET /api/admin/customers?search=&amp;fromDate=&amp;toDate=
    /// </summary>
    /// <param name="search">
    /// String (tùy chọn) - NGUỒN: Query Parameter - Từ khóa tìm theo tên/email/số điện thoại (khớp một phần).
    /// </param>
    /// <param name="status">String (tùy chọn) - NGUỒN: Query Parameter - Trạng thái: ACTIVE, INACTIVE.</param>
    /// <param name="fromDate">DateOnly (tùy chọn) - NGUỒN: Query Parameter - Ngày đăng ký từ (yyyy-MM-dd).</param>
    /// <param name="toDate">DateOnly (tùy chọn) - NGUỒN: Query Parameter - Ngày đăng ký đến (yyyy-MM-dd).</param>
    /// <returns>
    /// ApiResponse&lt;List&lt;CustomerListItemDto&gt;&gt;. Data gồm danh sách user role = CUSTOMER thỏa điều kiện,
    /// sắp xếp theo ngày tạo giảm dần. Không bao gồm tài khoản Admin.
    /// - 200 OK: trả về danh sách; nếu rỗng kèm message "Không có khách hàng phù hợp".
    /// - 400 Bad Request: fromDate &gt; toDate hoặc status không hợp lệ.
    /// </returns>
    [HttpGet]
    public async Task<IActionResult> GetCustomers(
        [FromQuery] string? search,
        [FromQuery] string? status,
        [FromQuery] DateOnly? fromDate,
        [FromQuery] DateOnly? toDate)
    {
        // Validate status
        var validStatuses = new[] { "ACTIVE", "INACTIVE" };
        if (!string.IsNullOrWhiteSpace(status) && !validStatuses.Contains(status.ToUpper()))
        {
            return BadRequest(ApiResponse<List<CustomerListItemDto>>.Fail(400, "Trạng thái không hợp lệ. Chỉ chấp nhận: ACTIVE, INACTIVE"));
        }

        // Validate khoảng ngày
        if (fromDate.HasValue && toDate.HasValue && fromDate.Value > toDate.Value)
        {
            return BadRequest(ApiResponse<List<CustomerListItemDto>>.Fail(400, "Khoảng ngày không hợp lệ"));
        }

        var filter = new CustomerFilterDto
        {
            Search = search,
            Status = status,
            FromDate = fromDate,
            ToDate = toDate
        };

        var customers = await _service.GetCustomersAsync(filter);

        if (customers.Count == 0)
        {
            return Ok(ApiResponse<List<CustomerListItemDto>>.Ok(customers, "Không có khách hàng phù hợp"));
        }

        return Ok(ApiResponse<List<CustomerListItemDto>>.Ok(customers, "Lấy danh sách khách hàng thành công"));
    }

    /// <summary>
    /// API Xem chi tiết một khách hàng theo id (US-20 / BR-20).
    /// Endpoint: GET /api/admin/customers/{id}
    /// </summary>
    /// <param name="id">Int - NGUỒN: Route Parameter - Mã khách hàng cần xem chi tiết.</param>
    /// <returns>
    /// ApiResponse&lt;CustomerDetailDto&gt;. Data gồm: FullName, Phone, Email, LicensePlate, TotalPoints.
    /// - 200 OK: tìm thấy khách hàng.
    /// - 404 Not Found: id không tồn tại hoặc không phải role CUSTOMER ("Không tìm thấy khách hàng").
    /// </returns>
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetCustomerDetail(int id)
    {
        var customer = await _service.GetCustomerDetailAsync(id);

        // BR-20 EXCEPTION 1
        if (customer == null)
        {
            return NotFound(ApiResponse<CustomerDetailDto>.Fail(404, "Không tìm thấy khách hàng"));
        }

        return Ok(ApiResponse<CustomerDetailDto>.Ok(customer, "Lấy chi tiết khách hàng thành công"));
    }

    /// <summary>
    /// API Xem lịch sử đặt xe của một khách hàng.
    /// Endpoint: GET /api/admin/customers/{id}/bookings
    /// </summary>
    /// <param name="id">Int - NGUỒN: Route Parameter - Mã khách hàng.</param>
    /// <returns>
    /// ApiResponse&lt;List&lt;BookingHistoryItemDto&gt;&gt;.
    /// - 200 OK: danh sách booking (có thể rỗng nếu chưa có booking).
    /// - 404 Not Found: id không tồn tại hoặc không phải role CUSTOMER.
    /// </returns>
    [HttpGet("{id:int}/bookings")]
    public async Task<IActionResult> GetCustomerBookings(int id)
    {
        var customer = await _service.GetCustomerDetailAsync(id);

        if (customer == null)
            return NotFound(ApiResponse<List<BookingHistoryItemDto>>.Fail(404, "Không tìm thấy khách hàng"));

        var bookings = await _bookingService.GetBookingHistoryAsync(id);

        if (bookings.Count == 0)
            return Ok(ApiResponse<List<BookingHistoryItemDto>>.Ok(bookings, "Khách hàng chưa có lịch đặt xe"));

        return Ok(ApiResponse<List<BookingHistoryItemDto>>.Ok(bookings, "Lấy lịch sử đặt xe thành công"));
    }
}
