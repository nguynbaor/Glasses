
using Glasses.Data;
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
            var id = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            var user = await _context.NguoiDungs
                .FirstOrDefaultAsync(
                    x => x.MaNguoiDung == id);

            if (user == null)
                return NotFound();

            return View(user);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CaiDat(
            string hoVaTen,
            string soDienThoai,
            string matKhauCu,
            string? matKhauMoi,
            string? xacNhanMatKhau)
        {
            var id = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            var user = await _context.NguoiDungs
                .FirstOrDefaultAsync(
                    x => x.MaNguoiDung == id);

            if (user == null)
                return NotFound();

            if (string.IsNullOrWhiteSpace(hoVaTen))
            {
                ModelState.AddModelError(
                    nameof(hoVaTen),
                    "Họ tên không được để trống.");
            }

            bool changingPassword =
                !string.IsNullOrWhiteSpace(matKhauMoi);

            if (changingPassword)
            {
                if (string.IsNullOrWhiteSpace(matKhauCu) ||
                    !BCrypt.Net.BCrypt.Verify(
                        matKhauCu, user.MatKhau))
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

            user.SoDienThoai =
                soDienThoai?.Trim() ?? "";

            if (changingPassword)
            {
                user.MatKhau =
                    BCrypt.Net.BCrypt.HashPassword(matKhauMoi!);
            }

            await _context.SaveChangesAsync();

            TempData["Success"] =
                "Đã cập nhật thông tin tài khoản.";

            return RedirectToAction(nameof(CaiDat));
        }
    }
}
