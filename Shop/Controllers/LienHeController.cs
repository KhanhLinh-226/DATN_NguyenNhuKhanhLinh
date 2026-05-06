using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using Shop.Models;
using Shop.ViewModels;

namespace Shop.Controllers
{
    public class LienHeController : Controller
    {
        private readonly ApplicationDbContext _context;

        public LienHeController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET
        public IActionResult Index()
        {
            return View();
        }

        // POST
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Index(LienHeViewModel model)
        {
            // Bắt buộc đăng nhập mới được gửi liên hệ
            var userId = HttpContext.Session.GetString("UserId");
            if (string.IsNullOrEmpty(userId))
            {
                TempData["Error"] = "Bạn cần đăng nhập trước khi gửi liên hệ.";
                return RedirectToAction("Index", "DangNhap");
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var tinNhan = new Tinnhan
            {
                // Lấy mã người dùng từ Session (do DangNhapController thiết lập)
                MaNguoiDung = userId,
                HoTenNguoiGui = model.HoTenNguoiGui,
                EmailNguoiGui = model.EmailNguoiGui,
                TieuDe = model.TieuDe,
                NoiDung = model.NoiDung,
                NgayGui = DateTime.Now,
                TrangThaiDoc = "Chưa đọc"
            };

            _context.Tinnhans.Add(tinNhan);
            _context.SaveChanges();

            TempData["Success"] = "Gửi liên hệ thành công!";
            return RedirectToAction("Index");
        }
    }
}