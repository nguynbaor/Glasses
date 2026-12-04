
using Glasses.Data;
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
            ViewBag.TotalProducts =
                await _context.SanPhams.CountAsync();

            ViewBag.TotalCategories =
                await _context.DanhMucs.CountAsync();

            ViewBag.TotalBrands =
                await _context.ThuongHieus.CountAsync();

            ViewBag.TotalOrders =
                await _context.DonHangs.CountAsync();

            ViewBag.PendingOrders =
                await _context.DonHangs.CountAsync(x =>
                    x.TrangThai == "Chờ xác nhận" ||
                    x.TrangThai == "Chờ xử lý" ||
                    x.TrangThai == null);

            ViewBag.TotalUsers =
                await _context.NguoiDungs.CountAsync(
                    x => x.PhanQuyen == 3);

            ViewBag.Revenue =
                await _context.DonHangs
                    .Where(x =>
                        x.TrangThai == "Đã giao" ||
                        x.TrangThai == "Hoàn thành" ||
                        x.TrangThai == "Đã giao hàng")
                    .SumAsync(x => (decimal?)x.TongTien) ?? 0m;

            var recent = await _context.DonHangs
                .OrderByDescending(x => x.NgayDat)
                .Take(8)
                .ToListAsync();

            return View(recent);
        }
    }
}
