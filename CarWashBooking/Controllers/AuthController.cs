using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using CarWashBooking.DTOs;
using CarWasendhBooking.Data;
using CarWasendhBooking.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace CarWasendhBooking.Controllers;

[Route("api/[controller]")]
[ApiController]
public class AuthController : ControllerBase
{
    private readonly CarWashDbContext _context;

    public AuthController(CarWashDbContext context) => _context = context;

    [HttpPost("signup")]
    public async Task<IActionResult> Register([FromBody] UserDto dto)
    {
        var emailRegex = @"^[^\s@]+@[^\s@]+\.[^\s@]+$";
        if (!Regex.IsMatch(dto.Email, emailRegex))
            return BadRequest(new { success = false, message = "Email không đúng định dạng" });

        if (await _context.Users.AnyAsync(u => u.Email == dto.Email))
            return Conflict(new { success = false, message = "Email đã được sử dụng" });

        if (!string.IsNullOrEmpty(dto.Phone))
        {
            if (!Regex.IsMatch(dto.Phone, @"^0\d{9}$"))
                return BadRequest(new { success = false, message = "Số điện thoại không hợp lệ" });

            if (await _context.Users.AnyAsync(u => u.Phone == dto.Phone))
                return Conflict(new { success = false, message = "Số điện thoại đã được sử dụng" });
        }

        if (string.IsNullOrEmpty(dto.Password) || dto.Password.Length < 8)
            return BadRequest(new { success = false, message = "Mật khẩu phải có tối thiểu 8 ký tự" });

        var customerRole = await _context.Roles.FirstAsync(r => r.Name == "CUSTOMER");

        var user = new User
        {
            Email = dto.Email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password),
            FullName = dto.FullName,
            Phone = dto.Phone,
            RoleId = customerRole.Id
        };
        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        string sessionId = Convert.ToHexString(RandomNumberGenerator.GetBytes(32)).ToLower();
        _context.Sessions.Add(new Session
        {
            SessionId = sessionId,
            UserId = user.Id,
            ExpiresAt = DateTime.UtcNow.AddHours(8)
        });
        await _context.SaveChangesAsync();

        SetSessionCookie(sessionId, DateTime.UtcNow.AddHours(8));

        return StatusCode(201, new
        {
            success = true,
            message = "Đăng ký thành công!",
            data = new
            {
                sessionId,
                userId = user.Id.ToString(),
                fullName = user.FullName,
                email = user.Email,
                role = customerRole.Name,
                totalPoints = 0
            }
        });
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginDto dto)
    {
        var user = await _context.Users
            .Include(u => u.Role)
            .FirstOrDefaultAsync(u => u.Email == dto.Email);

        if (user == null || !BCrypt.Net.BCrypt.Verify(dto.Password, user.PasswordHash))
            return Unauthorized(new { success = false, message = "Email hoặc mật khẩu không đúng" });

        string sessionId = Convert.ToHexString(RandomNumberGenerator.GetBytes(32)).ToLower();
        _context.Sessions.Add(new Session
        {
            SessionId = sessionId,
            UserId = user.Id,
            ExpiresAt = DateTime.UtcNow.AddHours(8)
        });
        await _context.SaveChangesAsync();

        SetSessionCookie(sessionId, DateTime.UtcNow.AddHours(8));

        return Ok(new
        {
            success = true,
            message = "Đăng nhập thành công",
            data = new
            {
                sessionId,
                userId = user.Id.ToString(),
                fullName = user.FullName,
                email = user.Email,
                role = user.Role.Name,
                totalPoints = user.TotalPoints
            }
        });
    }

    [Authorize]
    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        if (Request.Cookies.TryGetValue("session_id", out var sessionId))
            await _context.Sessions.Where(s => s.SessionId == sessionId).ExecuteDeleteAsync();

        return Ok(new { success = true, message = "Đăng xuất thành công" });
    }

    [Authorize]
    [HttpPut("profile")]
    public async Task<IActionResult> UpdateProfile([FromBody] UserDto dto)
    {
        if (!int.TryParse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var userId))
            return Unauthorized(new { message = "Phiên đăng nhập không hợp lệ hoặc đã hết hạn" });

        var user = await _context.Users.FindAsync(userId);
        if (user == null)
            return NotFound(new { message = "Không tìm thấy người dùng" });

        var phoneRegex = @"^0\d{9}$";
        if (!string.IsNullOrEmpty(dto.Phone))
        {
            if (!Regex.IsMatch(dto.Phone, phoneRegex))
                return BadRequest(new { message = "Số điện thoại không hợp lệ" });

            if (await _context.Users.AnyAsync(u => u.Id != userId && u.Phone == dto.Phone))
                return Conflict(new { message = "Số điện thoại đã được sử dụng" });
        }

        if (!dto.Email.Equals(user.Email, StringComparison.OrdinalIgnoreCase))
        {
            if (await _context.Users.AnyAsync(u => u.Id != userId && u.Email == dto.Email))
                return Conflict(new { message = "Email đã được sử dụng" });
        }

        user.FullName = dto.FullName;
        user.Email = dto.Email;
        user.Phone = dto.Phone;
        await _context.SaveChangesAsync();

        return Ok(new { message = "Cập nhật thông tin thành công!", user = new { user.Email, user.FullName, user.Phone } });
    }

    /// <summary>
    /// Ghi sessionId vào cookie "session_id" trên trình duyệt của client.
    ///
    /// Cơ chế hoạt động:
    ///   1. Server gọi hàm này sau khi tạo Session thành công trong DB.
    ///   2. ASP.NET Core tự thêm header "Set-Cookie: session_id=&lt;value&gt;" vào HTTP response.
    ///   3. Trình duyệt nhận response → lưu cookie tự động.
    ///   4. Mọi request tiếp theo, trình duyệt tự đính kèm cookie này vào header "Cookie".
    ///   5. SessionAuthHandler đọc "session_id" từ cookie, tra bảng Sessions trong DB,
    ///      nếu hợp lệ và chưa hết hạn → populate User.Claims → [Authorize] hoạt động.
    ///
    /// Các tuỳ chọn bảo mật:
    ///   - HttpOnly : JS phía client không đọc được cookie → chống XSS.
    ///   - Secure   : Chỉ gửi cookie qua HTTPS (tắt khi dev localhost, bật khi production).
    ///   - SameSite : Lax = cookie được gửi khi navigate sang site, nhưng không gửi
    ///                trong cross-site POST → giảm nguy cơ CSRF.
    ///   - Expires  : Cookie tự xoá ở trình duyệt sau thời điểm này (khớp với ExpiresAt trong DB).
    /// </summary>
    private void SetSessionCookie(string sessionId, DateTime expiresAt)
    {
        Response.Cookies.Append("session_id", sessionId, new CookieOptions
        {
            HttpOnly = true,
            Secure   = false, // đổi thành true khi deploy HTTPS
            Expires  = expiresAt,
            SameSite = SameSiteMode.Lax
        });
    }
}
