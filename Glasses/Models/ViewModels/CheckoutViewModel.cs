using System.ComponentModel.DataAnnotations;
using Glasses.Models;

namespace Glasses.Models.ViewModels
{
    public class CheckoutViewModel
    {
        [Required(ErrorMessage = "Vui lòng nhập họ tên người nhận")]
        public string HoTenNguoiNhan { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng nhập số điện thoại nhận hàng")]
        [Phone(ErrorMessage = "Số điện thoại không hợp lệ")]
        public string SoDienThoai { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng nhập địa chỉ giao hàng")]
        public string DiaChiGiaoHang { get; set; } = string.Empty;

        public string? GhiChu { get; set; }

        public string PhuongThucThanhToan { get; set; } = "COD";

        public List<ChiTietGioHang> CartItems { get; set; } = new List<ChiTietGioHang>();

        public decimal TongTien { get; set; }
    }
}