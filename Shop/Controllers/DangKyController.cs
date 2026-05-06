using Microsoft.AspNetCore.Mvc;
using Shop.Models;
using System;
using System.Linq;

namespace Shop.Controllers
{
    public class DangKyController : Controller
    {
        private readonly ApplicationDbContext _context;

        public DangKyController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public IActionResult Index()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Index(string hoTen, string soDienThoai, string email, string password, string confirmPassword, string diaChi, bool? agreeTerms)
        {
            // Một số trình duyệt/HTML có thể không bind đúng checkbox -> ép lại từ form
            var agreed = agreeTerms ?? string.Equals(Request.Form["agreeTerms"], "on", StringComparison.OrdinalIgnoreCase);

            // Kiểm tra dữ liệu cơ bản phía server (phòng trường hợp JS bị tắt)
            if (string.IsNullOrWhiteSpace(hoTen) ||
                string.IsNullOrWhiteSpace(soDienThoai) ||
                string.IsNullOrWhiteSpace(email) ||
                string.IsNullOrWhiteSpace(password) ||
                string.IsNullOrWhiteSpace(confirmPassword) ||
                string.IsNullOrWhiteSpace(diaChi))
            {
                ViewBag.Error = "Cần nhập đầy đủ thông tin yêu cầu!";
                return View();
            }

            if (!agreed)
            {
                ViewBag.Error = "Vui lòng đồng ý với điều khoản sử dụng.";
                return View();
            }

            if (password != confirmPassword)
            {
                ViewBag.Error = "Mật khẩu xác nhận không khớp.";
                return View();
            }

            if (password.Length < 6)
            {
                ViewBag.Error = "Mật khẩu phải có ít nhất 6 ký tự.";
                return View();
            }

            // Kiểm tra thông tin khách hàng đã tồn tại (email hoặc số điện thoại)
            var existingUser = _context.Nguoidungs
                .FirstOrDefault(u => u.Email == email || u.SoDienThoai == soDienThoai);
            if (existingUser != null)
            {
                ViewBag.Error = "Thông tin khách hàng đã tồn tại!";
                return View();
            }

            // Tạo mã người dùng mới (dựa trên số lượng hiện tại + 1, ví dụ ND000001)
            var count = _context.Nguoidungs.Count() + 1;
            var maNguoiDung = "ND" + count.ToString("D6");

            var user = new Nguoidung
            {
                MaNguoiDung = maNguoiDung,
                HoTen = hoTen,
                SoDienThoai = soDienThoai,
                Email = email,
                MatKhau = password, // Thực tế nên mã hóa mật khẩu (hash)
                DiaChi = diaChi,
                VaiTro = "KhachHang"
            };

            _context.Nguoidungs.Add(user);
            _context.SaveChanges();

            // Có thể chuyển hướng sang trang đăng nhập hoặc tự động đăng nhập
            TempData["SuccessMessage"] = "Đăng ký thành công! Vui lòng đăng nhập.";
            return RedirectToAction("Index", "DangNhap");
        }
    }
}
