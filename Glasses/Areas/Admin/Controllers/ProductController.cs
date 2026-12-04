
using Glasses.Data;
using Glasses.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Glasses.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "QuanLy,NhanVien")]
    public class ProductController : Controller
    {
        private readonly QuanLyBanKinhDbContext _context;
        private readonly IWebHostEnvironment _env;

        public ProductController(
            QuanLyBanKinhDbContext context,
            IWebHostEnvironment env)
        {
            _context = context;
            _env = env;
        }

        private async Task LoadProductLists()
        {
            ViewBag.DanhMucs = await _context.DanhMucs
                .OrderBy(x => x.TenDanhMuc)
                .ToListAsync();

            ViewBag.ThuongHieus = await _context.ThuongHieus
                .OrderBy(x => x.TenThuongHieu)
                .ToListAsync();
        }

        private async Task<string?> SaveImage(IFormFile? file)
        {
            if (file == null || file.Length == 0)
                return null;

            var ext = Path.GetExtension(file.FileName)
                .ToLowerInvariant();

            var allowed = new[]
            {
                ".jpg", ".jpeg", ".png", ".webp"
            };

            if (!allowed.Contains(ext))
                throw new InvalidOperationException(
                    "Chỉ chấp nhận ảnh JPG, PNG hoặc WEBP.");

            var folder = Path.Combine(
                _env.WebRootPath,
                "Admin",
                "images",
                "products");

            Directory.CreateDirectory(folder);

            var name = Guid.NewGuid().ToString("N") + ext;

            await using var stream = System.IO.File.Create(
                Path.Combine(folder, name));

            await file.CopyToAsync(stream);

            return name;
        }

        // THÊM SẢN PHẨM
        [HttpGet]
        public async Task<IActionResult> AddProduct()
        {
            await LoadProductLists();
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddProduct(
            SanPham sanPham,
            IFormFile? HinhAnhFile)
        {
            if (sanPham.Gia < 0 ||
                sanPham.PhanTramGiam < 0 ||
                sanPham.PhanTramGiam > 100)
            {
                ModelState.AddModelError(
                    nameof(sanPham.Gia),
                    "Giá hoặc phần trăm giảm không hợp lệ.");
            }

            if (await _context.SanPhams.AnyAsync(
                x => x.MaSanPham == sanPham.MaSanPham))
            {
                ModelState.AddModelError(
                    nameof(sanPham.MaSanPham),
                    "Mã sản phẩm đã tồn tại.");
            }

            if (!string.IsNullOrWhiteSpace(sanPham.TenSanPham) &&
                await _context.SanPhams.AnyAsync(
                    x => x.TenSanPham.ToLower() ==
                    sanPham.TenSanPham.Trim().ToLower()))
            {
                ModelState.AddModelError(
                    nameof(sanPham.TenSanPham),
                    "Tên sản phẩm đã tồn tại.");
            }

            ModelState.Remove("DanhMuc");
            ModelState.Remove("ThuongHieu");
            ModelState.Remove("BienThes");
            ModelState.Remove("HinhAnh");

            if (!ModelState.IsValid)
            {
                await LoadProductLists();
                return View(sanPham);
            }

            sanPham.TenSanPham = sanPham.TenSanPham.Trim();

            sanPham.GiaDaGiam =
                sanPham.Gia *
                (100 - sanPham.PhanTramGiam) / 100m;

            try
            {
                sanPham.HinhAnh = await SaveImage(HinhAnhFile);
            }
            catch (InvalidOperationException ex)
            {
                ModelState.AddModelError("", ex.Message);
                await LoadProductLists();
                return View(sanPham);
            }

            _context.SanPhams.Add(sanPham);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Thêm sản phẩm thành công.";

            return RedirectToAction(nameof(ProductHienCo));
        }

        // DANH SÁCH VÀ TÌM KIẾM SẢN PHẨM
        public async Task<IActionResult> ProductHienCo(
            string? search)
        {
            var query = _context.SanPhams
                .Include(x => x.DanhMuc)
                .Include(x => x.ThuongHieu)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                search = search.Trim();

                query = query.Where(x =>
                    x.MaSanPham.Contains(search) ||
                    x.TenSanPham.Contains(search));
            }

            ViewBag.Search = search;

            return View(await query
                .OrderBy(x => x.TenSanPham)
                .ToListAsync());
        }

        // CHI TIẾT SẢN PHẨM
        public async Task<IActionResult> Details(string id)
        {
            var item = await _context.SanPhams
                .Include(x => x.DanhMuc)
                .Include(x => x.ThuongHieu)
                .Include(x => x.BienThes)
                .FirstOrDefaultAsync(
                    x => x.MaSanPham == id);

            return item == null ? NotFound() : View(item);
        }

        // SỬA SẢN PHẨM
        [HttpGet]
        public async Task<IActionResult> Edit(string id)
        {
            var item = await _context.SanPhams.FindAsync(id);

            if (item == null)
                return NotFound();

            await LoadProductLists();

            return View(item);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            string id,
            SanPham model,
            IFormFile? HinhAnhFile)
        {
            if (id != model.MaSanPham)
                return BadRequest();

            ModelState.Remove("DanhMuc");
            ModelState.Remove("ThuongHieu");
            ModelState.Remove("BienThes");
            ModelState.Remove("HinhAnh");

            if (model.Gia < 0 ||
                model.PhanTramGiam < 0 ||
                model.PhanTramGiam > 100)
            {
                ModelState.AddModelError(
                    nameof(model.Gia),
                    "Giá hoặc phần trăm giảm không hợp lệ.");
            }

            if (!ModelState.IsValid)
            {
                await LoadProductLists();
                return View(model);
            }

            var item = await _context.SanPhams.FindAsync(id);

            if (item == null)
                return NotFound();

            item.TenSanPham = model.TenSanPham.Trim();
            item.MaDanhMuc = model.MaDanhMuc;
            item.MaThuongHieu = model.MaThuongHieu;
            item.ThongTin = model.ThongTin;
            item.Gia = model.Gia;
            item.PhanTramGiam = model.PhanTramGiam;

            item.GiaDaGiam =
                model.Gia *
                (100 - model.PhanTramGiam) / 100m;

            item.ChatLieu = model.ChatLieu;

            try
            {
                var image = await SaveImage(HinhAnhFile);

                if (image != null)
                    item.HinhAnh = image;
            }
            catch (InvalidOperationException ex)
            {
                ModelState.AddModelError("", ex.Message);
                await LoadProductLists();
                return View(model);
            }

            await _context.SaveChangesAsync();

            TempData["Success"] =
                "Cập nhật sản phẩm thành công.";

            return RedirectToAction(nameof(ProductHienCo));
        }

        // XÓA SẢN PHẨM
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(string id)
        {
            var item = await _context.SanPhams
                .Include(x => x.BienThes)
                .FirstOrDefaultAsync(x => x.MaSanPham == id);

            if (item == null)
                return NotFound();

            var variantIds = item.BienThes
                .Select(x => x.MaBienThe)
                .ToList();

            bool hasOrder = await _context.ChiTietDonHangs
                .AnyAsync(x =>
                    variantIds.Contains(x.MaBienThe));

            if (hasOrder)
            {
                TempData["Error"] =
                    "Không thể xóa sản phẩm đã phát sinh đơn hàng.";

                return RedirectToAction(nameof(ProductHienCo));
            }

            _context.BienThes.RemoveRange(item.BienThes);
            _context.SanPhams.Remove(item);

            await _context.SaveChangesAsync();

            TempData["Success"] = "Đã xóa sản phẩm.";

            return RedirectToAction(nameof(ProductHienCo));
        }

        // THÊM THƯƠNG HIỆU
        [HttpGet]
        public IActionResult AddBrand() => View();

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddBrand(
            ThuongHieu model)
        {
            ModelState.Remove("SanPhams");

            if (await _context.ThuongHieus.AnyAsync(
                x => x.MaThuongHieu == model.MaThuongHieu))
            {
                ModelState.AddModelError(
                    nameof(model.MaThuongHieu),
                    "Mã thương hiệu đã tồn tại.");
            }

            if (await _context.ThuongHieus.AnyAsync(
                x => x.TenThuongHieu.ToLower() ==
                model.TenThuongHieu.Trim().ToLower()))
            {
                ModelState.AddModelError(
                    nameof(model.TenThuongHieu),
                    "Tên thương hiệu đã tồn tại.");
            }

            if (!ModelState.IsValid)
                return View(model);

            _context.ThuongHieus.Add(model);
            await _context.SaveChangesAsync();

            TempData["Success"] =
                "Thêm thương hiệu thành công.";

            return RedirectToAction(nameof(BrandHienCo));
        }

        // DANH SÁCH THƯƠNG HIỆU
        public async Task<IActionResult> BrandHienCo()
        {
            var data = await _context.ThuongHieus
                .Include(x => x.SanPhams)
                .OrderBy(x => x.TenThuongHieu)
                .ToListAsync();

            return View(data);
        }

        // XÓA THƯƠNG HIỆU
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteBrand(string id)
        {
            var item = await _context.ThuongHieus
                .Include(x => x.SanPhams)
                .FirstOrDefaultAsync(
                    x => x.MaThuongHieu == id);

            if (item == null)
                return NotFound();

            if (item.SanPhams.Any())
            {
                TempData["Error"] =
                    "Không thể xóa thương hiệu đang được sản phẩm sử dụng.";
            }
            else
            {
                _context.ThuongHieus.Remove(item);
                await _context.SaveChangesAsync();

                TempData["Success"] =
                    "Đã xóa thương hiệu.";
            }

            return RedirectToAction(nameof(BrandHienCo));
        }

        // THÊM DANH MỤC
        [HttpGet]
        public IActionResult AddCategory() => View();

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddCategory(
            DanhMuc model)
        {
            ModelState.Remove("SanPhams");

            if (await _context.DanhMucs.AnyAsync(
                x => x.MaDanhMuc == model.MaDanhMuc))
            {
                ModelState.AddModelError(
                    nameof(model.MaDanhMuc),
                    "Mã danh mục đã tồn tại.");
            }

            if (await _context.DanhMucs.AnyAsync(
                x => x.TenDanhMuc.ToLower() ==
                model.TenDanhMuc.Trim().ToLower()))
            {
                ModelState.AddModelError(
                    nameof(model.TenDanhMuc),
                    "Tên danh mục đã tồn tại.");
            }

            if (!ModelState.IsValid)
                return View(model);

            _context.DanhMucs.Add(model);
            await _context.SaveChangesAsync();

            TempData["Success"] =
                "Thêm danh mục thành công.";

            return RedirectToAction(nameof(CategoryHienCo));
        }

        // DANH SÁCH DANH MỤC
        public async Task<IActionResult> CategoryHienCo()
        {
            var data = await _context.DanhMucs
                .Include(x => x.SanPhams)
                .OrderBy(x => x.TenDanhMuc)
                .ToListAsync();

            return View(data);
        }

        // XÓA DANH MỤC
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteCategory(string id)
        {
            var item = await _context.DanhMucs
                .Include(x => x.SanPhams)
                .FirstOrDefaultAsync(
                    x => x.MaDanhMuc == id);

            if (item == null)
                return NotFound();

            if (item.SanPhams.Any())
            {
                TempData["Error"] =
                    "Không thể xóa danh mục đang có sản phẩm.";
            }
            else
            {
                _context.DanhMucs.Remove(item);
                await _context.SaveChangesAsync();

                TempData["Success"] =
                    "Đã xóa danh mục.";
            }

            return RedirectToAction(nameof(CategoryHienCo));
        }

        // DANH SÁCH TỒN KHO
        public async Task<IActionResult> Inventory(
            string? search)
        {
            var query = _context.BienThes
                .Include(x => x.SanPham)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                query = query.Where(x =>
                    x.MaBienThe.Contains(search) ||
                    x.MaSanPham.Contains(search) ||
                    (x.MauSac != null &&
                     x.MauSac.Contains(search)) ||
                    (x.SanPham != null &&
                     x.SanPham.TenSanPham.Contains(search)));
            }

            ViewBag.Search = search;

            return View(await query
                .OrderBy(x => x.MaSanPham)
                .ThenBy(x => x.MauSac)
                .ToListAsync());
        }

        // CẬP NHẬT TỒN KHO
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateInventory(
            string maBienThe,
            int soLuongTon)
        {
            if (soLuongTon < 0)
            {
                TempData["Error"] =
                    "Số lượng tồn không được âm.";

                return RedirectToAction(nameof(Inventory));
            }

            var variant = await _context.BienThes
                .FindAsync(maBienThe);

            if (variant == null)
                return NotFound();

            variant.SoLuongTon = soLuongTon;

            await _context.SaveChangesAsync();

            TempData["Success"] =
                "Cập nhật tồn kho thành công.";

            return RedirectToAction(nameof(Inventory));
        }

        // DANH SÁCH ĐƠN HÀNG
        public async Task<IActionResult> OrderHienCo(
            string? search,
            string? status)
        {
            var query = _context.DonHangs
                .Include(x => x.ChiTietDonHangs)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                query = query.Where(x =>
                    x.MaDonHang.Contains(search) ||
                    (x.MaKhachHang != null &&
                     x.MaKhachHang.Contains(search)));
            }

            if (!string.IsNullOrWhiteSpace(status))
                query = query.Where(x => x.TrangThai == status);

            ViewBag.Search = search;
            ViewBag.Status = status;

            return View(await query
                .OrderByDescending(x => x.NgayDat)
                .ToListAsync());
        }

        // CHI TIẾT ĐƠN HÀNG
        public async Task<IActionResult> OrderDetails(string id)
        {
            var order = await _context.DonHangs
                .Include(x => x.ChiTietDonHangs!)
                    .ThenInclude(x => x.BienThe!)
                        .ThenInclude(x => x.SanPham)
                .FirstOrDefaultAsync(
                    x => x.MaDonHang == id);

            return order == null ? NotFound() : View(order);
        }

        // CẬP NHẬT TRẠNG THÁI ĐƠN HÀNG
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateOrderStatus(
            string id,
            string trangThai)
        {
            var allowed = new[]
            {
                "Chờ xác nhận",
                "Đã xác nhận",
                "Đang giao",
                "Đã giao",
                "Hoàn thành",
                "Đã hủy"
            };

            if (!allowed.Contains(trangThai))
                return BadRequest();

            var order = await _context.DonHangs
                .FirstOrDefaultAsync(
                    x => x.MaDonHang == id);

            if (order == null)
                return NotFound();

            if (order.TrangThai == "Đã hủy" ||
                order.TrangThai == "Đã giao" ||
                order.TrangThai == "Hoàn thành")
            {
                TempData["Error"] =
                    "Đơn hàng đã kết thúc, không thể thay đổi trạng thái.";

                return RedirectToAction(nameof(OrderHienCo));
            }

            order.TrangThai = trangThai;

            await _context.SaveChangesAsync();

            TempData["Success"] =
                "Cập nhật trạng thái đơn hàng thành công.";

            return RedirectToAction(nameof(OrderHienCo));
        }

        // THEO DÕI ĐƠN HÀNG
        public async Task<IActionResult> OrderTracking()
        {
            var orders = await _context.DonHangs
                .Where(x =>
                    x.TrangThai == "Đã xác nhận" ||
                    x.TrangThai == "Đang giao" ||
                    x.TrangThai == "Đã giao" ||
                    x.TrangThai == "Hoàn thành")
                .OrderByDescending(x => x.NgayDat)
                .ToListAsync();

            return View("OrderTracking", orders);
        }

    }
}
