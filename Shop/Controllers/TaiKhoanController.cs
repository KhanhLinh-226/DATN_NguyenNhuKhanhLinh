using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Shop.Models;

namespace Shop.Controllers
{
    public class TaiKhoanController : Controller
    {
        private readonly ApplicationDbContext _context;

        public TaiKhoanController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var userId = HttpContext.Session.GetString("UserId");
            if (string.IsNullOrEmpty(userId))
                return RedirectToAction("Index", "DangNhap");

            var user = await _context.Nguoidungs.FindAsync(userId);
            if (user == null) return NotFound();

            var vm = new TaiKhoanViewModel
            {
                HoTen = user.HoTen,
                Email = user.Email,
                SoDienThoai = user.SoDienThoai,
                DiaChi = user.DiaChi
            };

            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(TaiKhoanViewModel vm)
        {
            var userId = HttpContext.Session.GetString("UserId");
            if (string.IsNullOrEmpty(userId))
                return RedirectToAction("Index", "DangNhap");

            // Xóa validation các trường không cần thiết
            ModelState.Remove("MatKhauMoi");
            ModelState.Remove("XacNhanMatKhau");

            if (!ModelState.IsValid)
                return View(vm);

            var user = await _context.Nguoidungs.FindAsync(userId);
            if (user == null) return NotFound();

            // Kiểm tra email đã tồn tại ở tài khoản khác chưa
            var emailTonTai = await _context.Nguoidungs
                .AnyAsync(u => u.Email == vm.Email && u.MaNguoiDung != userId);

            if (emailTonTai)
            {
                ModelState.AddModelError("Email", "Email này đã được sử dụng bởi tài khoản khác.");
                return View(vm);
            }

            // Cập nhật thông tin
            user.HoTen = vm.HoTen;
            user.Email = vm.Email;
            user.SoDienThoai = vm.SoDienThoai;
            user.DiaChi = vm.DiaChi;

            // Đổi mật khẩu nếu có nhập
            if (!string.IsNullOrWhiteSpace(vm.MatKhauMoi))
            {
                if (vm.MatKhauMoi != vm.XacNhanMatKhau)
                {
                    ModelState.AddModelError("XacNhanMatKhau", "Mật khẩu xác nhận không khớp.");
                    return View(vm);
                }
                user.MatKhau = vm.MatKhauMoi;
            }

            await _context.SaveChangesAsync();

            // Cập nhật tên mới vào session
            HttpContext.Session.SetString("UserName", user.HoTen);

            TempData["Success"] = "Cập nhật thông tin thành công!";
            return RedirectToAction("Index");
        }
    }
}
