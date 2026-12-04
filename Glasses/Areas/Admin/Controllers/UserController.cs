using Glasses.Data;
using Glasses.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Glasses.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "QuanLy,NhanVien")]
    public class UserController : Controller
    {
        private readonly QuanLyBanKinhDbContext _context;

        public UserController(QuanLyBanKinhDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> UserIndex(string? search)
        {
            IQueryable<NguoiDung> query = _context.NguoiDungs
                .AsNoTracking()
                .Where(x => x.PhanQuyen == 3);

            if (!string.IsNullOrWhiteSpace(search))
            {
                string keyword = search.Trim();
                query = query.Where(x =>
                    x.MaNguoiDung.Contains(keyword) ||
                    x.HoVaTen.Contains(keyword) ||
                    x.Email.Contains(keyword) ||
                    (x.SoDienThoai != null && x.SoDienThoai.Contains(keyword)));

                ViewBag.Search = keyword;
            }

            Dictionary<string, int> orderCounts = await _context.DonHangs
                .AsNoTracking()
                .Where(x => !string.IsNullOrEmpty(x.MaKhachHang))
                .GroupBy(x => x.MaKhachHang!)
                .Select(g => new { Id = g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.Id, x => x.Count);

            ViewBag.OrderCounts = orderCounts;

            List<NguoiDung> users = await query
                .OrderBy(x => x.HoVaTen)
                .ToListAsync();

            return View(users);
        }

        // CHI TIẾT KHÁCH HÀNG & LỊCH SỬ ĐƠN HÀNG
        public async Task<IActionResult> Details(string id)
        {
            NguoiDung? user = await _context.NguoiDungs
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.MaNguoiDung == id && x.PhanQuyen == 3);

            if (user == null)
                return NotFound();

            ViewBag.Orders = await _context.DonHangs
                .AsNoTracking()
                .Where(x => x.MaKhachHang == id)
                .OrderByDescending(x => x.NgayDat)
                .ToListAsync();

            return View(user);
        }

        // SỬA THÔNG TIN KHÁCH HÀNG
        [HttpGet]
        public async Task<IActionResult> Edit(string id)
        {
            NguoiDung? user = await _context.NguoiDungs
                .FirstOrDefaultAsync(x => x.MaNguoiDung == id && x.PhanQuyen == 3);

            if (user == null)
                return NotFound();

            return View(user);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(string id, string hoVaTen, string? soDienThoai, string? diaChi)
        {
            NguoiDung? user = await _context.NguoiDungs
                .FirstOrDefaultAsync(x => x.MaNguoiDung == id && x.PhanQuyen == 3);

            if (user == null)
                return NotFound();

            if (string.IsNullOrWhiteSpace(hoVaTen))
            {
                ViewBag.Error = "Họ và tên không được để trống.";
                return View(user);
            }

            user.HoVaTen = hoVaTen.Trim();
            user.SoDienThoai = soDienThoai?.Trim() ?? "";
            user.DiaChi = diaChi?.Trim();

            await _context.SaveChangesAsync();

            TempData["Success"] = "Cập nhật thông tin khách hàng thành công.";
            return RedirectToAction(nameof(UserIndex));
        }

        // XÓA KHÁCH HÀNG (Chỉ Quản lý, và chỉ xóa khi chưa có đơn hàng)
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "QuanLy")]
        public async Task<IActionResult> Delete(string id)
        {
            NguoiDung? user = await _context.NguoiDungs
                .FirstOrDefaultAsync(x => x.MaNguoiDung == id && x.PhanQuyen == 3);

            if (user == null)
                return NotFound();

            bool hasOrders = await _context.DonHangs.AnyAsync(x => x.MaKhachHang == id);
            if (hasOrders)
            {
                TempData["Error"] = "Không thể xóa khách hàng đã có lịch sử đơn hàng.";
                return RedirectToAction(nameof(UserIndex));
            }

            // Xóa giỏ hàng & bản ghi KhachHang liên kết khóa ngoại trước khi xóa NguoiDung
            var carts = await _context.GioHangs.Where(g => g.MaKhachHang == id).ToListAsync();
            if (carts.Any())
            {
                var cartIds = carts.Select(c => c.MaGioHang).ToList();
                var cartItems = await _context.ChiTietGioHangs.Where(ct => cartIds.Contains(ct.MaGioHang)).ToListAsync();
                _context.ChiTietGioHangs.RemoveRange(cartItems);
                _context.GioHangs.RemoveRange(carts);
            }

            var khachHang = await _context.KhachHangs.FirstOrDefaultAsync(k => k.MaKhachHang == id);
            if (khachHang != null)
                _context.KhachHangs.Remove(khachHang);

            _context.NguoiDungs.Remove(user);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Đã xóa tài khoản khách hàng.";
            return RedirectToAction(nameof(UserIndex));
        }
    }
}