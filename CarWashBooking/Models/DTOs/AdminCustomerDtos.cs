namespace CarWasendhBooking.Models.DTOs;

/// <summary>
/// DTO trả về mỗi dòng trong danh sách khách hàng cho Admin (US-19 / BR-19).
/// </summary>
public class CustomerListItemDto
{
    /// <summary>Mã định danh khách hàng.</summary>
    public int Id { get; set; }

    /// <summary>Email đăng nhập của khách hàng.</summary>
    public string Email { get; set; } = string.Empty;

    /// <summary>Họ và tên đầy đủ.</summary>
    public string FullName { get; set; } = string.Empty;

    /// <summary>Số điện thoại (có thể null).</summary>
    public string? Phone { get; set; }

    /// <summary>Tổng điểm thưởng hiện có.</summary>
    public int TotalPoints { get; set; }

    /// <summary>Trạng thái hoạt động: ACTIVE (đã có booking), INACTIVE (chưa có booking).</summary>
    public string Status { get; set; } = string.Empty;

    /// <summary>Thời điểm đăng ký tài khoản (dùng để hiển thị và lọc theo ngày).</summary>
    public DateTime CreatedAt { get; set; }
}

/// <summary>
/// DTO trả về thông tin chi tiết của một khách hàng cho Admin (US-20 / BR-20).
/// </summary>
public class CustomerDetailDto
{
    /// <summary>Họ và tên đầy đủ.</summary>
    public string FullName { get; set; } = string.Empty;

    /// <summary>Số điện thoại (có thể null).</summary>
    public string? Phone { get; set; }

    /// <summary>Email đăng nhập.</summary>
    public string Email { get; set; } = string.Empty;

    /// <summary>Biển số xe (có thể null).</summary>
    public string? LicensePlate { get; set; }

    /// <summary>Tổng điểm thưởng hiện có.</summary>
    public int TotalPoints { get; set; }
}

/// <summary>
/// DTO nhận điều kiện tìm kiếm và lọc danh sách khách hàng từ Admin (US-19 mở rộng).
/// Tất cả tham số đều tùy chọn; kết hợp bằng logic AND.
/// </summary>
public class CustomerFilterDto
{
    /// <summary>
    /// Từ khóa tìm kiếm — khớp một phần (không phân biệt hoa thường) với
    /// Họ tên, Email hoặc Số điện thoại. Null/rỗng = không tìm kiếm.
    /// </summary>
    public string? Search { get; set; }

    /// <summary>Lọc theo trạng thái hoạt động. Giá trị hợp lệ: ACTIVE, INACTIVE. Null = không lọc.</summary>
    public string? Status { get; set; }

    /// <summary>Lọc theo ngày đăng ký từ (bao gồm). Null = không giới hạn cận dưới.</summary>
    public DateOnly? FromDate { get; set; }

    /// <summary>Lọc theo ngày đăng ký đến (bao gồm). Null = không giới hạn cận trên.</summary>
    public DateOnly? ToDate { get; set; }
}
