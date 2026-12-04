using Glasses.Data;
using Glasses.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Glasses.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class StaffController : Controller
    {
        private readonly QuanLyBanKinhDbContext _context;

        public StaffController(QuanLyBanKinhDbContext context)
        {
            _context = context;
        }

        // GET: /Admin/Staff
        public async Task<IActionResult> Index()
        {
            List<NguoiDung> staffList = await _context.NguoiDungs
                .Where(u => u.PhanQuyen == 1 || u.PhanQuyen == 2)
                .ToListAsync();
            return View(staffList);
        }

        // GET: /Admin/Staff/Create
        [HttpGet]
        public IActionResult Create()
        {
            return View();
        }

        // POST: /Admin/Staff/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(string email, string matKhau, int phanQuyen)
        {
            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(matKhau))
            {
                ViewBag.Error = "Vui lòng nhập đầy đủ Email và Mật khẩu.";
                return View();
            }

            bool emailExists = await _context.NguoiDungs.AnyAsync(u => u.Email == email.Trim());
            if (emailExists)
            {
                ViewBag.Error = "Email này đã tồn tại trong hệ thống.";
                return View();
            }

            int quyenValue = (phanQuyen == 1) ? 1 : 2;
            string newUserId = "ND_" + DateTime.Now.ToString("yyMMddHHmmss");

            NguoiDung nguoiDung = new NguoiDung
            {
                MaNguoiDung = newUserId,
                Email = email.Trim(),
                MatKhau = BCrypt.Net.BCrypt.HashPassword(matKhau),
                PhanQuyen = quyenValue
            };
            _context.NguoiDungs.Add(nguoiDung);

            if (quyenValue == 1)
            {
                _context.QuanLies.Add(new QuanLy { MaQuanLy = newUserId });
            }
            else
            {
                _context.NhanViens.Add(new NhanVien { MaNhanVien = newUserId });
            }

            await _context.SaveChangesAsync();
            return RedirectToAction("Index");
        }
    }
}