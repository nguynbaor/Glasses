using Glasses.Data;
using Glasses.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Glasses.ViewComponents
{
    public class SearchProductViewComponent : ViewComponent
    {
        private readonly QuanLyBanKinhDbContext _context;

        public SearchProductViewComponent(QuanLyBanKinhDbContext context)
        {
            _context = context;
        }

        public async Task<IViewComponentResult> InvokeAsync(
            string? searchString = null,
            string? categoryId = null,
            decimal? minPrice = null,
            decimal? maxPrice = null,
            string? sortBy = null)
        {
            if (string.IsNullOrWhiteSpace(searchString))
                searchString = HttpContext.Request.Query["searchString"].ToString();

            if (string.IsNullOrWhiteSpace(categoryId))
                categoryId = HttpContext.Request.Query["categoryId"].ToString();

            if (string.IsNullOrWhiteSpace(sortBy))
                sortBy = HttpContext.Request.Query["sortBy"].ToString();

            if ((!minPrice.HasValue || minPrice.Value <= 0) &&
                decimal.TryParse(HttpContext.Request.Query["minPrice"], out var qMin))
                minPrice = qMin;

            if ((!maxPrice.HasValue || maxPrice.Value <= 0) &&
                decimal.TryParse(HttpContext.Request.Query["maxPrice"], out var qMax))
                maxPrice = qMax;

            var query = _context.SanPhams
                .Include(s => s.DanhMuc)
                .Include(s => s.ThuongHieu)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(searchString))
            {
                string keyword = searchString.Trim();
                query = query.Where(s =>
                    s.TenSanPham.Contains(keyword) ||
                    (s.DanhMuc != null && s.DanhMuc.TenDanhMuc.Contains(keyword)) ||
                    (s.ThuongHieu != null && s.ThuongHieu.TenThuongHieu.Contains(keyword))
                );
            }

            if (!string.IsNullOrWhiteSpace(categoryId))
            {
                query = query.Where(s => s.MaDanhMuc == categoryId);
            }

            if (minPrice.HasValue && minPrice.Value > 0)
            {
                query = query.Where(s => (s.GiaDaGiam > 0 ? s.GiaDaGiam : s.Gia) >= minPrice.Value);
            }

            if (maxPrice.HasValue && maxPrice.Value > 0)
            {
                query = query.Where(s => (s.GiaDaGiam > 0 ? s.GiaDaGiam : s.Gia) <= maxPrice.Value);
            }

            var products = await query.ToListAsync();

            products = sortBy switch
            {
                "price_asc" => products.OrderBy(s => s.GiaDaGiam > 0 ? s.GiaDaGiam : s.Gia).ToList(),
                "price_desc" => products.OrderByDescending(s => s.GiaDaGiam > 0 ? s.GiaDaGiam : s.Gia).ToList(),
                _ => products.OrderBy(s => s.MaSanPham).ToList()
            };

            ViewBag.SearchString = searchString;
            ViewBag.TotalCount = products.Count;

            return View(products);
        }
    }
}