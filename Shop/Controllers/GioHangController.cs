using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Shop.Models;
using Microsoft.AspNetCore.Http;
using System;

namespace Shop.Controllers
{
    public class GioHangController : Controller
    {
        private readonly ApplicationDbContext _context;

        public GioHangController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: GioHang
        [HttpGet]
        public IActionResult Index()
        {
            var userId = HttpContext.Session.GetString("UserId");
            if (string.IsNullOrEmpty(userId))
            {
                return RedirectToAction("Index", "DangNhap", new
                {
                    returnUrl = "/DatHang",
                    requireLogin = true
                });
            }

            // Hiển thị trang giỏ hàng thay vì chuyển thẳng sang trang thanh toán.
            return View();
        }

        // GET: GioHang/GetCartItems
        [HttpGet]
        public async Task<IActionResult> GetCartItems()
        {
            var userId = HttpContext.Session.GetString("UserId");
            
            if (string.IsNullOrEmpty(userId))
            {
                return Json(new { success = false, message = "Vui lòng đăng nhập" });
            }

            var cartItems = await _context.Giohangs
                .Where(g => g.MaNguoiDung == userId)
                .Include(g => g.MaBienTheNavigation)
                    .ThenInclude(bt => bt.MaSpNavigation)
                .Select(g => new GioHangViewModel
                {
                    MaBienThe = g.MaBienThe,
                    TenSp = g.MaBienTheNavigation.MaSpNavigation.TenSp,
                    MauSac = g.MaBienTheNavigation.MauSac,
                    KichCo = g.MaBienTheNavigation.KichCo,
                    GiaBan = g.MaBienTheNavigation.GiaBan,
                    SoLuong = g.SoLuong
                })
                .ToListAsync();

            var totalItems = cartItems.Sum(c => c.SoLuong);
            var totalPrice = cartItems.Sum(c => c.ThanhTien ?? 0);

            return Json(new 
            { 
                success = true, 
                items = cartItems,
                totalItems = totalItems,
                totalPrice = totalPrice
            });
        }

        // POST: GioHang/UpdateQuantity
        [HttpPost]
        public async Task<IActionResult> UpdateQuantity(string maBienThe, int soLuong)
        {
            var userId = HttpContext.Session.GetString("UserId");
            
            if (string.IsNullOrEmpty(userId))
            {
                return Json(new { success = false, message = "Vui lòng đăng nhập" });
            }

            if (soLuong <= 0)
            {
                return Json(new { success = false, message = "Số lượng phải lớn hơn 0" });
            }

            var gioHang = await _context.Giohangs
                .FirstOrDefaultAsync(g => g.MaNguoiDung == userId && g.MaBienThe == maBienThe);

            if (gioHang == null)
            {
                return Json(new { success = false, message = "Không tìm thấy sản phẩm trong giỏ hàng" });
            }

            // Kiểm tra số lượng tồn kho
            var bienThe = await _context.Bienthesanphams
                .FirstOrDefaultAsync(bt => bt.MaBienThe == maBienThe);

            if (bienThe == null)
            {
                return Json(new { success = false, message = "Không tìm thấy biến thể sản phẩm" });
            }

            if (soLuong > bienThe.SoLuongTon)
            {
                return Json(new { success = false, message = $"Số lượng vượt quá tồn kho (Tồn kho: {bienThe.SoLuongTon})" });
            }

            gioHang.SoLuong = soLuong;
            await _context.SaveChangesAsync();

            return Json(new { success = true, message = "Cập nhật số lượng thành công" });
        }

        // POST: GioHang/RemoveItem
        [HttpPost]
        public async Task<IActionResult> RemoveItem(string maBienThe)
        {
            var userId = HttpContext.Session.GetString("UserId");
            if (string.IsNullOrEmpty(userId))
            {
                return Json(new { success = false, redirect = "/DangNhap/Index" });
            }

            var gioHang = await _context.Giohangs
                .FirstOrDefaultAsync(g => g.MaNguoiDung == userId && g.MaBienThe == maBienThe);

            if (gioHang == null)
            {
                return Json(new { success = false, message = "Không tìm thấy sản phẩm trong giỏ hàng" });
            }

            _context.Giohangs.Remove(gioHang);
            await _context.SaveChangesAsync();

            return Json(new { success = true, message = "Xóa sản phẩm thành công" });
        }

        // GET: GioHang/GetCartCount
        [HttpGet]
        public async Task<IActionResult> GetCartCount()
        {
            var userId = HttpContext.Session.GetString("UserId");
            
            if (string.IsNullOrEmpty(userId))
            {
                return Json(new { count = 0 });
            }

            var count = await _context.Giohangs
                .Where(g => g.MaNguoiDung == userId)
                .SumAsync(g => g.SoLuong);

            return Json(new { count = count });
        }

        // POST: GioHang/AddToCart
        [HttpPost]
        public async Task<IActionResult> AddToCart(string maBienThe, int soLuong = 1)
        {
            var userId = HttpContext.Session.GetString("UserId");
            if (string.IsNullOrEmpty(userId))
            {
                return Json(new
                {
                    success = false,
                    redirect = "/DangNhap/Index"
                });
            }

            if (soLuong <= 0)
            {
                return Json(new { success = false, message = "Số lượng phải lớn hơn 0" });
            }

            // Kiểm tra biến thể sản phẩm có tồn tại không
            var bienThe = await _context.Bienthesanphams
                .FirstOrDefaultAsync(bt => bt.MaBienThe == maBienThe);

            if (bienThe == null)
            {
                return Json(new { success = false, message = "Không tìm thấy sản phẩm" });
            }

            // Kiểm tra số lượng tồn kho
            if (soLuong > bienThe.SoLuongTon)
            {
                return Json(new { success = false, message = $"Số lượng vượt quá tồn kho (Tồn kho: {bienThe.SoLuongTon})" });
            }

            // Kiểm tra sản phẩm đã có trong giỏ hàng chưa
            var gioHang = await _context.Giohangs
                .FirstOrDefaultAsync(g => g.MaNguoiDung == userId && g.MaBienThe == maBienThe);

            if (gioHang != null)
            {
                // Nếu đã có, cập nhật số lượng
                var soLuongMoi = gioHang.SoLuong + soLuong;
                if (soLuongMoi > bienThe.SoLuongTon)
                {
                    return Json(new { success = false, message = $"Tổng số lượng vượt quá tồn kho (Tồn kho: {bienThe.SoLuongTon}, Đã có trong giỏ: {gioHang.SoLuong})" });
                }
                gioHang.SoLuong = soLuongMoi;
            }
            else
            {
                // Nếu chưa có, thêm mới
                gioHang = new Giohang
                {
                    MaNguoiDung = userId,
                    MaBienThe = maBienThe,
                    SoLuong = soLuong,
                    NgayThem = DateTime.Now
                };
                _context.Giohangs.Add(gioHang);
            }

            await _context.SaveChangesAsync();

            // Lấy số lượng sản phẩm trong giỏ hàng sau khi thêm
            var cartCount = await _context.Giohangs
                .Where(g => g.MaNguoiDung == userId)
                .SumAsync(g => g.SoLuong);

            return Json(new 
            { 
                success = true, 
                message = "Đã thêm sản phẩm vào giỏ hàng thành công!",
                cartCount = cartCount
            });
        }
    }
}

