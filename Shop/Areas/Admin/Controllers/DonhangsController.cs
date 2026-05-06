using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Shop.Models;

namespace Shop.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class DonhangsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public DonhangsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: Admin/Donhangs
        public async Task<IActionResult> Index(string? searchString, string? status = "all")
        {
            var query = _context.Donhangs.AsQueryable();

            if (!string.IsNullOrEmpty(searchString))
            {
                query = query.Where(n =>
                    n.MaDonHang.Contains(searchString) ||
                    n.MaNguoiDungNavigation.SoDienThoai.Contains(searchString) ||
                    n.MaNguoiDungNavigation.HoTen.Contains(searchString));
            }

            if (!string.IsNullOrWhiteSpace(status) && !status.Equals("all", StringComparison.OrdinalIgnoreCase))
            {
                var statusMapping = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                {
                    { "new",       "Chờ xác nhận" },
                    { "confirmed", "Đã xác nhận"  },
                    { "processing","Đang giao hàng"},
                    { "paid",      "Đã thanh toán" },
                    { "completed", "Hoàn thành"    },
                    { "cancelled", "Đã hủy"        }
                };

                if (statusMapping.TryGetValue(status, out var mappedStatus))
                {
                    query = query.Where(n => n.TrangThai == mappedStatus);
                }
            }

            ViewBag.Status = status ?? "all";

            return View(await query.ToListAsync());
        }

        // GET: Admin/Donhangs/Details/5
        public async Task<IActionResult> Details(string id)
        {
            if (id == null) return NotFound();

            var donhang = await _context.Donhangs
                .Include(d => d.MaNguoiDungNavigation)
                .Include(d => d.Chitietdonhangs)
                    .ThenInclude(ct => ct.MaBienTheNavigation)
                        .ThenInclude(bt => bt.MaSpNavigation)
                .FirstOrDefaultAsync(m => m.MaDonHang == id);

            if (donhang == null) return NotFound();

            return View(donhang);
        }

        // GET: Admin/Donhangs/Create
        public IActionResult Create()
        {
            ViewData["MaNguoiDung"] = new SelectList(_context.Nguoidungs, "MaNguoiDung", "MaNguoiDung");
            return View();
        }

        // POST: Admin/Donhangs/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("MaDonHang,MaNguoiDung,NgayDatHang,TongTien,TrangThai,PhuongThucThanhToan,DiaChiGiaoHang")] Donhang donhang)
        {
            if (ModelState.IsValid)
            {
                _context.Add(donhang);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            ViewData["MaNguoiDung"] = new SelectList(_context.Nguoidungs, "MaNguoiDung", "MaNguoiDung", donhang.MaNguoiDung);
            return View(donhang);
        }

        // GET: Admin/Donhangs/Edit/5
        public async Task<IActionResult> Edit(string id)
        {
            if (id == null) return NotFound();

            var donhang = await _context.Donhangs
                .Include(d => d.MaNguoiDungNavigation)
                .FirstOrDefaultAsync(d => d.MaDonHang == id);

            if (donhang == null) return NotFound();

            var trangThaiList = new[]
            {
                "Chờ xác nhận",
                "Đã xác nhận",
                "Đang giao hàng",
                "Đã thanh toán",
                "Hoàn thành",
                "Đã hủy"
            };

            // Dùng Value/Text để fix lỗi hiển thị trùng
            ViewData["TrangThai"] = new SelectList(
                trangThaiList.Select(t => new { Value = t, Text = t }),
                "Value",
                "Text",
                donhang.TrangThai
            );

            return View(donhang);
        }

        // POST: Admin/Donhangs/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(string id, string trangThai)
        {
            var donhang = await _context.Donhangs.FindAsync(id);
            if (donhang == null) return NotFound();

            donhang.TrangThai = trangThai;

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!DonhangExists(id))
                    return NotFound();
                else
                    throw;
            }

            return RedirectToAction(nameof(Index));
        }

        // GET: Admin/Donhangs/Delete/5
        public async Task<IActionResult> Delete(string id)
        {
            if (id == null) return NotFound();

            var donhang = await _context.Donhangs
                .Include(d => d.MaNguoiDungNavigation)
                .FirstOrDefaultAsync(m => m.MaDonHang == id);

            if (donhang == null) return NotFound();

            return View(donhang);
        }

        // POST: Admin/Donhangs/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(string id)
        {
            var donhang = await _context.Donhangs.FindAsync(id);
            if (donhang != null)
            {
                _context.Donhangs.Remove(donhang);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool DonhangExists(string id)
        {
            return _context.Donhangs.Any(e => e.MaDonHang == id);
        }
    }
}