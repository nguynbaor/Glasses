using System.ComponentModel.DataAnnotations;

namespace Glasses.Models.ViewModels
{
    public class CheckoutViewModel
    {
        [Required(ErrorMessage = "Vui lòng nhập họ tên người nhận")]
        public string HoTenNguoiNhan { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng nhập số điện thoại")]
        public string SoDienThoai { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng nhập địa chỉ giao hàng")]
        public string DiaChiGiaoHang { get; set; } = string.Empty;

        public string? GhiChu { get; set; }

        [Required(ErrorMessage = "Vui lòng chọn phương thức thanh toán")]
        public string PhuongThucThanhToan { get; set; } = "Thanh toán khi nhận hàng";

        public List<ChiTietGioHang> CartItems { get; set; } = new List<ChiTietGioHang>();

        public decimal TongTien { get; set; }

        public string CartJson { get; set; } = "[]";
    }

    public class CartLineInput
    {
        public string Id { get; set; } = string.Empty;
        public int Quantity { get; set; }
    }
}