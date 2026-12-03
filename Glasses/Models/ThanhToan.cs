using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
namespace Glasses.Models
{
    [Table("ThanhToan")]
    public class ThanhToan
    {
        [Key, Column("maThanhToan"), StringLength(50)] public string MaThanhToan { get; set; } = string.Empty;
        [Required, Column("maDonHang"), StringLength(50)] public string MaDonHang { get; set; } = string.Empty;
        [Column("hinhThuc"), StringLength(50)] public string? HinhThuc { get; set; }
        [Column("soTien", TypeName="decimal(18,2)")] public decimal SoTien { get; set; }
        [Column("ngayThanhToan")] public DateTime? NgayThanhToan { get; set; }
        [Column("trangThai"), StringLength(50)] public string? TrangThai { get; set; }
        [ForeignKey(nameof(MaDonHang))] public DonHang? DonHang { get; set; }
    }
}
