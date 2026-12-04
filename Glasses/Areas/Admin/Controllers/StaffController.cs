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
            List<NguoiDung> users = await _context.NguoiDungs
                .AsNoTracking()
                .Where(x => x.PhanQuyen == 1 || x.PhanQuyen == 2)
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
            string? soDienThoai,
            string email,
            string matKhau,
            int phanQuyen)
        {
            ViewBag.HoVaTen = hoVaTen;
            ViewBag.SoDienThoai = soDienThoai;
            ViewBag.Email = email;
            ViewBag.PhanQuyen = phanQuyen;

            if (string.IsNullOrWhiteSpace(hoVaTen) ||
                string.IsNullOrWhiteSpace(email) ||
                string.IsNullOrWhiteSpace(matKhau) ||
                matKhau.Length < 6)
            {
                ViewBag.Error = "Nhập đầy đủ thông tin và mật khẩu tối thiểu 6 ký tự.";
                return View();
            }

            if (phanQuyen != 1 && phanQuyen != 2)
            {
                ViewBag.Error = "Vai trò không hợp lệ.";
                return View();
            }

            string normalizedEmail = email.Trim();

            if (await _context.NguoiDungs.AnyAsync(x => x.Email.ToLower() == normalizedEmail.ToLower()))
            {
                ViewBag.Error = "Email đã tồn tại.";
                return View();
            }

            string id = "ND_" + Guid.NewGuid().ToString("N")[..7].ToUpperInvariant();

            NguoiDung user = new NguoiDung
            {
                MaNguoiDung = id,
                HoVaTen = hoVaTen.Trim(),
                SoDienThoai = soDienThoai?.Trim() ?? "",
                Email = normalizedEmail,
                MatKhau = BCrypt.Net.BCrypt.HashPassword(matKhau),
                PhanQuyen = phanQuyen
            };

            _context.NguoiDungs.Add(user);

            if (phanQuyen == 1)
            {
                _context.QuanLies.Add(new QuanLy { MaQuanLy = id });
            }
            else
            {
                _context.NhanViens.Add(new NhanVien { MaNhanVien = id });
            }

            await _context.SaveChangesAsync();

            TempData["Success"] = "Tạo tài khoản thành công.";
            return RedirectToAction(nameof(Index));
        }

        // SỬA NHÂN VIÊN / QUẢN LÝ
        [HttpGet]
        public async Task<IActionResult> Edit(string id)
        {
            NguoiDung? user = await _context.NguoiDungs
                .FirstOrDefaultAsync(x => x.MaNguoiDung == id && (x.PhanQuyen == 1 || x.PhanQuyen == 2));

            if (user == null)
                return NotFound();

            return View(user);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            string id,
            string hoVaTen,
            string? soDienThoai,
            string? diaChi,
            int phanQuyen,
            string? matKhauMoi)
        {
            NguoiDung? user = await _context.NguoiDungs
                .FirstOrDefaultAsync(x => x.MaNguoiDung == id && (x.PhanQuyen == 1 || x.PhanQuyen == 2));

            if (user == null)
                return NotFound();

            if (string.IsNullOrWhiteSpace(hoVaTen) || (phanQuyen != 1 && phanQuyen != 2))
            {
                ViewBag.Error = "Họ tên hoặc vai trò không hợp lệ.";
                return View(user);
            }

            if (!string.IsNullOrWhiteSpace(matKhauMoi))
            {
                if (matKhauMoi.Length < 6)
                {
                    ViewBag.Error = "Mật khẩu mới phải tối thiểu 6 ký tự.";
                    return View(user);
                }
                user.MatKhau = BCrypt.Net.BCrypt.HashPassword(matKhauMoi);
            }

            // Nếu thay đổi vai trò thì đồng bộ bảng QuanLy và NhanVien
            if (user.PhanQuyen != phanQuyen)
            {
                if (phanQuyen == 1)
                {
                    var nv = await _context.NhanViens.Where(x => x.MaNhanVien == id).ToListAsync();
                    _context.NhanViens.RemoveRange(nv);
                    if (!await _context.QuanLies.AnyAsync(x => x.MaQuanLy == id))
                        _context.QuanLies.Add(new QuanLy { MaQuanLy = id });
                }
                else
                {
                    var ql = await _context.QuanLies.Where(x => x.MaQuanLy == id).ToListAsync();
                    _context.QuanLies.RemoveRange(ql);
                    if (!await _context.NhanViens.AnyAsync(x => x.MaNhanVien == id))
                        _context.NhanViens.Add(new NhanVien { MaNhanVien = id });
                }
                user.PhanQuyen = phanQuyen;
            }

            user.HoVaTen = hoVaTen.Trim();
            user.SoDienThoai = soDienThoai?.Trim() ?? "";
            user.DiaChi = diaChi?.Trim();

            await _context.SaveChangesAsync();

            TempData["Success"] = "Cập nhật thông tin nhân sự thành công.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(string id)
        {
            NguoiDung? user = await _context.NguoiDungs
                .FirstOrDefaultAsync(x => x.MaNguoiDung == id);

            if (user == null)
                return NotFound();

            if (user.PhanQuyen == 1)
            {
                TempData["Error"] = "Không xóa tài khoản quản lý tại màn hình này.";
                return RedirectToAction(nameof(Index));
            }

            try
            {
                List<NhanVien> staffRecords = await _context.NhanViens
                    .Where(x => x.MaNhanVien == id)
                    .ToListAsync();

                _context.NhanViens.RemoveRange(staffRecords);
                _context.NguoiDungs.Remove(user);

                await _context.SaveChangesAsync();

                TempData["Success"] = "Đã xóa tài khoản nhân viên.";
            }
            catch (DbUpdateException)
            {
                TempData["Error"] = "Không thể xóa tài khoản nhân viên này do đã phát sinh dữ liệu liên quan trong hệ thống.";
            }

            return RedirectToAction(nameof(Index));
        }
    }
}