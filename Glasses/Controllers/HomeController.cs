using Glasses.Data;
using Glasses.Models;
using Glasses.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace Glasses.Controllers
{
    public class HomeController : Controller
    {
        private readonly QuanLyBanKinhDbContext _context;

        public HomeController(QuanLyBanKinhDbContext context)
        {
            _context = context;
        }

        // GET: / hoặc /Home/Index
        public async Task<IActionResult> Index()
        {
            var sanPhams = await _context.SanPhams
                .Include(s => s.DanhMuc)
                .Include(s => s.ThuongHieu)
                .ToListAsync();

            return View(sanPhams);
        }

        // POST: /Home/AddToCart
        [HttpPost]
        [Authorize(Roles = "KhachHang")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddToCart(string maSanPham, string maBienThe, int soLuong = 1)
        {
            if (User.Identity?.IsAuthenticated != true)
            {
                string returnUrl = Url.Action("Details", "Product", new { id = maSanPham }) ?? "/";
                return RedirectToAction("Login", "Account", new { returnUrl });
            }

            if (soLuong < 1) soLuong = 1;

            var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var emailClaim = User.FindFirstValue(ClaimTypes.Email) ?? User.Identity.Name;

            var nguoiDung = await _context.NguoiDungs
                .FirstOrDefaultAsync(u => u.MaNguoiDung == userIdClaim || u.Email == emailClaim);

            if (nguoiDung == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var khachHang = await _context.KhachHangs
                .FirstOrDefaultAsync(k => k.MaKhachHang == nguoiDung.MaNguoiDung);

            if (khachHang == null)
            {
                khachHang = new KhachHang { MaKhachHang = nguoiDung.MaNguoiDung };
                _context.KhachHangs.Add(khachHang);
                await _context.SaveChangesAsync();
            }

            var bienThe = await _context.BienThes
                .FirstOrDefaultAsync(b => b.MaBienThe == maBienThe);

            if (bienThe == null || bienThe.SoLuongTon <= 0)
            {
                TempData["Error"] = "Biến thể sản phẩm không tồn tại hoặc đã hết hàng.";
                return RedirectToAction("Details", "Product", new { id = maSanPham });
            }

            var gioHang = await _context.GioHangs
                .FirstOrDefaultAsync(g => g.MaKhachHang == khachHang.MaKhachHang);

            if (gioHang == null)
            {
                gioHang = new GioHang
                {
                    MaGioHang = "GH" + Guid.NewGuid().ToString("N")[..8].ToUpper(),
                    MaKhachHang = khachHang.MaKhachHang
                };
                _context.GioHangs.Add(gioHang);
                await _context.SaveChangesAsync();
            }

            var chiTiet = await _context.ChiTietGioHangs
                .FirstOrDefaultAsync(c => c.MaGioHang == gioHang.MaGioHang && c.MaBienThe == maBienThe);

            if (chiTiet != null)
            {
                int tongMoi = chiTiet.SoLuong + soLuong;
                chiTiet.SoLuong = tongMoi > bienThe.SoLuongTon ? bienThe.SoLuongTon : tongMoi;
            }
            else
            {
                chiTiet = new ChiTietGioHang
                {
                    MaGioHang = gioHang.MaGioHang,
                    MaBienThe = maBienThe,
                    SoLuong = soLuong > bienThe.SoLuongTon ? bienThe.SoLuongTon : soLuong
                };
                _context.ChiTietGioHangs.Add(chiTiet);
            }

            await _context.SaveChangesAsync();

            return RedirectToAction("Cart", "Home");
        }

        // GET: /Home/Cart
        [HttpGet]
        [Authorize(Roles = "KhachHang")]
        public async Task<IActionResult> Cart()
        {
            if (User.Identity?.IsAuthenticated != true)
            {
                return RedirectToAction("Login", "Account", new { returnUrl = Url.Action("Cart", "Home") });
            }

            var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var emailClaim = User.FindFirstValue(ClaimTypes.Email) ?? User.Identity.Name;

            var nguoiDung = await _context.NguoiDungs
                .FirstOrDefaultAsync(u => u.MaNguoiDung == userIdClaim || u.Email == emailClaim);

            if (nguoiDung == null)
            {
                return View(new List<ChiTietGioHang>());
            }

            var gioHang = await _context.GioHangs
                .FirstOrDefaultAsync(g => g.MaKhachHang == nguoiDung.MaNguoiDung);

            if (gioHang == null)
            {
                return View(new List<ChiTietGioHang>());
            }

            var items = await _context.ChiTietGioHangs
                .Where(c => c.MaGioHang == gioHang.MaGioHang)
                .Include(c => c.BienThe)
                    .ThenInclude(b => b!.SanPham)
                .ToListAsync();

            return View(items);
        }

        // POST: /Home/UpdateCartQuantity
        [HttpPost]
        [Authorize(Roles = "KhachHang")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateCartQuantity(string maGioHang, string maBienThe, int soLuong)
        {
            var chiTiet = await _context.ChiTietGioHangs
                .Include(c => c.BienThe)
                .FirstOrDefaultAsync(c => c.MaGioHang == maGioHang && c.MaBienThe == maBienThe);

            if (chiTiet != null)
            {
                if (soLuong <= 0)
                {
                    _context.ChiTietGioHangs.Remove(chiTiet);
                }
                else
                {
                    int maxStock = chiTiet.BienThe?.SoLuongTon ?? soLuong;
                    chiTiet.SoLuong = soLuong > maxStock ? maxStock : soLuong;
                }
                await _context.SaveChangesAsync();
            }

            return RedirectToAction("Cart", "Home");
        }

        // POST: /Home/RemoveFromCart
        [HttpPost]
        [Authorize(Roles = "KhachHang")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RemoveFromCart(string maGioHang, string maBienThe)
        {
            var chiTiet = await _context.ChiTietGioHangs
                .FirstOrDefaultAsync(c => c.MaGioHang == maGioHang && c.MaBienThe == maBienThe);

            if (chiTiet != null)
            {
                _context.ChiTietGioHangs.Remove(chiTiet);
                await _context.SaveChangesAsync();
            }

            return RedirectToAction("Cart", "Home");
        }

        // GET: /Home/Checkout
        [HttpGet]
        [Authorize(Roles = "KhachHang")]
        public async Task<IActionResult> Checkout()
        {
            if (User.Identity?.IsAuthenticated != true)
            {
                return RedirectToAction("Login", "Account", new { returnUrl = Url.Action("Checkout", "Home") });
            }

            var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var emailClaim = User.FindFirstValue(ClaimTypes.Email) ?? User.Identity.Name;

            var nguoiDung = await _context.NguoiDungs
                .FirstOrDefaultAsync(u => u.MaNguoiDung == userIdClaim || u.Email == emailClaim);

            if (nguoiDung == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var gioHang = await _context.GioHangs
                .FirstOrDefaultAsync(g => g.MaKhachHang == nguoiDung.MaNguoiDung);

            if (gioHang == null)
            {
                return RedirectToAction("Cart", "Home");
            }

            var items = await _context.ChiTietGioHangs
                .Where(c => c.MaGioHang == gioHang.MaGioHang)
                .Include(c => c.BienThe)
                    .ThenInclude(b => b!.SanPham)
                .ToListAsync();

            if (!items.Any())
            {
                return RedirectToAction("Cart", "Home");
            }

            CheckoutViewModel model = new CheckoutViewModel
            {
                HoTenNguoiNhan = string.Empty,
                SoDienThoai = string.Empty,
                DiaChiGiaoHang = string.Empty,
                GhiChu = string.Empty,
                PhuongThucThanhToan = "Thanh toán khi nhận hàng",
                CartItems = items,
                TongTien = items.Sum(i => (i.BienThe?.SanPham?.GiaDaGiam ?? 0m) * i.SoLuong)
            };

            return View(model);
        }

        // POST: /Home/Checkout
        [HttpPost]
        [Authorize(Roles = "KhachHang")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Checkout(CheckoutViewModel model)
        {
            if (User.Identity?.IsAuthenticated != true)
            {
                return RedirectToAction("Login", "Account");
            }

            var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var emailClaim = User.FindFirstValue(ClaimTypes.Email) ?? User.Identity.Name;

            var nguoiDung = await _context.NguoiDungs
                .FirstOrDefaultAsync(u => u.MaNguoiDung == userIdClaim || u.Email == emailClaim);

            if (nguoiDung == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var gioHang = await _context.GioHangs
                .FirstOrDefaultAsync(g => g.MaKhachHang == nguoiDung.MaNguoiDung);

            if (gioHang == null)
            {
                return RedirectToAction("Cart", "Home");
            }

            var items = await _context.ChiTietGioHangs
                .Where(c => c.MaGioHang == gioHang.MaGioHang)
                .Include(c => c.BienThe)
                    .ThenInclude(b => b!.SanPham)
                .ToListAsync();

            if (!items.Any())
            {
                return RedirectToAction("Cart", "Home");
            }

            model.CartItems = items;
            model.TongTien = items.Sum(i => (i.BienThe?.SanPham?.GiaDaGiam ?? 0) * i.SoLuong);

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            foreach (var item in items)
            {
                if (item.BienThe == null || item.BienThe.SoLuongTon < item.SoLuong)
                {
                    ModelState.AddModelError("", $"Sản phẩm \"{item.BienThe?.SanPham?.TenSanPham}\" ({item.BienThe?.MauSac}) không đủ số lượng tồn kho.");
                    return View(model);
                }
            }

            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                var khachHang = await _context.KhachHangs
                    .FirstOrDefaultAsync(k => k.MaKhachHang == nguoiDung.MaNguoiDung);
                if (khachHang == null)
                {
                    khachHang = new KhachHang { MaKhachHang = nguoiDung.MaNguoiDung };
                    _context.KhachHangs.Add(khachHang);
                    await _context.SaveChangesAsync();
                }

                string maDonHang = "DH" + DateTime.Now.ToString("yyMMddHHmmss");
                var donHang = new DonHang
                {
                    MaDonHang = maDonHang,
                    MaKhachHang = nguoiDung.MaNguoiDung,
                    NgayDat = DateTime.Now,
                    TongTien = model.TongTien,
                    TrangThai = "Chờ xác nhận"
                };
                _context.DonHangs.Add(donHang);
                await _context.SaveChangesAsync();

                foreach (var item in items)
                {
                    decimal donGia = item.BienThe?.SanPham?.GiaDaGiam ?? 0;

                    var ctDonHang = new ChiTietDonHang
                    {
                        MaDonHang = maDonHang,
                        MaBienThe = item.MaBienThe,
                        SoLuong = item.SoLuong,
                        DonGia = donGia,
                        TongTien = donGia * item.SoLuong
                    };
                    _context.ChiTietDonHangs.Add(ctDonHang);

                    if (item.BienThe != null)
                    {
                        item.BienThe.SoLuongTon -= item.SoLuong;
                    }
                }

                _context.ChiTietGioHangs.RemoveRange(items);

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                TempData["ShippingInfo"] = $"{model.HoTenNguoiNhan} - {model.SoDienThoai} - {model.DiaChiGiaoHang}" +
                                           (string.IsNullOrWhiteSpace(model.GhiChu) ? "" : $" (Ghi chú: {model.GhiChu})");

                return RedirectToAction("OrderSuccess", "Home", new { id = maDonHang });
            }
            catch
            {
                await transaction.RollbackAsync();
                ModelState.AddModelError("", "Có lỗi xảy ra trong quá trình xử lý đơn hàng. Vui lòng thử lại.");
                return View(model);
            }
        }

        // GET: /Home/OrderSuccess/DH...
        [HttpGet]
        [Authorize]
        public async Task<IActionResult> OrderSuccess(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return RedirectToAction("Index", "Home");
            }

            var donHang = await _context.DonHangs
                .Include(d => d.ChiTietDonHangs)
                .FirstOrDefaultAsync(d => d.MaDonHang == id);

            if (donHang == null)
            {
                return RedirectToAction("Index", "Home");
            }

            var maBienThes = donHang.ChiTietDonHangs?.Select(ct => ct.MaBienThe).ToList() ?? new List<string>();
            var bienTheDict = await _context.BienThes
                .Include(b => b.SanPham)
                .Where(b => maBienThes.Contains(b.MaBienThe))
                .ToDictionaryAsync(b => b.MaBienThe);

            ViewBag.BienTheDict = bienTheDict;

            return View(donHang);
        }
    }
}