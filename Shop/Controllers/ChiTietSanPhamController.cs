using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Shop.Models;
using System.Linq;
using System.Threading.Tasks;

namespace Shop.Controllers
{
    public class ChiTietSanPhamController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ChiTietSanPhamController(ApplicationDbContext context)
        {
            _context = context;
        }

        // Truyền ID sản phẩm vào để lấy chi tiết
        [Route("ChiTietSanPham/{id}")]
        public async Task<IActionResult> Index(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return RedirectToAction("Index", "SanPham");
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

            return View(sanPham);
        }
    }
}