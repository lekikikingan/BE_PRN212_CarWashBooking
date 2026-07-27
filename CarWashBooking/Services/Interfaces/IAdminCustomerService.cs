using CarWasendhBooking.Models.DTOs;

namespace CarWasendhBooking.Services;

/// <summary>
/// Quản lý khách hàng từ phía Admin: xem danh sách và chi tiết.
/// Chỉ trả về user có role = CUSTOMER, không bao gồm ADMIN.
/// US-19 (Customer List + Search/Filter), US-20 (Customer Detail).
/// </summary>
public interface IAdminCustomerService
{
    /// <summary>
    /// Lấy danh sách khách hàng (role = CUSTOMER) theo điều kiện tìm kiếm/lọc, sắp xếp theo ngày tạo giảm dần (US-19 / BR-19).
    /// Khi filter null hoặc mọi trường của filter null → trả về toàn bộ danh sách khách hàng.
    /// </summary>
    /// <param name="filter">Điều kiện tìm kiếm (tên/email/phone) và/hoặc lọc theo ngày đăng ký. Có thể null.</param>
    /// <returns>Danh sách CustomerListItemDto. Trả về danh sách rỗng nếu không có khách hàng nào thỏa điều kiện.</returns>
    Task<List<CustomerListItemDto>> GetCustomersAsync(CustomerFilterDto? filter = null);

    /// <summary>
    /// Lấy thông tin chi tiết một khách hàng theo id (US-20 / BR-20).
    /// </summary>
    /// <param name="customerId">Mã khách hàng cần xem chi tiết.</param>
    /// <returns>
    /// CustomerDetailDto nếu tìm thấy user có id tương ứng và role = CUSTOMER;
    /// null nếu không tồn tại hoặc user không phải khách hàng.
    /// </returns>
    Task<CustomerDetailDto?> GetCustomerDetailAsync(int customerId);
}
