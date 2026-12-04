
using Glasses.Data;
using Glasses.Models;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

// 1. KẾT NỐI DATABASE
builder.Services.AddDbContext<QuanLyBanKinhDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection")
    )
);

// 2. CẤU HÌNH ĐĂNG NHẬP COOKIE - CHỈ ĐĂNG KÝ MỘT LẦN
builder.Services.AddAuthentication(
    CookieAuthenticationDefaults.AuthenticationScheme
)
.AddCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.LogoutPath = "/Account/Logout";
    options.AccessDeniedPath = "/Account/AccessDenied";

    options.ExpireTimeSpan = TimeSpan.FromDays(7);
    options.SlidingExpiration = true;

    options.Cookie.HttpOnly = true;
    options.Cookie.SecurePolicy =
        CookieSecurePolicy.SameAsRequest;

    options.Cookie.Name = "GlassesAuth";
});

// 3. PHÂN QUYỀN
builder.Services.AddAuthorization();

// 4. ĐĂNG KÝ MVC
builder.Services.AddControllersWithViews();

// 5. KHỞI TẠO ỨNG DỤNG
WebApplication app = builder.Build();

// 6. MIDDLEWARE
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

// 7. ĐỊNH TUYẾN AREA ADMIN
app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Home}/{action=Index}/{id?}"
);

// 8. ĐỊNH TUYẾN MẶC ĐỊNH
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}"
);

// 9. TẠO TÀI KHOẢN ADMIN VÀ NHÂN VIÊN MẪU
using (IServiceScope scope = app.Services.CreateScope())
{
    QuanLyBanKinhDbContext context =
        scope.ServiceProvider.GetRequiredService<QuanLyBanKinhDbContext>();

    // TÀI KHOẢN QUẢN LÝ
    string adminEmail = "admin@gmail.com";

    NguoiDung? adminUser = context.NguoiDungs
        .FirstOrDefault(u =>
            u.Email == adminEmail ||
            u.MaNguoiDung == "ND_ADMIN01");

    if (adminUser == null)
    {
        adminUser = new NguoiDung
        {
            MaNguoiDung = "ND_ADMIN01",
            HoVaTen = "Quản Lý Cửa Hàng",
            Email = adminEmail,
            SoDienThoai = "0900000001",
            MatKhau = BCrypt.Net.BCrypt.HashPassword("123456"),
            PhanQuyen = 1
        };

        context.NguoiDungs.Add(adminUser);
        context.SaveChanges();
    }

    if (!context.QuanLies.Any(
        q => q.MaQuanLy == adminUser.MaNguoiDung))
    {
        context.QuanLies.Add(new QuanLy
        {
            MaQuanLy = adminUser.MaNguoiDung
        });
    }

    // TÀI KHOẢN NHÂN VIÊN
    string staffEmail = "staff@gmail.com";

    NguoiDung? staffUser = context.NguoiDungs
        .FirstOrDefault(u =>
            u.Email == staffEmail ||
            u.MaNguoiDung == "ND_STAFF01");

    if (staffUser == null)
    {
        staffUser = new NguoiDung
        {
            MaNguoiDung = "ND_STAFF01",
            HoVaTen = "Nhân Viên Cửa Hàng",
            Email = staffEmail,
            SoDienThoai = "0900000002",
            MatKhau = BCrypt.Net.BCrypt.HashPassword("123456"),
            PhanQuyen = 2
        };

        context.NguoiDungs.Add(staffUser);
        context.SaveChanges();
    }

    if (!context.NhanViens.Any(
        n => n.MaNhanVien == staffUser.MaNguoiDung))
    {
        context.NhanViens.Add(new NhanVien
        {
            MaNhanVien = staffUser.MaNguoiDung
        });
    }

    context.SaveChanges();
}

// 10. CHẠY ỨNG DỤNG
app.Run();
