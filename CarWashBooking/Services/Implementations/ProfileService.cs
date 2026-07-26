using System.Text.RegularExpressions;
using CarWasendhBooking.Data;
using CarWasendhBooking.Models.DTOs;
using Microsoft.EntityFrameworkCore;

namespace CarWasendhBooking.Services;

public class ProfileService : IProfileService
{
    private readonly CarWashDbContext _context;

    public ProfileService(CarWashDbContext context) => _context = context;

    public async Task<ProfileResponse> GetProfileAsync(int userId)
    {
        var user = await _context.Users
            .AsNoTracking()
            .Include(u => u.Role)
            .FirstOrDefaultAsync(u => u.Id == userId)
            ?? throw new KeyNotFoundException("Không tìm thấy người dùng");

        return new ProfileResponse
        {
            UserId       = user.Id,
            FullName     = user.FullName,
            Email        = user.Email,
            Phone        = user.Phone,
            LicensePlate = user.LicensePlate,
            Role         = user.Role.Name,
            TotalPoints  = user.TotalPoints
        };
    }

    public async Task<ProfileResponse> UpdateProfileAsync(int userId, UpdateProfileRequest request)
    {
        var user = await _context.Users.FindAsync(userId)
            ?? throw new KeyNotFoundException("Không tìm thấy người dùng");

        if (!string.IsNullOrEmpty(request.Phone) && !Regex.IsMatch(request.Phone, @"^0\d{9}$"))
            throw new ArgumentException("Số điện thoại không hợp lệ");

        if (!request.Email.Equals(user.Email, StringComparison.OrdinalIgnoreCase))
        {
            if (await _context.Users.AnyAsync(u => u.Id != userId && u.Email == request.Email))
                throw new InvalidOperationException("Email đã được sử dụng");
        }

        user.FullName = request.FullName;
        user.Email    = request.Email;
        user.Phone    = request.Phone;

        if (!string.IsNullOrEmpty(request.NewPassword))
        {
            if (string.IsNullOrEmpty(request.CurrentPassword))
                throw new ArgumentException("Vui lòng nhập mật khẩu hiện tại");

            if (!BCrypt.Net.BCrypt.Verify(request.CurrentPassword, user.PasswordHash))
                throw new ArgumentException("Mật khẩu hiện tại không đúng");

            if (request.NewPassword.Length < 8)
                throw new ArgumentException("Mật khẩu mới phải có tối thiểu 8 ký tự");

            user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.NewPassword);
        }

        await _context.SaveChangesAsync();

        return await GetProfileAsync(userId);
    }
}
