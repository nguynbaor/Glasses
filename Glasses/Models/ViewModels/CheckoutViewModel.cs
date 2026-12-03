using System.ComponentModel.DataAnnotations;
namespace Glasses.Models.ViewModels
{
    public class CheckoutViewModel
    {
        [Required(ErrorMessage="Vui lòng chọn phương thức thanh toán")]
        public string PhuongThucThanhToan { get; set; } = "Thanh toán khi nhận hàng";
        public string CartJson { get; set; } = "[]";
    }
    public class CartLineInput
    {
        public string Id { get; set; } = string.Empty; // MaBienThe
        public int Quantity { get; set; }
    }
}
