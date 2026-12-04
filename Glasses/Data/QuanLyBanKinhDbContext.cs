
using Microsoft.EntityFrameworkCore;
using Glasses.Models;

namespace Glasses.Data
{
    public class QuanLyBanKinhDbContext : DbContext
    {
        public QuanLyBanKinhDbContext(
            DbContextOptions options) : base(options)
        {
        }

        public DbSet<DanhMuc> DanhMucs { get; set; }
        public DbSet<ThuongHieu> ThuongHieus { get; set; }
        public DbSet<SanPham> SanPhams { get; set; }
        public DbSet<DonHang> DonHangs { get; set; }
        public DbSet<ChiTietDonHang> ChiTietDonHangs { get; set; }

        public DbSet<NguoiDung> NguoiDungs => Set<NguoiDung>();
        public DbSet<KhachHang> KhachHangs => Set<KhachHang>();
        public DbSet<NhanVien> NhanViens => Set<NhanVien>();
        public DbSet<QuanLy> QuanLies => Set<QuanLy>();

        public DbSet<BienThe> BienThes { get; set; }
        public DbSet<GioHang> GioHangs { get; set; }
        public DbSet<ChiTietGioHang> ChiTietGioHangs { get; set; }

        protected override void OnModelCreating(
            ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<ChiTietDonHang>()
                .HasKey(x => new
                {
                    x.MaDonHang,
                    x.MaBienThe
                });

            modelBuilder.Entity<ChiTietGioHang>()
                .HasKey(x => new
                {
                    x.MaGioHang,
                    x.MaBienThe
                });

            modelBuilder.Entity<NguoiDung>()
                .HasIndex(x => x.Email)
                .IsUnique();

            modelBuilder.Entity<KhachHang>()
                .HasOne<NguoiDung>()
                .WithOne()
                .HasForeignKey<KhachHang>(
                    x => x.MaKhachHang);

            modelBuilder.Entity<NhanVien>()
                .HasOne<NguoiDung>()
                .WithOne()
                .HasForeignKey<NhanVien>(
                    x => x.MaNhanVien);

            modelBuilder.Entity<QuanLy>()
                .HasOne<NguoiDung>()
                .WithOne()
                .HasForeignKey<QuanLy>(
                    x => x.MaQuanLy);

            modelBuilder.Entity<ChiTietDonHang>()
                .HasOne(x => x.BienThe)
                .WithMany(x => x.ChiTietDonHangs)
                .HasForeignKey(x => x.MaBienThe);
        }
    }
}
