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
    public class QLBienthesanphamController : Controller
    {
        private readonly ApplicationDbContext _context;

        public QLBienthesanphamController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: Admin/QLBienthesanpham
        public async Task<IActionResult> Index(int page = 1)
        {
            const int pageSize = 20;

            var query = _context.Bienthesanphams
                .Include(b => b.MaSpNavigation)
                .OrderBy(b => b.MaBienThe);

            int totalItems = await query.CountAsync();

            var items = await query
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = (int)Math.Ceiling(totalItems / (double)pageSize);

            return View(items);
            var applicationDbContext = _context.Bienthesanphams.Include(b => b.MaSpNavigation);
            return View(await applicationDbContext.ToListAsync());
        }

        // GET: Admin/QLBienthesanpham/Details/5
        public async Task<IActionResult> Details(string id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var bienthesanpham = await _context.Bienthesanphams
                .Include(b => b.MaSpNavigation)
                .FirstOrDefaultAsync(m => m.MaBienThe == id);
            if (bienthesanpham == null)
            {
                return NotFound();
            }

            return View(bienthesanpham);
        }

        // GET: Admin/QLBienthesanpham/Create
        public IActionResult Create()
        {
            ViewData["MaSp"] = new SelectList(
                _context.Sanphams
                        .OrderBy(s => s.TenSp),
                "MaSp",     // value lưu DB
                "TenSp"     // text hiển thị
            );

            return View();
        }


        // POST: Admin/QLBienthesanpham/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        // GET: Admin/QLBienthesanpham/Create
        public IActionResult Create(string? maSp = null)
        {
            ViewData["MaSp"] = new SelectList(
                _context.Sanphams.OrderBy(s => s.TenSp),
                "MaSp", "TenSp", maSp
            );

            ViewBag.ExistingMaBienThe = _context.Bienthesanphams
                .OrderBy(b => b.MaBienThe)
                .Select(b => b.MaBienThe)
                .ToList();

            var suggestedId = "BT_" + Guid.NewGuid().ToString("N").Substring(0, 8).ToUpper();

            var model = new Bienthesanpham
            {
                MaSp = maSp ?? "",
                MaBienThe = suggestedId
            };

            return View(model);
        }


        // GET: Admin/QLBienthesanpham/Edit/5
        public async Task<IActionResult> Edit(string id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var bienthesanpham = await _context.Bienthesanphams.FindAsync(id);
            if (bienthesanpham == null)
            {
                return NotFound();
            }
            ViewData["MaSp"] = new SelectList(_context.Sanphams, "MaSp", "MaSp", bienthesanpham.MaSp);
            return View(bienthesanpham);
        }

        // POST: Admin/QLBienthesanpham/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(string id, [Bind("MaBienThe,MaSp,KichCo,MauSac,GiaBan,SoLuongTon")] Bienthesanpham bienthesanpham)
        {
            if (id != bienthesanpham.MaBienThe)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(bienthesanpham);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!BienthesanphamExists(bienthesanpham.MaBienThe))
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
            ViewData["MaSp"] = new SelectList(_context.Sanphams, "MaSp", "MaSp", bienthesanpham.MaSp);
            return View(bienthesanpham);
        }

        // GET: Admin/QLBienthesanpham/Delete/5
        public async Task<IActionResult> Delete(string id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var bienthesanpham = await _context.Bienthesanphams
                .Include(b => b.MaSpNavigation)
                .FirstOrDefaultAsync(m => m.MaBienThe == id);
            if (bienthesanpham == null)
            {
                return NotFound();
            }

            return View(bienthesanpham);
        }

        // POST: Admin/QLBienthesanpham/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(string id)
        {
            var bienthesanpham = await _context.Bienthesanphams.FindAsync(id);
            if (bienthesanpham != null)
            {
                _context.Bienthesanphams.Remove(bienthesanpham);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool BienthesanphamExists(string id)
        {
            return _context.Bienthesanphams.Any(e => e.MaBienThe == id);
        }
    }
}
