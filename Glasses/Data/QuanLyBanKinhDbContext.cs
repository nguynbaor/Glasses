using Microsoft.EntityFrameworkCore;
using Glasses.Models;
namespace Glasses.Data
{
    public class QuanLyBanKinhDbContext : DbContext
    {
        public QuanLyBanKinhDbContext(DbContextOptions<QuanLyBanKinhDbContext> options) : base(options) { }
        public DbSet<DanhMuc> DanhMucs => Set<DanhMuc>();
        public DbSet<ThuongHieu> ThuongHieus => Set<ThuongHieu>();
        public DbSet<SanPham> SanPhams => Set<SanPham>();
        public DbSet<BienThe> BienThes => Set<BienThe>();
        public DbSet<DonHang> DonHangs => Set<DonHang>();
        public DbSet<ChiTietDonHang> ChiTietDonHangs => Set<ChiTietDonHang>();
        public DbSet<ChiTietGioHang> ChiTietGioHangs => Set<ChiTietGioHang>();
        public DbSet<GioHang> GioHangs => Set<GioHang>();
        public DbSet<ThanhToan> ThanhToans => Set<ThanhToan>();
        public DbSet<NguoiDung> NguoiDungs => Set<NguoiDung>();
        public DbSet<KhachHang> KhachHangs => Set<KhachHang>();
        public DbSet<NhanVien> NhanViens => Set<NhanVien>();
        public DbSet<QuanLy> QuanLies => Set<QuanLy>();
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            modelBuilder.Entity<ChiTietDonHang>().HasKey(x => new { x.MaDonHang, x.MaBienThe });
            modelBuilder.Entity<ChiTietGioHang>().HasKey(x => new { x.MaGioHang, x.MaBienThe });
            modelBuilder.Entity<ChiTietDonHang>().HasOne(x => x.DonHang).WithMany(x => x.ChiTietDonHangs).HasForeignKey(x => x.MaDonHang);
            modelBuilder.Entity<ChiTietDonHang>().HasOne(x => x.BienThe).WithMany(x => x.ChiTietDonHangs).HasForeignKey(x => x.MaBienThe);
            modelBuilder.Entity<ThanhToan>().HasOne(x => x.DonHang).WithMany().HasForeignKey(x => x.MaDonHang);
            modelBuilder.Entity<ChiTietGioHang>().HasOne(x => x.GioHang).WithMany(x => x.ChiTietGioHangs).HasForeignKey(x => x.MaGioHang);
            modelBuilder.Entity<ChiTietGioHang>().HasOne(x => x.BienThe).WithMany(x => x.ChiTietGioHangs).HasForeignKey(x => x.MaBienThe);
            modelBuilder.Entity<NguoiDung>().HasIndex(x => x.Email).IsUnique();
            modelBuilder.Entity<KhachHang>().HasOne<NguoiDung>().WithOne().HasForeignKey<KhachHang>(x => x.MaKhachHang);
            modelBuilder.Entity<NhanVien>().HasOne<NguoiDung>().WithOne().HasForeignKey<NhanVien>(x => x.MaNhanVien);
            modelBuilder.Entity<QuanLy>().HasOne<NguoiDung>().WithOne().HasForeignKey<QuanLy>(x => x.MaQuanLy);
        }
    }
}
