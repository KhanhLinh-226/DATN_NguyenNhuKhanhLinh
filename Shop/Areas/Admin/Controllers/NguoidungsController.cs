using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Shop.Models;

namespace Shop.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class NguoidungsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public NguoidungsController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index(string searchString, int page = 1)
        {
            int pageSize = 10;
            var nguoidungs = _context.Nguoidungs.AsQueryable();

            if (!string.IsNullOrEmpty(searchString))
            {
                nguoidungs = nguoidungs.Where(n =>
                    n.HoTen.Contains(searchString) ||
                    n.Email.Contains(searchString) ||
                    n.SoDienThoai.Contains(searchString));
            }

            int totalItems = await nguoidungs.CountAsync();
            var data = await nguoidungs
                .OrderBy(n => n.MaNguoiDung)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = (int)Math.Ceiling((double)totalItems / pageSize);
            ViewBag.SearchString = searchString;

            return View(data);
        }

        // ✅ Details: Ẩn mật khẩu thật ở tầng server trước khi gửi xuống View
        public async Task<IActionResult> Details(string id)
        {
            if (id == null) return NotFound();

            var nguoidung = await _context.Nguoidungs.FirstOrDefaultAsync(m => m.MaNguoiDung == id);
            if (nguoidung == null) return NotFound();

            // Xóa mật khẩu thật khỏi object — View sẽ hiển thị thông báo thay thế
            if (nguoidung.VaiTro == "KhachHang")
            {
                nguoidung.MatKhau = null;
            }

            return View(nguoidung);
        }

        public IActionResult Create()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            [Bind("HoTen,Email,MatKhau,SoDienThoai,DiaChi,VaiTro")] Nguoidung nguoidung)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    nguoidung.MaNguoiDung = null;
                    if (string.IsNullOrWhiteSpace(nguoidung.VaiTro))
                        nguoidung.VaiTro = null;

                    FormattableString sql = $@"
                        INSERT INTO NGUOIDUNG (HoTen, Email, MatKhau, SoDienThoai, DiaChi, VaiTro)
                        VALUES ({nguoidung.HoTen}, {nguoidung.Email}, {nguoidung.MatKhau},
                                {nguoidung.SoDienThoai ?? (string)null},
                                {nguoidung.DiaChi ?? (string)null},
                                {nguoidung.VaiTro ?? (string)null})";

                    await _context.Database.ExecuteSqlInterpolatedAsync(sql);

                    var newNguoidung = await _context.Nguoidungs
                        .FirstOrDefaultAsync(n => n.Email == nguoidung.Email);

                    if (newNguoidung == null)
                    {
                        ModelState.AddModelError("", "Không thể tạo người dùng. Vui lòng thử lại.");
                        return View(nguoidung);
                    }

                    return RedirectToAction(nameof(Index));
                }
                catch (Exception ex)
                {
                    if (ex.Message.Contains("UNIQUE") || ex.Message.Contains("duplicate"))
                        ModelState.AddModelError("Email", "Email này đã được sử dụng.");
                    else
                        ModelState.AddModelError("", $"Lỗi: {ex.Message}");

                    return View(nguoidung);
                }
            }
            return View(nguoidung);
        }

        // ✅ Edit GET: Ẩn mật khẩu thật trước khi hiển thị form
        public async Task<IActionResult> Edit(string id)
        {
            if (id == null) return NotFound();

            var nguoidung = await _context.Nguoidungs.FindAsync(id);
            if (nguoidung == null) return NotFound();

            // Xóa mật khẩu thật — View sẽ hiển thị ô bị khóa thay thế
            if (nguoidung.VaiTro == "KhachHang")
            {
                nguoidung.MatKhau = null;
            }

            return View(nguoidung);
        }

        // ✅ Edit POST: Không cho phép cập nhật mật khẩu của KhachHang dù bị bypass từ ngoài
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            string id,
            [Bind("HoTen,Email,MatKhau,SoDienThoai,DiaChi,VaiTro")] Nguoidung formData)
        {
            var nguoidung = await _context.Nguoidungs.FindAsync(id);
            if (nguoidung == null) return NotFound();

            if (ModelState.IsValid)
            {
                nguoidung.HoTen = formData.HoTen;
                nguoidung.Email = formData.Email;
                nguoidung.SoDienThoai = formData.SoDienThoai;
                nguoidung.DiaChi = formData.DiaChi;
                nguoidung.VaiTro = formData.VaiTro;

                // ✅ Chỉ cập nhật mật khẩu nếu KHÔNG phải KhachHang
                // Ngăn bypass từ bên ngoài (dù ai đó giả mạo request)
                if (nguoidung.VaiTro != "KhachHang" && !string.IsNullOrWhiteSpace(formData.MatKhau))
                {
                    nguoidung.MatKhau = formData.MatKhau;
                }
                // Nếu là KhachHang → MatKhau giữ nguyên trong DB, không thay đổi

                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }

            return View(nguoidung);
        }

        public async Task<IActionResult> Delete(string id)
        {
            if (id == null) return NotFound();
            var nguoidung = await _context.Nguoidungs.FirstOrDefaultAsync(m => m.MaNguoiDung == id);
            if (nguoidung == null) return NotFound();
            return View(nguoidung);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(string id)
        {
            if (string.IsNullOrWhiteSpace(id)) return NotFound();

            var nguoidung = await _context.Nguoidungs.AsNoTracking().FirstOrDefaultAsync(x => x.MaNguoiDung == id);
            if (nguoidung == null) return NotFound();

            // Nếu user đã phát sinh đơn hàng thì không nên xóa để đảm bảo tính toàn vẹn dữ liệu báo cáo/lịch sử.
            var hasOrders = await _context.Donhangs.AnyAsync(d => d.MaNguoiDung == id);
            if (hasOrders)
            {
                ModelState.AddModelError(string.Empty, "Không thể xóa người dùng vì đã phát sinh đơn hàng. Bạn có thể khóa tài khoản/đổi trạng thái thay vì xóa.");
                return View("Delete", nguoidung);
            }

            try
            {
                // Xóa các bản ghi phụ thuộc để tránh lỗi FK (GIOHANG, TINNHAN).
                await _context.Giohangs.Where(g => g.MaNguoiDung == id).ExecuteDeleteAsync();
                await _context.Tinnhans.Where(t => t.MaNguoiDung == id).ExecuteDeleteAsync();

                var entity = new Nguoidung { MaNguoiDung = id };
                _context.Nguoidungs.Attach(entity);
                _context.Nguoidungs.Remove(entity);
                await _context.SaveChangesAsync();

                return RedirectToAction(nameof(Index));
            }
            catch (DbUpdateException ex) when (ex.InnerException is SqlException)
            {
                // Trường hợp còn FK khác (vd: quan hệ mới phát sinh) thì trả về view với thông báo thay vì văng exception.
                ModelState.AddModelError(string.Empty, "Không thể xóa người dùng vì còn dữ liệu liên quan (giỏ hàng/đơn hàng/tin nhắn...). Vui lòng kiểm tra và thử lại.");
                return View("Delete", nguoidung);
            }
        }
    }
}
