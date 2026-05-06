using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Shop.Models;

namespace Shop.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class QLSanPhamController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IDbContextFactory<ApplicationDbContext> _contextFactory;

        public QLSanPhamController(
            ApplicationDbContext context,
            IDbContextFactory<ApplicationDbContext> contextFactory)
        {
            _context = context;
            _contextFactory = contextFactory;
        }

        public async Task<IActionResult> Index(string searchString, int page = 1)
        {
            const int pageSize = 20;
            ViewData["CurrentFilter"] = searchString;

            var query = _context.Sanphams
                .Include(s => s.MaDanhMucNavigation)
                .Include(s => s.MaThuongHieuNavigation)
                .Include(s => s.Anhsanphams)
                .AsQueryable();

            if (!string.IsNullOrEmpty(searchString))
                query = query.Where(s => EF.Functions.Like(s.TenSp, $"{searchString}%"));

            int totalItems = await query.CountAsync();

            var data = await query
                .OrderByDescending(s => s.NgayTao)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = (int)Math.Ceiling(totalItems / (double)pageSize);

            return View(data);
        }

        public async Task<IActionResult> Details(string id)
        {
            if (id == null) return NotFound();

            var sanpham = await _context.Sanphams
                .Include(s => s.MaDanhMucNavigation)
                .Include(s => s.MaThuongHieuNavigation)
                .Include(s => s.Anhsanphams)
                .Include(s => s.Bienthesanphams)
                .FirstOrDefaultAsync(m => m.MaSp == id);

            if (sanpham == null) return NotFound();

            return View(sanpham);
        }

        public IActionResult Create()
        {
            ViewData["MaDanhMuc"] = new SelectList(_context.Danhmucs, "MaDanhMuc", "TenDanhMuc");
            ViewData["MaThuongHieu"] = new SelectList(_context.Thuonghieus, "MaThuongHieu", "TenThuongHieu");
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            [Bind("MaSp,TenSp,MoTa,MaThuongHieu,MaDanhMuc")] Sanpham sanpham,
            List<IFormFile> productImages)
        {
            ModelState.Remove("NgayTao");
            ModelState.Remove("MaSp");

            // Lưu ý: DB có trigger `TR_SANPHAM_Insert` có thể tự sinh/ghi đè MaSP.
            // Vì vậy MaSp người dùng nhập/ứng dụng tạo chỉ nên xem là "tạm" để insert,
            // sau đó cần lấy lại MaSP thực tế từ DB trước khi lưu ảnh/redirect.
            if (string.IsNullOrWhiteSpace(sanpham.MaSp))
                sanpham.MaSp = "SP_" + Guid.NewGuid().ToString("N")[..17];

            if (ModelState.IsValid)
            {
                try
                {
                    sanpham.NgayTao = DateOnly.FromDateTime(DateTime.Now);

                    // ① Insert SANPHAM bằng context chính
                    _context.Sanphams.Add(sanpham);
                    await _context.SaveChangesAsync();

                    // ①b Lấy lại MaSP thực tế (phòng trường hợp trigger đổi MaSP)
                    // Nếu MaSP trong DB không tồn tại đúng như sanpham.MaSp, ta query lại record vừa insert.
                    var persistedMaSp = await _context.Sanphams
                        .Where(s =>
                            s.TenSp == sanpham.TenSp &&
                            s.MaDanhMuc == sanpham.MaDanhMuc &&
                            s.MaThuongHieu == sanpham.MaThuongHieu &&
                            s.NgayTao == sanpham.NgayTao)
                        .OrderByDescending(s => s.MaSp)
                        .Select(s => s.MaSp)
                        .FirstOrDefaultAsync();

                    if (!string.IsNullOrWhiteSpace(persistedMaSp))
                        sanpham.MaSp = persistedMaSp;

                    // ② Upload ảnh
                    if (productImages != null && productImages.Count > 0)
                    {
                        var uploadFolder = Path.Combine(
    Directory.GetCurrentDirectory(), "wwwroot", "Images", "sanpham");

                        if (!Directory.Exists(uploadFolder))
                            Directory.CreateDirectory(uploadFolder);

                        // Tạo context mới hoàn toàn — không liên quan đến _context cũ
                        await using var freshContext = await _contextFactory.CreateDbContextAsync();

                        // Đảm bảo mã SP tồn tại trong DB theo đúng mã sẽ gắn FK
                        var productExists = await freshContext.Sanphams.AnyAsync(sp => sp.MaSp == sanpham.MaSp);
                        if (!productExists)
                            throw new Exception($"Mã sản phẩm '{sanpham.MaSp}' không tồn tại trong SANPHAM nên không thể lưu ảnh.");

                        foreach (var file in productImages)
                        {
                            if (file.Length == 0) continue;

                            var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
                            var fileName = $"{sanpham.MaSp}_{Guid.NewGuid():N}{ext}";
                            var filePath = Path.Combine(uploadFolder, fileName);

                            using (var stream = new FileStream(filePath, FileMode.Create))
                                await file.CopyToAsync(stream);

                            freshContext.Anhsanphams.Add(new Anhsanpham
                            {
                                MaSp = sanpham.MaSp,
                                DuongDanAnh = fileName
                            });
                        }

                        await freshContext.SaveChangesAsync();
                    }

                    TempData["SuccessMessage"] = "Sản phẩm đã được thêm thành công! Hãy thêm biến thể cho sản phẩm.";
                    return RedirectToAction(nameof(Edit), new { id = sanpham.MaSp });
                }
                catch (Exception ex)
                {
                    var innerMsg = ex.InnerException?.Message ?? ex.Message;
                    TempData["ErrorMessage"] = "Lỗi khi thêm sản phẩm: " + innerMsg;
                    ViewData["MaDanhMuc"] = new SelectList(_context.Danhmucs, "MaDanhMuc", "TenDanhMuc", sanpham.MaDanhMuc);
                    ViewData["MaThuongHieu"] = new SelectList(_context.Thuonghieus, "MaThuongHieu", "TenThuongHieu", sanpham.MaThuongHieu);
                    return View(sanpham);
                }
            }

            TempData["ErrorMessage"] = "Vui lòng kiểm tra lại thông tin nhập.";
            ViewData["MaDanhMuc"] = new SelectList(_context.Danhmucs, "MaDanhMuc", "TenDanhMuc", sanpham.MaDanhMuc);
            ViewData["MaThuongHieu"] = new SelectList(_context.Thuonghieus, "MaThuongHieu", "TenThuongHieu", sanpham.MaThuongHieu);
            return View(sanpham);
        }

        public async Task<IActionResult> Edit(string id)
        {
            if (id == null) return NotFound();

            var sanpham = await _context.Sanphams
                .Include(s => s.Anhsanphams)
                .Include(s => s.Bienthesanphams)
                .FirstOrDefaultAsync(m => m.MaSp == id);

            if (sanpham == null) return NotFound();

            ViewData["MaDanhMuc"] = new SelectList(_context.Danhmucs, "MaDanhMuc", "TenDanhMuc", sanpham.MaDanhMuc);
            ViewData["MaThuongHieu"] = new SelectList(_context.Thuonghieus, "MaThuongHieu", "TenThuongHieu", sanpham.MaThuongHieu);

            return View(sanpham);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(string id,
            [Bind("MaSp,TenSp,MoTa,MaThuongHieu,MaDanhMuc,NgayTao")] Sanpham sanpham)
        {
            if (id != sanpham.MaSp) return NotFound();

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(sanpham);
                    await _context.SaveChangesAsync();
                    TempData["SuccessMessage"] = "Cập nhật sản phẩm thành công!";
                    return RedirectToAction(nameof(Index));
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!SanphamExists(sanpham.MaSp)) return NotFound();
                    throw;
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", "Có lỗi xảy ra khi lưu: " + ex.Message);
                }
            }

            var modelWithError = await _context.Sanphams
                .Include(s => s.Anhsanphams)
                .Include(s => s.Bienthesanphams)
                .FirstOrDefaultAsync(m => m.MaSp == id);

            ViewData["MaDanhMuc"] = new SelectList(_context.Danhmucs, "MaDanhMuc", "TenDanhMuc", sanpham.MaDanhMuc);
            ViewData["MaThuongHieu"] = new SelectList(_context.Thuonghieus, "MaThuongHieu", "TenThuongHieu", sanpham.MaThuongHieu);

            return View(modelWithError);
        }

        public async Task<IActionResult> Delete(string id)
        {
            if (id == null) return NotFound();

            var sanpham = await _context.Sanphams
                .Include(s => s.MaDanhMucNavigation)
                .Include(s => s.MaThuongHieuNavigation)
                .FirstOrDefaultAsync(m => m.MaSp == id);

            if (sanpham == null) return NotFound();

            return View(sanpham);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                TempData["ErrorMessage"] = "Mã sản phẩm không hợp lệ.";
                return RedirectToAction(nameof(Index));
            }

            var sanpham = await _context.Sanphams
                .Include(s => s.Anhsanphams)
                .Include(s => s.Bienthesanphams)
                .FirstOrDefaultAsync(s => s.MaSp == id);

            if (sanpham == null)
            {
                TempData["ErrorMessage"] = "Không tìm thấy sản phẩm cần xóa.";
                return RedirectToAction(nameof(Index));
            }

            var maBienThes = sanpham.Bienthesanphams.Select(bt => bt.MaBienThe).ToList();

            // Không cho xóa sản phẩm đã từng phát sinh chi tiết đơn hàng để giữ lịch sử giao dịch.
            var hasOrderDetails = maBienThes.Any() &&
                await _context.Chitietdonhangs.AnyAsync(ct => maBienThes.Contains(ct.MaBienThe));
            if (hasOrderDetails)
            {
                TempData["ErrorMessage"] = "Không thể xóa sản phẩm vì đã phát sinh đơn hàng. Bạn hãy chuyển trạng thái ngừng kinh doanh thay vì xóa.";
                return RedirectToAction(nameof(Index));
            }

            await using var tx = await _context.Database.BeginTransactionAsync();
            try
            {
                // 1) Xóa giỏ hàng tham chiếu tới biến thể của sản phẩm
                if (maBienThes.Any())
                {
                    var gioHangs = await _context.Giohangs
                        .Where(g => maBienThes.Contains(g.MaBienThe))
                        .ToListAsync();
                    if (gioHangs.Any())
                        _context.Giohangs.RemoveRange(gioHangs);
                }

                // 2) Xóa ảnh trong DB trước
                var anhSanPhams = await _context.Anhsanphams
                    .Where(a => a.MaSp == id)
                    .ToListAsync();
                if (anhSanPhams.Any())
                    _context.Anhsanphams.RemoveRange(anhSanPhams);

                // 3) Xóa biến thể
                var bienThes = await _context.Bienthesanphams
                    .Where(bt => bt.MaSp == id)
                    .ToListAsync();
                if (bienThes.Any())
                    _context.Bienthesanphams.RemoveRange(bienThes);

                // 4) Xóa sản phẩm
                _context.Sanphams.Remove(sanpham);
                await _context.SaveChangesAsync();
                await tx.CommitAsync();

                // 5) Dọn file ảnh vật lý sau khi DB commit thành công
                var uploadFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "Images", "sanpham");
                foreach (var anh in anhSanPhams)
                {
                    if (string.IsNullOrWhiteSpace(anh.DuongDanAnh))
                        continue;

                    var filePath = Path.Combine(uploadFolder, anh.DuongDanAnh.Trim());
                    if (System.IO.File.Exists(filePath))
                        System.IO.File.Delete(filePath);
                }

                TempData["SuccessMessage"] = $"Đã xóa sản phẩm {id} thành công.";
            }
            catch (Exception ex)
            {
                await tx.RollbackAsync();
                TempData["ErrorMessage"] = "Lỗi khi xóa sản phẩm: " + (ex.InnerException?.Message ?? ex.Message);
            }

            return RedirectToAction(nameof(Index));
        }

        private bool SanphamExists(string id)
        {
            return _context.Sanphams.Any(e => e.MaSp == id);
        }
    }
}
