
using Glasses.Data;
using Glasses.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Glasses.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "QuanLy")]
    public class StaffController : Controller
    {
        private readonly QuanLyBanKinhDbContext _context;

        public StaffController(QuanLyBanKinhDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var users = await _context.NguoiDungs
                .Where(x => x.PhanQuyen == 1 ||
                            x.PhanQuyen == 2)
                .OrderBy(x => x.PhanQuyen)
                .ThenBy(x => x.HoVaTen)
                .ToListAsync();

            return View(users);
        }

        [HttpGet]
        public IActionResult Create()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            string hoVaTen,
            string soDienThoai,
            string email,
            string matKhau,
            int phanQuyen)
        {
            if (string.IsNullOrWhiteSpace(hoVaTen) ||
                string.IsNullOrWhiteSpace(email) ||
                string.IsNullOrWhiteSpace(matKhau) ||
                matKhau.Length < 6)
            {
                ViewBag.Error =
                    "Nhập đầy đủ thông tin và mật khẩu tối thiểu 6 ký tự.";

                return View();
            }

            if (phanQuyen != 1 && phanQuyen != 2)
            {
                ViewBag.Error = "Vai trò không hợp lệ.";
                return View();
            }

            email = email.Trim();

            if (await _context.NguoiDungs
                .AnyAsync(x => x.Email == email))
            {
                ViewBag.Error = "Email đã tồn tại.";
                return View();
            }

            var id = "ND_" +
                Guid.NewGuid().ToString("N")[..12]
                .ToUpperInvariant();

            var user = new NguoiDung
            {
                MaNguoiDung = id,
                HoVaTen = hoVaTen.Trim(),
                SoDienThoai = soDienThoai?.Trim() ?? "",
                Email = email,
                MatKhau = BCrypt.Net.BCrypt.HashPassword(matKhau),
                PhanQuyen = phanQuyen
            };

            _context.NguoiDungs.Add(user);

            if (phanQuyen == 1)
            {
                _context.QuanLies.Add(
                    new QuanLy { MaQuanLy = id });
            }
            else
            {
                _context.NhanViens.Add(
                    new NhanVien { MaNhanVien = id });
            }

            await _context.SaveChangesAsync();

            TempData["Success"] =
                "Tạo tài khoản thành công.";

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(string id)
        {
            var user = await _context.NguoiDungs
                .FirstOrDefaultAsync(
                    x => x.MaNguoiDung == id);

            if (user == null)
                return NotFound();

            if (user.PhanQuyen == 1)
            {
                TempData["Error"] =
                    "Không xóa tài khoản quản lý tại màn hình này.";

                return RedirectToAction(nameof(Index));
            }

            _context.NhanViens.RemoveRange(
                _context.NhanViens.Where(
                    x => x.MaNhanVien == id));

            _context.NguoiDungs.Remove(user);

            await _context.SaveChangesAsync();

            TempData["Success"] =
                "Đã xóa tài khoản nhân viên.";

            return RedirectToAction(nameof(Index));
        }
    }
}
