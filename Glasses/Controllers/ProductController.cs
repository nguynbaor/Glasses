using Glasses.Data;
using Glasses.Models.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Glasses.Controllers
{
    public class ProductController : Controller
    {
        private readonly QuanLyBanKinhDbContext _context;

        public ProductController(QuanLyBanKinhDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index(
            string? searchString,
            string? categoryId,
            string? mainCategory,
            decimal? minPrice,
            decimal? maxPrice,
            string sortBy = "default")
        {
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

            string currentCategoryName = "Tất cả sản phẩm";
            if (!string.IsNullOrWhiteSpace(categoryId))
            {
                query = query.Where(s => s.MaDanhMuc == categoryId);
                var cat = await _context.DanhMucs.FirstOrDefaultAsync(c => c.MaDanhMuc == categoryId);
                if (cat != null) currentCategoryName = cat.TenDanhMuc;
            }
            else if (!string.IsNullOrWhiteSpace(searchString))
            {
                currentCategoryName = $"Tìm kiếm: {searchString.Trim()}";
            }

            if (minPrice.HasValue && minPrice.Value > 0)
                query = query.Where(s => s.GiaDaGiam >= minPrice.Value);

            if (maxPrice.HasValue && maxPrice.Value > 0)
                query = query.Where(s => s.GiaDaGiam <= maxPrice.Value);

            query = sortBy switch
            {
                "price_asc" => query.OrderBy(s => s.GiaDaGiam),
                "price_desc" => query.OrderByDescending(s => s.GiaDaGiam),
                _ => query.OrderBy(s => s.MaSanPham)
            };

            var products = await query.ToListAsync();

            var viewModel = new ProductListViewModel
            {
                SearchString = searchString,
                Products = products,
                TotalCount = products.Count,
                ActiveCategoryId = categoryId ?? "",
                MainCategoryName = string.IsNullOrWhiteSpace(mainCategory) ? "Sản phẩm" : mainCategory,
                CurrentCategoryName = currentCategoryName,
                MinPrice = minPrice ?? 0,
                MaxPrice = maxPrice ?? 0,
                SelectedSort = sortBy
            };

            return View(viewModel);
        }

        public async Task<IActionResult> Details(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return NotFound();
            }

            var product = await _context.SanPhams
                .Include(s => s.DanhMuc)
                .Include(s => s.ThuongHieu)
                .Include(s => s.BienThes)
                .FirstOrDefaultAsync(s => s.MaSanPham == id);

            if (product == null)
            {
                return NotFound();
            }

            var relatedProducts = await _context.SanPhams
                .Where(s => s.MaDanhMuc == product.MaDanhMuc && s.MaSanPham != product.MaSanPham)
                .Take(4)
                .ToListAsync();

            ViewBag.RelatedProducts = relatedProducts;

            return View(product);
        }

    }
}
