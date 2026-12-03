using System.Security.Claims;
using System.Text.Json;
using Glasses.Data;
using Glasses.Models;
using Glasses.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
namespace Glasses.Controllers
{
    [Authorize(Roles="KhachHang")]
    public class CheckoutController : Controller
    {
        private readonly QuanLyBanKinhDbContext _db;
        public CheckoutController(QuanLyBanKinhDbContext db) => _db=db;
        [HttpGet] public IActionResult Index() => View(new CheckoutViewModel());
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(CheckoutViewModel vm)
        {
            if(!ModelState.IsValid) return View(vm);
            List<CartLineInput>? lines;

            try
            {
                var options = new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                };

                lines = JsonSerializer.Deserialize<List<CartLineInput>>(
                    vm.CartJson,
                    options
                );
            }
            catch
            {
                lines = null;
            }

            if (lines==null || lines.Count==0) { ModelState.AddModelError("", "Giỏ hàng đang trống hoặc không hợp lệ."); return View(vm); }
            var grouped=lines.Where(x=>!string.IsNullOrWhiteSpace(x.Id)&&x.Quantity>0).GroupBy(x=>x.Id).Select(g=>new CartLineInput{Id=g.Key,Quantity=g.Sum(x=>x.Quantity)}).ToList();
            if(grouped.Count==0) { ModelState.AddModelError("", "Giỏ hàng không có sản phẩm hợp lệ."); return View(vm); }
            await using var tx=await _db.Database.BeginTransactionAsync();
            var ids=grouped.Select(x=>x.Id).ToList();
            var variants=await _db.BienThes.Include(x=>x.SanPham).Where(x=>ids.Contains(x.MaBienThe)).ToListAsync();
            if(variants.Count!=grouped.Count) { ModelState.AddModelError("", "Có phiên bản sản phẩm không còn tồn tại."); return View(vm); }
            foreach(var line in grouped){var v=variants.First(x=>x.MaBienThe==line.Id);if(v.SoLuongTon<line.Quantity){ModelState.AddModelError("",$"Sản phẩm {v.SanPham?.TenSanPham} chỉ còn {v.SoLuongTon} sản phẩm.");return View(vm);}}
            var customerId=User.FindFirstValue(ClaimTypes.NameIdentifier);
            if(string.IsNullOrEmpty(customerId)) return Challenge();
            var orderId="DH"+DateTime.Now.ToString("yyyyMMddHHmmssfff");
            decimal total=0;
            foreach(var line in grouped){var v=variants.First(x=>x.MaBienThe==line.Id);var price=v.SanPham!.GiaDaGiam;total+=price*line.Quantity;}
            var order=new DonHang{MaDonHang=orderId,MaKhachHang=customerId,NgayDat=DateTime.Now,TrangThai="Chờ xác nhận",TongTien=total};
            _db.DonHangs.Add(order);
            foreach(var line in grouped){var v=variants.First(x=>x.MaBienThe==line.Id);var price=v.SanPham!.GiaDaGiam;_db.ChiTietDonHangs.Add(new ChiTietDonHang{MaDonHang=orderId,MaBienThe=v.MaBienThe,DonGia=price,SoLuong=line.Quantity,TongTien=price*line.Quantity});v.SoLuongTon-=line.Quantity;}
            _db.ThanhToans.Add(new ThanhToan{MaThanhToan="TT"+DateTime.Now.ToString("yyyyMMddHHmmssfff"),MaDonHang=orderId,HinhThuc=vm.PhuongThucThanhToan,SoTien=total,TrangThai="Chưa thanh toán"});
            await _db.SaveChangesAsync(); await tx.CommitAsync();
            TempData["OrderId"]=orderId; return RedirectToAction(nameof(Success));
        }
        public IActionResult Success(){if(TempData["OrderId"]==null)return RedirectToAction("Index","Home");ViewBag.OrderId=TempData["OrderId"];return View();}
    }
}
