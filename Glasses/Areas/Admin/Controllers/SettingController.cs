using Glasses.Data;
using Glasses.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace Glasses.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "QuanLy,NhanVien")]
    public class SettingController : Controller
    {
        private readonly QuanLyBanKinhDbContext _context;

        public SettingController(QuanLyBanKinhDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> CaiDat()
        {
            string? id = User.FindFirstValue(ClaimTypes.NameIdentifier);

            NguoiDung? user = await _context.NguoiDungs
                .FirstOrDefaultAsync(x => x.MaNguoiDung == id);

            if (user == null)
                return NotFound();

            return View(user);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CaiDat(
            string hoVaTen,
            string? soDienThoai,
            string? matKhauCu,
            string? matKhauMoi,
            string? xacNhanMatKhau)
        {
            string? id = User.FindFirstValue(ClaimTypes.NameIdentifier);

            NguoiDung? user = await _context.NguoiDungs
                .FirstOrDefaultAsync(x => x.MaNguoiDung == id);

            if (user == null)
                return NotFound();

            if (string.IsNullOrWhiteSpace(hoVaTen))
            {
                ModelState.AddModelError(
                    nameof(hoVaTen),
                    "Họ tên không được để trống.");
            }

            if (string.IsNullOrWhiteSpace(soDienThoai))
            {
                ModelState.AddModelError(
                    nameof(soDienThoai),
                    "Số điện thoại không được để trống.");
            }

            bool changingPassword = !string.IsNullOrWhiteSpace(matKhauMoi);

            if (changingPassword)
            {
                if (string.IsNullOrWhiteSpace(matKhauCu) ||
                    !BCrypt.Net.BCrypt.Verify(matKhauCu, user.MatKhau))
                {
                    ModelState.AddModelError(
                        nameof(matKhauCu),
                        "Mật khẩu hiện tại không đúng.");
                }

                if (matKhauMoi!.Length < 6)
                {
                    ModelState.AddModelError(
                        nameof(matKhauMoi),
                        "Mật khẩu mới tối thiểu 6 ký tự.");
                }

                if (matKhauMoi != xacNhanMatKhau)
                {
                    ModelState.AddModelError(
                        nameof(xacNhanMatKhau),
                        "Mật khẩu xác nhận không khớp.");
                }
            }

            if (!ModelState.IsValid)
                return View("CaiDat", user);

            user.HoVaTen = hoVaTen.Trim();
            user.SoDienThoai = soDienThoai!.Trim();

            if (changingPassword)
            {
                user.MatKhau = BCrypt.Net.BCrypt.HashPassword(matKhauMoi!);
            }

            await _context.SaveChangesAsync();

            string roleName = user.PhanQuyen switch
            {
                1 => "QuanLy",
                2 => "NhanVien",
                _ => "KhachHang"
            };

            List<Claim> claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.MaNguoiDung),
                new Claim(ClaimTypes.Name, user.HoVaTen),
                new Claim(ClaimTypes.Email, user.Email),
                new Claim(ClaimTypes.Role, roleName)
            };

            ClaimsIdentity identity = new ClaimsIdentity(
                claims,
                CookieAuthenticationDefaults.AuthenticationScheme);
            ClaimsPrincipal principal = new ClaimsPrincipal(identity);

            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                principal);

            TempData["Success"] = "Đã cập nhật thông tin tài khoản.";

            return RedirectToAction(nameof(CaiDat));
        }
    }
}