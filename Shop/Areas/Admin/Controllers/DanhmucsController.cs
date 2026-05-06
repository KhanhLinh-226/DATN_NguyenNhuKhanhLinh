using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Shop.Models;

namespace Shop.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class DanhmucsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public DanhmucsController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var danhMucs = await _context.Danhmucs
                .OrderBy(d => d.TenDanhMuc)
                .ToListAsync();

            return View(danhMucs);
        }

        public IActionResult Create()
        {
            return View(new Danhmuc());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("TenDanhMuc")] Danhmuc model)
        {
            model.TenDanhMuc = (model.TenDanhMuc ?? string.Empty).Trim();

            if (string.IsNullOrWhiteSpace(model.TenDanhMuc))
            {
                ModelState.AddModelError(nameof(Danhmuc.TenDanhMuc), "Tên danh mục không được để trống.");
            }
            else if (model.TenDanhMuc.Length > 100)
            {
                ModelState.AddModelError(nameof(Danhmuc.TenDanhMuc), "Tên danh mục tối đa 100 ký tự.");
            }

            var tenDanhMucLower = model.TenDanhMuc.ToLower();
            var daTonTai = await _context.Danhmucs.AnyAsync(d => d.TenDanhMuc.ToLower() == tenDanhMucLower);
            if (daTonTai)
            {
                ModelState.AddModelError(nameof(Danhmuc.TenDanhMuc), "Tên danh mục đã tồn tại.");
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            model.MaDanhMuc = await SinhMaDanhMucMoiAsync();
            _context.Danhmucs.Add(model);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Thêm danh mục thành công.";
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Edit(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                return NotFound();
            }

            var danhMuc = await _context.Danhmucs.FindAsync(id);
            if (danhMuc == null)
            {
                return NotFound();
            }

            return View(danhMuc);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(string id, [Bind("MaDanhMuc,TenDanhMuc")] Danhmuc model)
        {
            if (!string.Equals(id, model.MaDanhMuc, StringComparison.OrdinalIgnoreCase))
            {
                return NotFound();
            }

            model.TenDanhMuc = (model.TenDanhMuc ?? string.Empty).Trim();

            if (string.IsNullOrWhiteSpace(model.TenDanhMuc))
            {
                ModelState.AddModelError(nameof(Danhmuc.TenDanhMuc), "Tên danh mục không được để trống.");
            }
            else if (model.TenDanhMuc.Length > 100)
            {
                ModelState.AddModelError(nameof(Danhmuc.TenDanhMuc), "Tên danh mục tối đa 100 ký tự.");
            }

            var tenDanhMucLower = model.TenDanhMuc.ToLower();
            var daTonTai = await _context.Danhmucs.AnyAsync(d =>
                d.MaDanhMuc != model.MaDanhMuc && d.TenDanhMuc.ToLower() == tenDanhMucLower);
            if (daTonTai)
            {
                ModelState.AddModelError(nameof(Danhmuc.TenDanhMuc), "Tên danh mục đã tồn tại.");
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            try
            {
                _context.Update(model);
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!await _context.Danhmucs.AnyAsync(d => d.MaDanhMuc == model.MaDanhMuc))
                {
                    return NotFound();
                }

                throw;
            }

            TempData["SuccessMessage"] = "Cập nhật danh mục thành công.";
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Delete(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                return NotFound();
            }

            var danhMuc = await _context.Danhmucs
                .FirstOrDefaultAsync(d => d.MaDanhMuc == id);

            if (danhMuc == null)
            {
                return NotFound();
            }

            return View(danhMuc);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(string id)
        {
            var danhMuc = await _context.Danhmucs.FindAsync(id);
            if (danhMuc == null)
            {
                return RedirectToAction(nameof(Index));
            }

            try
            {
                _context.Danhmucs.Remove(danhMuc);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Xóa danh mục thành công.";
            }
            catch (DbUpdateException)
            {
                TempData["ErrorMessage"] = "Không thể xóa danh mục vì đang được sử dụng bởi sản phẩm.";
            }

            return RedirectToAction(nameof(Index));
        }

        private async Task<string> SinhMaDanhMucMoiAsync()
        {
            var danhSachMa = await _context.Danhmucs
                .Select(d => d.MaDanhMuc)
                .ToListAsync();

            var soLonNhat = 0;
            foreach (var ma in danhSachMa)
            {
                if (!string.IsNullOrWhiteSpace(ma) && ma.StartsWith("DM", StringComparison.OrdinalIgnoreCase))
                {
                    var phanSo = ma.Length > 2 ? ma[2..] : string.Empty;
                    if (int.TryParse(phanSo, out var soHienTai) && soHienTai > soLonNhat)
                    {
                        soLonNhat = soHienTai;
                    }
                }
            }

            return $"DM{soLonNhat + 1:0000}";
        }
    }
}
