
using Glasses.Data;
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
            var query = _context.NguoiDungs
                .Where(x => x.PhanQuyen == 3)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                query = query.Where(x =>
                    x.HoVaTen.Contains(search) ||
                    x.Email.Contains(search) ||
                    x.SoDienThoai.Contains(search));
            }

            ViewBag.Search = search;

            ViewBag.OrderCounts = await _context.DonHangs
                .GroupBy(x => x.MaKhachHang)
                .Select(g => new
                {
                    Id = g.Key,
                    Count = g.Count()
                })
                .ToDictionaryAsync(
                    x => x.Id ?? "",
                    x => x.Count);

            return View(await query
                .OrderBy(x => x.HoVaTen)
                .ToListAsync());
        }
    }
}
