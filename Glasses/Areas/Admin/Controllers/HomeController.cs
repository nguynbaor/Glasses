using Glasses.Data;
using Glasses.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Glasses.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "QuanLy,NhanVien")]
    public class HomeController : Controller
    {
        private readonly QuanLyBanKinhDbContext _context;

        public HomeController(QuanLyBanKinhDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            ViewBag.TotalProducts = await _context.SanPhams.CountAsync();
            ViewBag.TotalCategories = await _context.DanhMucs.CountAsync();
            ViewBag.TotalBrands = await _context.ThuongHieus.CountAsync();
            ViewBag.TotalOrders = await _context.DonHangs.CountAsync();

            ViewBag.PendingOrders = await _context.DonHangs.CountAsync(x =>
                x.TrangThai == "Chờ xác nhận" ||
                x.TrangThai == "Chờ xử lý" ||
                x.TrangThai == null);

            ViewBag.TotalUsers = await _context.NguoiDungs.CountAsync(x => x.PhanQuyen == 3);

            ViewBag.Revenue = await _context.DonHangs
                .Where(x =>
                    x.TrangThai == "Đã giao" ||
                    x.TrangThai == "Hoàn thành" ||
                    x.TrangThai == "Đã giao hàng")
                .SumAsync(x => (decimal?)x.TongTien) ?? 0m;

            // Bổ sung: Cảnh báo sản phẩm sắp hết hàng (tồn kho <= 5)
            List<BienThe> lowStock = await _context.BienThes
                .AsNoTracking()
                .Include(x => x.SanPham)
                .Where(x => x.SoLuongTon <= 5)
                .OrderBy(x => x.SoLuongTon)
                .Take(6)
                .ToListAsync();
            ViewBag.LowStockVariants = lowStock;

            // Bổ sung: Doanh thu 12 tháng trong năm hiện tại
            int currentYear = DateTime.Now.Year;
            var monthlyData = await _context.DonHangs
                .AsNoTracking()
                .Where(x =>
                    x.NgayDat.HasValue &&
                    x.NgayDat.Value.Year == currentYear &&
                    (x.TrangThai == "Đã giao" || x.TrangThai == "Hoàn thành" || x.TrangThai == "Đã giao hàng"))
                .GroupBy(x => x.NgayDat!.Value.Month)
                .Select(g => new { Month = g.Key, Total = g.Sum(x => x.TongTien) })
                .ToListAsync();

            decimal[] revenueByMonth = new decimal[12];
            foreach (var item in monthlyData)
            {
                revenueByMonth[item.Month - 1] = item.Total;
            }
            ViewBag.MonthlyRevenue = revenueByMonth;
            ViewBag.CurrentYear = currentYear;

            // Map tên khách hàng hiển thị ở bảng đơn gần đây
            ViewBag.CustomerNames = await _context.NguoiDungs
                .AsNoTracking()
                .ToDictionaryAsync(x => x.MaNguoiDung, x => x.HoVaTen);

            List<DonHang> recent = await _context.DonHangs
                .AsNoTracking()
                .OrderByDescending(x => x.NgayDat)
                .Take(8)
                .ToListAsync();

            return View(recent);
        }
    }
}