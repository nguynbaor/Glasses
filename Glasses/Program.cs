using Glasses.Data;
using Glasses.Models;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<QuanLyBanKinhDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.LogoutPath = "/Account/Logout";
        options.AccessDeniedPath = "/Account/AccessDenied";
        options.ExpireTimeSpan = TimeSpan.FromDays(7);
        options.SlidingExpiration = true;
        options.Cookie.HttpOnly = true;
        options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
        options.Cookie.Name = "GlassesAuth";
    });

builder.Services.AddAuthorization();
builder.Services.AddControllersWithViews();

WebApplication app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    //app.UseHsts();
}

//app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthentication(); // 1. Kiểm tra danh tính từ Cookie
app.UseAuthorization();  // 2. Kiểm tra quyền [Authorize]

app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Home}/{action=Index}/{id?}");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

using (IServiceScope scope = app.Services.CreateScope())
{
    QuanLyBanKinhDbContext context = scope.ServiceProvider.GetRequiredService<QuanLyBanKinhDbContext>();

    string adminEmail = "admin@gmail.com";
    if (!context.NguoiDungs.Any(u => u.Email == adminEmail || u.MaNguoiDung == "ND_ADMIN01"))
    {
        NguoiDung adminUser = new NguoiDung
        {
            MaNguoiDung = "ND_ADMIN01",
            HoVaTen = "Quản Lý Cửa Hàng",
            Email = adminEmail,
            SoDienThoai = "0900000001",
            MatKhau = BCrypt.Net.BCrypt.HashPassword("123456"),
            PhanQuyen = 1
        };
        context.NguoiDungs.Add(adminUser);

        if (!context.QuanLies.Any(q => q.MaQuanLy == "ND_ADMIN01"))
        {
            context.QuanLies.Add(new QuanLy { MaQuanLy = "ND_ADMIN01" });
        }
    }

    string staffEmail = "staff@gmail.com";
    if (!context.NguoiDungs.Any(u => u.Email == staffEmail || u.MaNguoiDung == "ND_STAFF01"))
    {
        NguoiDung staffUser = new NguoiDung
        {
            MaNguoiDung = "ND_STAFF01",
            HoVaTen = "Nhân Viên Cửa Hàng",
            Email = staffEmail,
            SoDienThoai = "0900000002",
            MatKhau = BCrypt.Net.BCrypt.HashPassword("123456"),
            PhanQuyen = 2
        };
        context.NguoiDungs.Add(staffUser);

        if (!context.NhanViens.Any(n => n.MaNhanVien == "ND_STAFF01"))
        {
            context.NhanViens.Add(new NhanVien { MaNhanVien = "ND_STAFF01" });
        }
    }

    context.SaveChanges();
}

app.Run();
