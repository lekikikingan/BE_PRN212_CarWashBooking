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

    public AdminCustomerController(IAdminCustomerService service) => _service = service;

    /// <summary>
    /// API Xem danh sách khách hàng, hỗ trợ tìm kiếm và lọc theo ngày đăng ký (US-19 / BR-19).
    /// Endpoint: GET /api/admin/customers?search=&amp;fromDate=&amp;toDate=
    /// </summary>
    /// <param name="search">
    /// String (tùy chọn) - NGUỒN: Query Parameter - Từ khóa tìm theo tên/email/số điện thoại (khớp một phần).
    /// </param>
    /// <param name="fromDate">DateOnly (tùy chọn) - NGUỒN: Query Parameter - Ngày đăng ký từ (yyyy-MM-dd).</param>
    /// <param name="toDate">DateOnly (tùy chọn) - NGUỒN: Query Parameter - Ngày đăng ký đến (yyyy-MM-dd).</param>
    /// <returns>
    /// ApiResponse&lt;List&lt;CustomerListItemDto&gt;&gt;. Data gồm danh sách user role = CUSTOMER thỏa điều kiện,
    /// sắp xếp theo ngày tạo giảm dần. Không bao gồm tài khoản Admin.
    /// - 200 OK: trả về danh sách; nếu rỗng kèm message "Không có khách hàng phù hợp".
    /// - 400 Bad Request: fromDate &gt; toDate ("Khoảng ngày không hợp lệ").
    /// </returns>
    [HttpGet]
    public async Task<IActionResult> GetCustomers(
        [FromQuery] string? search,
        [FromQuery] DateOnly? fromDate,
        [FromQuery] DateOnly? toDate)
    {
        // Validate khoảng ngày
        if (fromDate.HasValue && toDate.HasValue && fromDate.Value > toDate.Value)
        {
            return BadRequest(ApiResponse<List<CustomerListItemDto>>.Fail(400, "Khoảng ngày không hợp lệ"));
        }

        var filter = new CustomerFilterDto
        {
            Search = search,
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
}
