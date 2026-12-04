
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

            if (!string.IsNullOrWhiteSpace(sanPham.MaSanPham))
            {
                sanPham.MaSanPham = sanPham.MaSanPham.Trim().ToUpperInvariant();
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
        [Authorize(Roles = "QuanLy")]
        public async Task<IActionResult> Delete(string id)
        {
            SanPham? item = await _context.SanPhams
                .Include(x => x.BienThes)
                .FirstOrDefaultAsync(x => x.MaSanPham == id);

            if (item == null)
                return NotFound();

            List<string> variantIds = item.BienThes
                .Select(x => x.MaBienThe)
                .ToList();

            bool hasOrder = await _context.ChiTietDonHangs
                .AnyAsync(x => variantIds.Contains(x.MaBienThe));

            if (hasOrder)
            {
                TempData["Error"] = "Không thể xóa sản phẩm đã phát sinh đơn hàng.";
                return RedirectToAction(nameof(ProductHienCo));
            }

            List<ChiTietGioHang> cartItems = await _context.ChiTietGioHangs
                .Where(x => variantIds.Contains(x.MaBienThe))
                .ToListAsync();

            if (cartItems.Any())
            {
                _context.ChiTietGioHangs.RemoveRange(cartItems);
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

            if (!string.IsNullOrWhiteSpace(model.TenThuongHieu) &&
                await _context.ThuongHieus.AnyAsync(x => x.TenThuongHieu.ToLower() == model.TenThuongHieu.Trim().ToLower()))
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

        // DANH SÁCH THƯƠNG HIỆU (Bổ sung tìm kiếm)
        public async Task<IActionResult> BrandHienCo(string? search)
        {
            var query = _context.ThuongHieus
                .Include(x => x.SanPhams)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                string keyword = search.Trim();
                query = query.Where(x =>
                    x.MaThuongHieu.Contains(keyword) ||
                    x.TenThuongHieu.Contains(keyword));
                ViewBag.Search = keyword;
            }

            return View(await query
                .OrderBy(x => x.TenThuongHieu)
                .ToListAsync());
        }

        // SỬA THƯƠNG HIỆU
        [HttpGet]
        public async Task<IActionResult> EditBrand(string id)
        {
            var item = await _context.ThuongHieus.FindAsync(id);
            return item == null ? NotFound() : View(item);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditBrand(string id, ThuongHieu model)
        {
            if (id != model.MaThuongHieu)
                return BadRequest();

            ModelState.Remove("SanPhams");

            if (!string.IsNullOrWhiteSpace(model.TenThuongHieu) &&
                await _context.ThuongHieus.AnyAsync(x =>
                    x.MaThuongHieu != id &&
                    x.TenThuongHieu.ToLower() == model.TenThuongHieu.Trim().ToLower()))
            {
                ModelState.AddModelError(nameof(model.TenThuongHieu), "Tên thương hiệu đã tồn tại.");
            }

            if (!ModelState.IsValid)
                return View(model);

            var item = await _context.ThuongHieus.FindAsync(id);
            if (item == null)
                return NotFound();

            item.TenThuongHieu = model.TenThuongHieu.Trim();
            await _context.SaveChangesAsync();

            TempData["Success"] = "Cập nhật thương hiệu thành công.";
            return RedirectToAction(nameof(BrandHienCo));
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

            if (!string.IsNullOrWhiteSpace(model.TenDanhMuc) &&
                await _context.DanhMucs.AnyAsync(x => x.TenDanhMuc.ToLower() == model.TenDanhMuc.Trim().ToLower()))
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

        // DANH SÁCH DANH MỤC (Bổ sung tìm kiếm)
        public async Task<IActionResult> CategoryHienCo(string? search)
        {
            var query = _context.DanhMucs
                .Include(x => x.SanPhams)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                string keyword = search.Trim();
                query = query.Where(x =>
                    x.MaDanhMuc.Contains(keyword) ||
                    x.TenDanhMuc.Contains(keyword));
                ViewBag.Search = keyword;
            }

            return View(await query
                .OrderBy(x => x.TenDanhMuc)
                .ToListAsync());
        }

        // SỬA DANH MỤC
        [HttpGet]
        public async Task<IActionResult> EditCategory(string id)
        {
            var item = await _context.DanhMucs.FindAsync(id);
            return item == null ? NotFound() : View(item);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditCategory(string id, DanhMuc model)
        {
            if (id != model.MaDanhMuc)
                return BadRequest();

            ModelState.Remove("SanPhams");

            if (!string.IsNullOrWhiteSpace(model.TenDanhMuc) &&
                await _context.DanhMucs.AnyAsync(x =>
                    x.MaDanhMuc != id &&
                    x.TenDanhMuc.ToLower() == model.TenDanhMuc.Trim().ToLower()))
            {
                ModelState.AddModelError(nameof(model.TenDanhMuc), "Tên danh mục đã tồn tại.");
            }

            if (!ModelState.IsValid)
                return View(model);

            var item = await _context.DanhMucs.FindAsync(id);
            if (item == null)
                return NotFound();

            item.TenDanhMuc = model.TenDanhMuc.Trim();
            await _context.SaveChangesAsync();

            TempData["Success"] = "Cập nhật danh mục thành công.";
            return RedirectToAction(nameof(CategoryHienCo));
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

            ViewBag.SanPhams = await _context.SanPhams
                .AsNoTracking()
                .OrderBy(x => x.MaSanPham)
                .Select(x => new { x.MaSanPham, x.TenSanPham })
                .ToListAsync();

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
            var customerMap = await _context.NguoiDungs
                .AsNoTracking()
                .ToDictionaryAsync(x => x.MaNguoiDung, x => x);

            var query = _context.DonHangs
                .AsNoTracking()
                .Include(x => x.ChiTietDonHangs)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                string keyword = search.Trim();
                var matchedCustomerIds = customerMap.Values
                    .Where(u =>
                        u.HoVaTen.Contains(keyword, StringComparison.OrdinalIgnoreCase) ||
                        u.SoDienThoai.Contains(keyword))
                    .Select(u => u.MaNguoiDung)
                    .ToList();

                query = query.Where(x =>
                    x.MaDonHang.Contains(keyword) ||
                    (x.MaKhachHang != null && (
                        x.MaKhachHang.Contains(keyword) ||
                        matchedCustomerIds.Contains(x.MaKhachHang))));
            }

            if (!string.IsNullOrWhiteSpace(status))
            {
                if (status == "Chờ xác nhận")
                {
                    query = query.Where(x =>
                        x.TrangThai == "Chờ xác nhận" ||
                        x.TrangThai == "Chờ xử lý" ||
                        x.TrangThai == null);
                }
                else
                {
                    query = query.Where(x => x.TrangThai == status);
                }
            }

            ViewBag.Search = search;
            ViewBag.Status = status;
            ViewBag.CustomerMap = customerMap;

            return View(await query
                .OrderByDescending(x => x.NgayDat)
                .ToListAsync());
        }

        // CHI TIẾT ĐƠN HÀNG
        public async Task<IActionResult> OrderDetails(string id)
        {
            DonHang? order = await _context.DonHangs
                .AsNoTracking()
                .Include(x => x.ChiTietDonHangs!)
                    .ThenInclude(x => x.BienThe!)
                        .ThenInclude(x => x.SanPham)
                .FirstOrDefaultAsync(x => x.MaDonHang == id);

            if (order == null)
                return NotFound();

            if (!string.IsNullOrEmpty(order.MaKhachHang))
            {
                ViewBag.KhachHang = await _context.NguoiDungs
                    .AsNoTracking()
                    .FirstOrDefaultAsync(x => x.MaNguoiDung == order.MaKhachHang);
            }

            return View(order);
        }

        // CẬP NHẬT TRẠNG THÁI ĐƠN HÀNG (bổ sung returnTo == "Tracking")
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateOrderStatus(
            string id,
            string trangThai,
            string? returnTo = null)
        {
            string[] allowed = new[]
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

            DonHang? order = await _context.DonHangs
                .Include(x => x.ChiTietDonHangs!)
                    .ThenInclude(ct => ct.BienThe)
                .FirstOrDefaultAsync(x => x.MaDonHang == id);

            if (order == null)
                return NotFound();

            if (order.TrangThai == "Đã hủy" ||
                order.TrangThai == "Đã giao" ||
                order.TrangThai == "Hoàn thành")
            {
                TempData["Error"] = "Đơn hàng đã kết thúc, không thể thay đổi trạng thái.";
                return returnTo switch
                {
                    "Details" => RedirectToAction(nameof(OrderDetails), new { id }),
                    "Tracking" => RedirectToAction(nameof(OrderTracking)),
                    _ => RedirectToAction(nameof(OrderHienCo))
                };
            }

            if (trangThai == "Đã hủy" && order.ChiTietDonHangs != null)
            {
                foreach (ChiTietDonHang ct in order.ChiTietDonHangs)
                {
                    if (ct.BienThe != null)
                    {
                        ct.BienThe.SoLuongTon += ct.SoLuong;
                    }
                }
            }

            order.TrangThai = trangThai;
            await _context.SaveChangesAsync();

            TempData["Success"] = "Cập nhật trạng thái đơn hàng thành công.";

            return returnTo switch
            {
                "Details" => RedirectToAction(nameof(OrderDetails), new { id }),
                "Tracking" => RedirectToAction(nameof(OrderTracking)),
                _ => RedirectToAction(nameof(OrderHienCo))
            };
        }

        // THEO DÕI ĐƠN HÀNG
        public async Task<IActionResult> OrderTracking(string? search)
        {
            var query = _context.DonHangs
                .AsNoTracking()
                .Include(x => x.ChiTietDonHangs)
                .Where(x =>
                    x.TrangThai == "Đã xác nhận" ||
                    x.TrangThai == "Đang giao" ||
                    x.TrangThai == "Đã giao" ||
                    x.TrangThai == "Hoàn thành");

            if (!string.IsNullOrWhiteSpace(search))
            {
                string keyword = search.Trim();
                query = query.Where(x =>
                    x.MaDonHang.Contains(keyword) ||
                    (x.MaKhachHang != null && x.MaKhachHang.Contains(keyword)));
                ViewBag.Search = keyword;
            }

            ViewBag.Customers = await _context.NguoiDungs
                .AsNoTracking()
                .ToDictionaryAsync(x => x.MaNguoiDung, x => x);

            var orders = await query
                .OrderByDescending(x => x.NgayDat)
                .ToListAsync();

            return View("OrderTracking", orders);
        }

        // THÊM PHIÊN BẢN MÀU SẮC
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddVariant(
            string maSanPham,
            string maBienThe,
            string mauSac,
            int soLuongTon,
            IFormFile? hinhAnhBienThe,
            string? returnTo = null)
        {
            SanPham? sanPham = await _context.SanPhams
                .FirstOrDefaultAsync(x => x.MaSanPham == maSanPham);

            if (sanPham == null)
                return NotFound();

            if (string.IsNullOrWhiteSpace(maBienThe) || string.IsNullOrWhiteSpace(mauSac))
            {
                TempData["Error"] = "Vui lòng nhập đầy đủ mã phiên bản và màu sắc.";
                return returnTo == "Inventory"
                    ? RedirectToAction(nameof(Inventory))
                    : RedirectToAction(nameof(Details), new { id = maSanPham });
            }

            if (soLuongTon < 0)
            {
                TempData["Error"] = "Số lượng tồn kho không được âm.";
                return returnTo == "Inventory"
                    ? RedirectToAction(nameof(Inventory))
                    : RedirectToAction(nameof(Details), new { id = maSanPham });
            }

            string normalizedMaBienThe = maBienThe.Trim().ToUpperInvariant();
            string normalizedMauSac = mauSac.Trim();

            if (await _context.BienThes.AnyAsync(x => x.MaBienThe == normalizedMaBienThe))
            {
                TempData["Error"] = "Mã phiên bản đã tồn tại trong hệ thống.";
                return returnTo == "Inventory"
                    ? RedirectToAction(nameof(Inventory))
                    : RedirectToAction(nameof(Details), new { id = maSanPham });
            }

            if (await _context.BienThes.AnyAsync(x =>
                x.MaSanPham == maSanPham &&
                x.MauSac != null &&
                x.MauSac.ToLower() == normalizedMauSac.ToLower()))
            {
                TempData["Error"] = $"Sản phẩm này đã có phiên bản màu {normalizedMauSac}.";
                return returnTo == "Inventory"
                    ? RedirectToAction(nameof(Inventory))
                    : RedirectToAction(nameof(Details), new { id = maSanPham });
            }

            string? fileName = null;
            try
            {
                fileName = await SaveImage(hinhAnhBienThe);
            }
            catch (InvalidOperationException ex)
            {
                TempData["Error"] = ex.Message;
                return returnTo == "Inventory"
                    ? RedirectToAction(nameof(Inventory))
                    : RedirectToAction(nameof(Details), new { id = maSanPham });
            }

            BienThe bienThe = new BienThe
            {
                MaBienThe = normalizedMaBienThe,
                MaSanPham = maSanPham,
                MauSac = normalizedMauSac,
                SoLuongTon = soLuongTon,
                HinhAnh = fileName ?? sanPham.HinhAnh
            };

            _context.BienThes.Add(bienThe);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Đã thêm phiên bản màu sắc thành công.";

            if (returnTo == "Inventory")
                return RedirectToAction(nameof(Inventory), new { search = maSanPham });

            return RedirectToAction(nameof(Details), new { id = maSanPham });
        }
        // SỬA PHIÊN BẢN MÀU SẮC
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditVariant(
            string maBienThe,
            string maSanPham,
            string mauSac,
            int soLuongTon,
            IFormFile? hinhAnhBienThe)
        {
            BienThe? variant = await _context.BienThes
                .FirstOrDefaultAsync(x => x.MaBienThe == maBienThe);

            if (variant == null)
                return NotFound();

            if (string.IsNullOrWhiteSpace(mauSac) || soLuongTon < 0)
            {
                TempData["Error"] = "Màu sắc không được để trống và số lượng tồn không được âm.";
                return RedirectToAction(nameof(Details), new { id = maSanPham });
            }

            string normalizedMauSac = mauSac.Trim();

            if (await _context.BienThes.AnyAsync(x =>
                x.MaSanPham == maSanPham &&
                x.MaBienThe != maBienThe &&
                x.MauSac != null &&
                x.MauSac.ToLower() == normalizedMauSac.ToLower()))
            {
                TempData["Error"] = $"Sản phẩm này đã có phiên bản màu {normalizedMauSac}.";
                return RedirectToAction(nameof(Details), new { id = maSanPham });
            }

            try
            {
                string? fileName = await SaveImage(hinhAnhBienThe);
                if (fileName != null)
                {
                    variant.HinhAnh = fileName;
                }
            }
            catch (InvalidOperationException ex)
            {
                TempData["Error"] = ex.Message;
                return RedirectToAction(nameof(Details), new { id = maSanPham });
            }

            variant.MauSac = normalizedMauSac;
            variant.SoLuongTon = soLuongTon;

            await _context.SaveChangesAsync();

            TempData["Success"] = "Cập nhật phiên bản sản phẩm thành công.";
            return RedirectToAction(nameof(Details), new { id = maSanPham });
        }
        // XÓA PHIÊN BẢN MÀU SẮC
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "QuanLy")]
        public async Task<IActionResult> DeleteVariant(string id, string maSanPham)
        {
            BienThe? variant = await _context.BienThes
                .FirstOrDefaultAsync(x => x.MaBienThe == id);

            if (variant == null)
                return NotFound();

            bool hasOrder = await _context.ChiTietDonHangs
                .AnyAsync(x => x.MaBienThe == id);

            if (hasOrder)
            {
                TempData["Error"] = "Không thể xóa phiên bản đã phát sinh đơn hàng.";
                return RedirectToAction(nameof(Details), new { id = maSanPham });
            }

            List<ChiTietGioHang> cartItems = await _context.ChiTietGioHangs
                .Where(x => x.MaBienThe == id)
                .ToListAsync();

            if (cartItems.Any())
            {
                _context.ChiTietGioHangs.RemoveRange(cartItems);
            }

            _context.BienThes.Remove(variant);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Đã xóa phiên bản sản phẩm.";
            return RedirectToAction(nameof(Details), new { id = maSanPham });
        }
    }
}