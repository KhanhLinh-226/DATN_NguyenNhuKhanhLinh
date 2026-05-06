using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Shop.Models;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace Shop.Controllers
{
    public class SanPhamController : Controller
    {
        private readonly ApplicationDbContext _context;

        public SanPhamController(ApplicationDbContext context)
        {
            _context = context;
        }

        private const int PageSize = 20;

        // ✅ ĐÃ SỬA: BỎ THAM SỐ THUONGHIEU
        public async Task<IActionResult> Index(string keyword, string danhmuc,
                                       string size, string color, string priceRange,
                                       string thuonghieu,
                                       int page = 1)

        {
            var query = _context.Sanphams
            .Include(s => s.MaThuongHieuNavigation)
            .Include(s => s.MaDanhMucNavigation)
            .Include(s => s.Bienthesanphams)
            .Include(s => s.Anhsanphams)
            .Where(s => s.Bienthesanphams.Any())   // THÊM DÒNG NÀY
            .AsQueryable();
            query = query.Where(s => s.Bienthesanphams.Any());
            // 1. LỌC THEO TỪ KHÓA (KEYWORD)
            if (!string.IsNullOrWhiteSpace(keyword))
            {
                query = query.Where(s =>
                    EF.Functions.Like(s.TenSp, $"{keyword}%"));
            }


            // 2. LỌC THEO DANH MỤC
            if (!string.IsNullOrWhiteSpace(danhmuc))
            {
                query = query.Where(s => s.MaDanhMuc == danhmuc);
            }

            // ✅ LỌC THƯƠNG HIỆU ĐÃ BỊ XÓA KHỎI ĐÂY

            // 3. LỌC THEO KÍCH CỠ (Lọc dựa trên Biến thể)
            if (!string.IsNullOrWhiteSpace(size))
            {
                query = query.Where(s => s.Bienthesanphams.Any(bt => bt.KichCo == size));
            }

            // 4. LỌC THEO MÀU SẮC (Lọc dựa trên Biến thể)
            if (!string.IsNullOrWhiteSpace(color))
            {
                query = query.Where(s => s.Bienthesanphams.Any(bt => bt.MauSac == color));
            }

            // 5. LỌC THEO GIÁ (Lọc dựa trên Giá bán của Biến thể)
            if (!string.IsNullOrWhiteSpace(priceRange))
            {
                var parts = priceRange.Split('-');
                if (parts.Length == 2 && decimal.TryParse(parts[0], out decimal min) && decimal.TryParse(parts[1], out decimal max))
                {
                    query = query.Where(s => s.Bienthesanphams.Any(bt => bt.GiaBan >= min && bt.GiaBan <= max));
                }
            }
            // Lọc theo tên thương hiệu
            // 3. LỌC THEO THƯƠNG HIỆU
            if (!string.IsNullOrWhiteSpace(thuonghieu))
            {
                query = query.Where(s => s.MaThuongHieu == thuonghieu);
            }


            // Đếm tổng số lượng (sau khi đã lọc)
            var totalItems = await query.CountAsync();

            // Thực hiện phân trang
            var listSanpham = await query
                .Skip((page - 1) * PageSize)
                .Take(PageSize)
                .ToListAsync();

            // Lấy danh sách cho Sidebar
            ViewBag.DanhmucList = await _context.Danhmucs.OrderBy(d => d.TenDanhMuc).ToListAsync();
            // ✅ BỎ: KHÔNG LẤY DANH SÁCH THƯƠNG HIỆU
            ViewBag.KichCoList = await _context.Bienthesanphams
                                                 .Select(bt => bt.KichCo)
                                                 .Distinct()
                                                 .OrderBy(k => k)
                                                 .ToListAsync();
            ViewBag.MauSacList = await _context.Bienthesanphams
                                                 .Select(bt => bt.MauSac)
                                                   .Where(m => m.ToLower() != "đỏ" && m.ToLower() != "Trắng")
                                                 .Distinct()
                                                 .OrderBy(m => m)
                                                 .ToListAsync();
            ViewBag.ThuongHieuList = await _context.Thuonghieus
                                      .OrderBy(t => t.TenThuongHieu)
                                      .ToListAsync();

            // Truyền dữ liệu phân trang và bộ lọc hiện tại sang View
            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = (int)Math.Ceiling(totalItems / (double)PageSize);
            ViewBag.TotalItems = totalItems;
            ViewBag.PageSize = PageSize;

            // Giữ lại trạng thái lọc hiện tại
            ViewBag.CurrentKeyword = keyword;
            ViewBag.CurrentDanhMuc = danhmuc;
            // ✅ BỎ: KHÔNG LƯU TRẠNG THÁI THƯƠNG HIỆU
            ViewBag.CurrentSize = size;
            ViewBag.CurrentColor = color;
            ViewBag.CurrentPriceRange = priceRange;
            ViewBag.CurrentThuongHieu = thuonghieu;

            return View(listSanpham);
        }
    }
}