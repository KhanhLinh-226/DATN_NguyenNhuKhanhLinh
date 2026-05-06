using Microsoft.AspNetCore.Mvc;
using Shop.Models;
using Microsoft.EntityFrameworkCore;
namespace Shop.Controllers
{
    public class ChiTietSanPhamUserController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ChiTietSanPhamUserController(ApplicationDbContext context)
        {
            _context = context;
        }

        // Truyền ID sản phẩm vào để lấy chi tiết
        [Route("ChiTietSanPhamUser/{id}")]
        public async Task<IActionResult> Index(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return RedirectToAction("Index", "SanPhamNguoiDung");
            }

            // Lấy thông tin sản phẩm tương tự như bên SanPhamController nhưng lọc theo ID
            var sanPham = await _context.Sanphams
                .Include(s => s.MaThuongHieuNavigation)
                .Include(s => s.MaDanhMucNavigation)
                .Include(s => s.Anhsanphams)         // Load danh sách ảnh
                .Include(s => s.Bienthesanphams)     // Load danh sách biến thể (Size, màu, giá)
                .FirstOrDefaultAsync(s => s.MaSp == id);

            if (sanPham == null)
            {
                return NotFound();
            }

            // Có thể lấy thêm các sản phẩm liên quan cùng danh mục để hiển thị thêm
            ViewBag.SanPhanLienQuan = await _context.Sanphams
                .Include(s => s.Anhsanphams)
                .Include(s => s.Bienthesanphams)
                .Where(s => s.MaDanhMuc == sanPham.MaDanhMuc && s.MaSp != id)
                .Take(4)
                .ToListAsync();

            ViewBag.DanhMucList = await _context.Danhmucs
                .OrderBy(d => d.TenDanhMuc)
                .ToListAsync();

            return View(sanPham);
        }
    }
}
