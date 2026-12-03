using Glasses.Data;
using Glasses.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace Glasses.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "QuanLy,NhanVien")]
    public class ProductController : Controller
    {
        private readonly QuanLyBanKinhDbContext _context;

        public ProductController(QuanLyBanKinhDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> AddProduct()
        {
            // Load danh sách Danh mục và Thương hiệu cho dropdown list
            ViewBag.DanhMucs = await _context.DanhMucs.ToListAsync();
            ViewBag.ThuongHieus = await _context.ThuongHieus.ToListAsync();

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddProduct(SanPham sanPham, IFormFile? HinhAnhFile)
        {
            if (sanPham.Gia > 0)
            {
                sanPham.GiaDaGiam = sanPham.Gia - (sanPham.Gia * sanPham.PhanTramGiam / 100m);
            }

            // Kiểm tra trùng mã sản phẩm
            if (await _context.SanPhams.AnyAsync(s => s.MaSanPham == sanPham.MaSanPham))
            {
                ModelState.AddModelError("MaSanPham", "Mã sản phẩm này đã tồn tại.");
            }

            // 2. Kiểm tra trùng Tên sản phẩm
            if (!string.IsNullOrEmpty(sanPham.TenSanPham) && await _context.SanPhams.AnyAsync(s => s.TenSanPham.Trim().ToLower() == sanPham.TenSanPham.Trim().ToLower()))
            {
                ModelState.AddModelError("TenSanPham", "Tên sản phẩm này đã tồn tại trong hệ thống.");
            }

            ModelState.Remove("DanhMuc");
            ModelState.Remove("ThuongHieu");
            ModelState.Remove("HinhAnh");

            if (ModelState.IsValid)
            {
                if (HinhAnhFile != null && HinhAnhFile.Length > 0)
                {
                    var fileName = Path.GetFileName(HinhAnhFile.FileName);
                    var folder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot/Admin/images/products");
                    Directory.CreateDirectory(folder);
                    fileName = Guid.NewGuid().ToString("N") + Path.GetExtension(fileName);
                    var filePath = Path.Combine(folder, fileName);

                    using (var stream = new FileStream(filePath, FileMode.Create))
                    {
                        await HinhAnhFile.CopyToAsync(stream);
                    }
                    sanPham.HinhAnh = fileName;
                }

                _context.SanPhams.Add(sanPham);
                await _context.SaveChangesAsync();

                return Redirect("/Admin/Product/ProductHienCo");
            }
            ViewBag.DanhMucs = await _context.DanhMucs.ToListAsync();
            ViewBag.ThuongHieus = await _context.ThuongHieus.ToListAsync();
            return View(sanPham);
        }

        public async Task<IActionResult> ProductHienCo()
        {
            var danhSachSanPham = await _context.SanPhams
                                        .Include(s => s.DanhMuc)
                                        .Include(s => s.ThuongHieu)
                                        .ToListAsync();
            return View(danhSachSanPham);
        }

        [HttpGet]
        public IActionResult AddBrand()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddBrand(ThuongHieu thuongHieu)
        {
            // Kiểm tra trùng mã thương hiệu
            if (await _context.ThuongHieus.AnyAsync(t => t.MaThuongHieu == thuongHieu.MaThuongHieu))
            {
                ModelState.AddModelError("MaThuongHieu", "Mã thương hiệu này đã tồn tại.");
            }

            // 2. Kiểm tra trùng Tên thương hiệu
            if (!string.IsNullOrEmpty(thuongHieu.TenThuongHieu) && await _context.ThuongHieus.AnyAsync(t => t.TenThuongHieu.Trim().ToLower() == thuongHieu.TenThuongHieu.Trim().ToLower()))
            {
                ModelState.AddModelError("TenThuongHieu", "Tên thương hiệu này đã tồn tại trong hệ thống.");
            }

            ModelState.Remove("SanPhams");

            if (ModelState.IsValid)
            {
                _context.ThuongHieus.Add(thuongHieu);
                await _context.SaveChangesAsync();

                return Redirect("/Admin/Product/BrandHienCo");
            }

            return View(thuongHieu);
        }

        public async Task<IActionResult> BrandHienCo()
        {
            var danhSachThuongHieu = await _context.ThuongHieus
                                        .Include(s => s.SanPhams)
                                        .ToListAsync();
            return View(danhSachThuongHieu);
        }

        [HttpGet]
        public IActionResult AddCategory()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddCategory(DanhMuc danhMuc)
        {
            // 1. Kiểm tra trùng Mã danh mục
            if (await _context.DanhMucs.AnyAsync(d => d.MaDanhMuc == danhMuc.MaDanhMuc))
            {
                ModelState.AddModelError("MaDanhMuc", "Mã danh mục này đã tồn tại.");
            }

            // 2. Kiểm tra trùng Tên danh mục
            if (!string.IsNullOrEmpty(danhMuc.TenDanhMuc) &&
                await _context.DanhMucs.AnyAsync(d => d.TenDanhMuc.Trim().ToLower() == danhMuc.TenDanhMuc.Trim().ToLower()))
            {
                ModelState.AddModelError("TenDanhMuc", "Tên danh mục này đã tồn tại trong hệ thống.");
            }

            ModelState.Remove("SanPhams");

            if (ModelState.IsValid)
            {
                _context.DanhMucs.Add(danhMuc);
                await _context.SaveChangesAsync();

                return Redirect("/Admin/Product/CategoryHienCo");
            }

            return View(danhMuc);
        }

        public async Task<IActionResult> CategoryHienCo()
        {
            var danhSachDanhMuc = await _context.DanhMucs
                                        .Include(s => s.SanPhams)
                                        .ToListAsync();
            return View(danhSachDanhMuc);
        }


        public async Task<IActionResult> Details(string id)
        {
            var product = await _context.SanPhams.Include(x => x.BienThes).Include(x => x.DanhMuc).Include(x => x.ThuongHieu).FirstOrDefaultAsync(x => x.MaSanPham == id);
            return product == null ? NotFound() : View(product);
        }

        [HttpGet]
        public async Task<IActionResult> Edit(string id)
        {
            var product = await _context.SanPhams.FindAsync(id);
            if (product == null) return NotFound();
            await LoadProductLists(); return View(product);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(string id, SanPham model, IFormFile? HinhAnhFile)
        {
            if (id != model.MaSanPham) return BadRequest();
            ModelState.Remove("DanhMuc"); ModelState.Remove("ThuongHieu"); ModelState.Remove("BienThes");
            if (!ModelState.IsValid) { await LoadProductLists(); return View(model); }
            var product = await _context.SanPhams.FindAsync(id); if (product == null) return NotFound();
            product.TenSanPham=model.TenSanPham; product.MaDanhMuc=model.MaDanhMuc; product.MaThuongHieu=model.MaThuongHieu; product.ThongTin=model.ThongTin; product.Gia=model.Gia; product.PhanTramGiam=model.PhanTramGiam; product.GiaDaGiam=model.Gia-(model.Gia*model.PhanTramGiam/100m); product.ChatLieu=model.ChatLieu;
            if(HinhAnhFile!=null && HinhAnhFile.Length>0){var folder=Path.Combine(Directory.GetCurrentDirectory(),"wwwroot/Admin/images/products");Directory.CreateDirectory(folder);var name=Guid.NewGuid().ToString("N")+Path.GetExtension(HinhAnhFile.FileName);using var fs=new FileStream(Path.Combine(folder,name),FileMode.Create);await HinhAnhFile.CopyToAsync(fs);product.HinhAnh=name;}
            await _context.SaveChangesAsync(); return RedirectToAction(nameof(ProductHienCo));
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(string id)
        {
            var product=await _context.SanPhams.Include(x=>x.BienThes).FirstOrDefaultAsync(x=>x.MaSanPham==id); if(product==null)return NotFound();
            var variantIds=product.BienThes.Select(x=>x.MaBienThe).ToList();
            if(await _context.ChiTietDonHangs.AnyAsync(x=>variantIds.Contains(x.MaBienThe))){TempData["Error"]="Không thể xóa sản phẩm đã phát sinh đơn hàng.";return RedirectToAction(nameof(ProductHienCo));}
            _context.BienThes.RemoveRange(product.BienThes);_context.SanPhams.Remove(product);await _context.SaveChangesAsync();return RedirectToAction(nameof(ProductHienCo));
        }

        public async Task<IActionResult> Inventory(string? id)
        {
            var q=_context.BienThes.Include(x=>x.SanPham).AsQueryable(); if(!string.IsNullOrEmpty(id))q=q.Where(x=>x.MaSanPham==id);
            return View(await q.OrderBy(x=>x.MaSanPham).ToListAsync());
        }
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateInventory(string maBienThe,int soLuongTon)
        {
            if(soLuongTon<0){TempData["Error"]="Tồn kho không được âm.";return RedirectToAction(nameof(Inventory));}
            var variant=await _context.BienThes.FindAsync(maBienThe);if(variant==null)return NotFound();variant.SoLuongTon=soLuongTon;await _context.SaveChangesAsync();return RedirectToAction(nameof(Inventory),new{id=variant.MaSanPham});
        }
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> AddVariant(string maSanPham,string maBienThe,string? mauSac,int soLuongTon,IFormFile? HinhAnhFile)
        {
            if(soLuongTon<0 || string.IsNullOrWhiteSpace(maBienThe) || !await _context.SanPhams.AnyAsync(x=>x.MaSanPham==maSanPham) || await _context.BienThes.AnyAsync(x=>x.MaBienThe==maBienThe)){TempData["Error"]="Thông tin phiên bản không hợp lệ hoặc mã đã tồn tại.";return RedirectToAction(nameof(Inventory),new{id=maSanPham});}
            string? image=null;if(HinhAnhFile!=null&&HinhAnhFile.Length>0){var folder=Path.Combine(Directory.GetCurrentDirectory(),"wwwroot/Admin/images/products");Directory.CreateDirectory(folder);image=Guid.NewGuid().ToString("N")+Path.GetExtension(HinhAnhFile.FileName);using var fs=new FileStream(Path.Combine(folder,image),FileMode.Create);await HinhAnhFile.CopyToAsync(fs);}
            _context.BienThes.Add(new BienThe{MaBienThe=maBienThe,MaSanPham=maSanPham,MauSac=mauSac,SoLuongTon=soLuongTon,HinhAnh=image});await _context.SaveChangesAsync();return RedirectToAction(nameof(Inventory),new{id=maSanPham});
        }

        public async Task<IActionResult> OrderDetails(string id)
        {
            var order=await _context.DonHangs.Include(x=>x.ChiTietDonHangs!).ThenInclude(x=>x.BienThe!).ThenInclude(x=>x.SanPham).Include(x=>x.ChiTietDonHangs!).FirstOrDefaultAsync(x=>x.MaDonHang==id);
            return order==null?NotFound():View(order);
        }
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateOrderStatus(string id,string trangThai)
        {
            var allowed=new[]{"Chờ xác nhận","Đang xử lý","Đang giao hàng","Đã giao hàng","Đã hủy"};if(!allowed.Contains(trangThai))return BadRequest();
            var order=await _context.DonHangs.Include(x=>x.ChiTietDonHangs).FirstOrDefaultAsync(x=>x.MaDonHang==id);if(order==null)return NotFound();
            if(order.TrangThai=="Đã giao hàng"||order.TrangThai=="Đã hủy") {TempData["Error"]="Đơn hàng đã kết thúc, không thể thay đổi trạng thái.";return RedirectToAction(nameof(OrderHienCo));}
            if(trangThai=="Đã hủy") {foreach(var line in order.ChiTietDonHangs??new List<ChiTietDonHang>()){var variant=await _context.BienThes.FindAsync(line.MaBienThe);if(variant!=null)variant.SoLuongTon+=line.SoLuong;}}
            order.TrangThai=trangThai;await _context.SaveChangesAsync();return RedirectToAction(nameof(OrderHienCo));
        }
        private async Task LoadProductLists(){ViewBag.DanhMucs=await _context.DanhMucs.ToListAsync();ViewBag.ThuongHieus=await _context.ThuongHieus.ToListAsync();}

        public async Task<IActionResult> OrderHienCo(string search)
        {
            var query = _context.DonHangs
                                .Include(d => d.ChiTietDonHangs!).ThenInclude(x => x.BienThe!).ThenInclude(x => x.SanPham)
                                .AsQueryable();

            if (!string.IsNullOrEmpty(search))
            {
                search = search.Trim().ToLower();
                query = query.Where(d => d.MaDonHang.ToLower().Contains(search)
                                      || (d.MaKhachHang != null && d.MaKhachHang.ToLower().Contains(search)));
            }

            var danhSachDonHang = await query.OrderByDescending(d => d.NgayDat).ToListAsync();

            return View(danhSachDonHang);
        }

        public IActionResult OrderTracking()
        {
            return View();
        }
    }
}