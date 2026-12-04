using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Glasses.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "QuanLy,NhanVien")]
    public class SettingController : Controller
    {
        public IActionResult CaiDat()
        {
            return View();
        }
    }
}
