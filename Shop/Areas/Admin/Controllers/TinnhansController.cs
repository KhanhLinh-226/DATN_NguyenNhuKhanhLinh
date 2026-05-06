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
    public class TinnhansController : Controller
    {
        private readonly ApplicationDbContext _context;

        public TinnhansController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: Admin/Tinnhans
        public async Task<IActionResult> Index(string filter)
        {
            //var applicationDbContext = _context.Tinnhans.Include(t => t.MaNguoiDungNavigation);
            //return View(await applicationDbContext.ToListAsync());
            //BỘ LỌC:
            var query = _context.Tinnhans
            .Include(t => t.MaNguoiDungNavigation)
            .AsQueryable();

            if (filter == "chuadoc")
                query = query.Where(t => t.TrangThaiDoc != "Đã đọc");

            if (filter == "dadoc")
                query = query.Where(t => t.TrangThaiDoc == "Đã đọc");

            return View(await query
                .OrderByDescending(t => t.NgayGui)
                .ToListAsync());
        }

        // GET: Admin/Tinnhans/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();

            var tinNhan = await _context.Tinnhans
                .Include(t => t.MaNguoiDungNavigation)
                .FirstOrDefaultAsync(m => m.MaTinNhan == id);

            if (tinNhan == null) return NotFound();

            if (tinNhan.TrangThaiDoc != "Đã đọc")
            {
                tinNhan.TrangThaiDoc = "Đã đọc";
                await _context.SaveChangesAsync();
            }

            return View(tinNhan);
        }

        // GET: Admin/Tinnhans/Create
        public IActionResult Create()
        {
            ViewData["MaNguoiDung"] = new SelectList(_context.Nguoidungs, "MaNguoiDung", "MaNguoiDung");
            return View();
        }

        // POST: Admin/Tinnhans/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("MaTinNhan,MaNguoiDung,HoTenNguoiGui,EmailNguoiGui,TieuDe,NoiDung,NgayGui,TrangThaiDoc")] Tinnhan tinnhan)
        {
            if (ModelState.IsValid)
            {
                _context.Add(tinnhan);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            ViewData["MaNguoiDung"] = new SelectList(_context.Nguoidungs, "MaNguoiDung", "MaNguoiDung", tinnhan.MaNguoiDung);
            return View(tinnhan);
        }

        // GET: Admin/Tinnhans/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var tinnhan = await _context.Tinnhans.FindAsync(id);
            if (tinnhan == null)
            {
                return NotFound();
            }
            ViewData["MaNguoiDung"] = new SelectList(_context.Nguoidungs, "MaNguoiDung", "MaNguoiDung", tinnhan.MaNguoiDung);
            return View(tinnhan);
        }

        // POST: Admin/Tinnhans/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("MaTinNhan,MaNguoiDung,HoTenNguoiGui,EmailNguoiGui,TieuDe,NoiDung,NgayGui,TrangThaiDoc")] Tinnhan tinnhan)
        {
            if (id != tinnhan.MaTinNhan)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(tinnhan);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!TinnhanExists(tinnhan.MaTinNhan))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }
                return RedirectToAction(nameof(Index));
            }
            ViewData["MaNguoiDung"] = new SelectList(_context.Nguoidungs, "MaNguoiDung", "MaNguoiDung", tinnhan.MaNguoiDung);
            return View(tinnhan);
        }

        // GET: Admin/Tinnhans/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var tinnhan = await _context.Tinnhans
                .Include(t => t.MaNguoiDungNavigation)
                .FirstOrDefaultAsync(m => m.MaTinNhan == id);
            if (tinnhan == null)
            {
                return NotFound();
            }

            return View(tinnhan);
        }

        // POST: Admin/Tinnhans/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var tinnhan = await _context.Tinnhans.FindAsync(id);
            if (tinnhan != null)
            {
                _context.Tinnhans.Remove(tinnhan);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool TinnhanExists(int id)
        {
            return _context.Tinnhans.Any(e => e.MaTinNhan == id);
        }

        [HttpPost]
        public async Task<IActionResult> UpdateTrangThai(int id)
        {
            var tinNhan = await _context.Tinnhans.FindAsync(id);
            if (tinNhan == null)
                return NotFound();

            tinNhan.TrangThaiDoc = "Đã đọc";
            await _context.SaveChangesAsync();

            return Ok();
        }

    }
}
