using Glasses.Data;
using Glasses.Models;
using Glasses.Models.ViewModels;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace Glasses.Controllers
{
    public class AccountController : Controller
    {
        private readonly QuanLyBanKinhDbContext _db;

        public AccountController(QuanLyBanKinhDbContext db) => _db = db;

        [HttpGet]
        public IActionResult Register()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel vm)
        {
            if (!ModelState.IsValid) return View(vm);

            string normalizedEmail = vm.Email.Trim();

            if (await _db.NguoiDungs.AnyAsync(n => n.Email.ToLower() == normalizedEmail.ToLower()))
            {
                ModelState.AddModelError(nameof(vm.Email), "Email này đã được sử dụng");
                return View(vm);
            }

            string maND = "ND" + DateTime.Now.Ticks.ToString()[^8..];

            NguoiDung nguoiDung = new NguoiDung
            {
                MaNguoiDung = maND,
                HoVaTen = vm.HoVaTen.Trim(),
                Email = normalizedEmail,
                SoDienThoai = vm.SoDienThoai.Trim(),
                MatKhau = BCrypt.Net.BCrypt.HashPassword(vm.Password),
                PhanQuyen = 3
            };

            _db.NguoiDungs.Add(nguoiDung);
            _db.KhachHangs.Add(new KhachHang { MaKhachHang = maND });

            await _db.SaveChangesAsync();

            TempData["Success"] = "Đăng ký thành công! Vui lòng đăng nhập";
            return RedirectToAction(nameof(Login));
        }

        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel vm, string? returnUrl = null)
        {
            if (!ModelState.IsValid) return View(vm);

            string normalizedEmail = vm.Email.Trim();
            NguoiDung? user = await _db.NguoiDungs
                .FirstOrDefaultAsync(n => n.Email.ToLower() == normalizedEmail.ToLower());

            if (user == null || !BCrypt.Net.BCrypt.Verify(vm.Password, user.MatKhau))
            {
                ModelState.AddModelError("", "Email hoặc mật khẩu không đúng");
                return View(vm);
            }

            string roleName = GetRoleName(user.PhanQuyen);

            List<Claim> claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.MaNguoiDung),
                new Claim(ClaimTypes.Name, user.HoVaTen),
                new Claim(ClaimTypes.Email, user.Email),
                new Claim(ClaimTypes.Role, roleName)
            };

            ClaimsIdentity identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            ClaimsPrincipal principal = new ClaimsPrincipal(identity);

            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                principal,
                new AuthenticationProperties
                {
                    IsPersistent = vm.RememberMe,
                    ExpiresUtc = vm.RememberMe
                        ? DateTimeOffset.UtcNow.AddDays(7)
                        : DateTimeOffset.UtcNow.AddHours(2)
                });

            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                return Redirect(returnUrl);

            if (user.PhanQuyen == 1 || user.PhanQuyen == 2)
                return RedirectToAction("Index", "Home", new { area = "Admin" });

            return RedirectToAction("Index", "Home");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("Login", "Account");
        }

        public IActionResult AccessDenied() => View();

        private static string GetRoleName(int phanQuyen) => phanQuyen switch
        {
            1 => "QuanLy",
            2 => "NhanVien",
            _ => "KhachHang"
        };
    }
}