using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Shop.Models;
using Shop.Services;
using System.Text.Json;

namespace Shop.Controllers
{
    public class DatHangController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly VNPayService _vnPayService;

        public DatHangController(ApplicationDbContext context, VNPayService vnPayService)
        {
            _context = context;
            _vnPayService = vnPayService;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var userId = HttpContext.Session.GetString("UserId");
            if (string.IsNullOrEmpty(userId))
                return RedirectToAction("Index", "DangNhap");

            var nguoiDung = await _context.Nguoidungs
                .FirstOrDefaultAsync(u => u.MaNguoiDung == userId);
            if (nguoiDung == null)
                return RedirectToAction("Index", "DangNhap");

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

            if (!cartItems.Any())
            {
                TempData["ErrorMessage"] = "Giỏ hàng của bạn đang trống.";
                return RedirectToAction("Index", "TrangChuNguoiDung");
            }

            var viewModel = new DatHangViewModel
            {
                HoTen = nguoiDung.HoTen,
                SoDienThoai = nguoiDung.SoDienThoai,
                Email = nguoiDung.Email,
                DiaChi = nguoiDung.DiaChi,
                PhuongThucThanhToan = "Thanh toán khi giao hàng",
                DiaChiGiaoHang = nguoiDung.DiaChi,
                TongTien = cartItems.Sum(c => c.ThanhTien ?? 0),
                SanPhams = cartItems
            };

            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(string phuongThucThanhToan, string diaChiGiaoHang)
        {
            var userId = HttpContext.Session.GetString("UserId");
            if (string.IsNullOrEmpty(userId))
                return RedirectToAction("Index", "DangNhap");

            var cartItems = await _context.Giohangs
                .Where(g => g.MaNguoiDung == userId)
                .Include(g => g.MaBienTheNavigation)
                    .ThenInclude(bt => bt.MaSpNavigation)
                .ToListAsync();

            if (!cartItems.Any())
            {
                TempData["ErrorMessage"] = "Giỏ hàng của bạn đang trống.";
                return RedirectToAction("Index", "TrangChuNguoiDung");
            }

            // Kiểm tra tồn kho
            foreach (var item in cartItems)
            {
                if (item.MaBienTheNavigation.SoLuongTon < item.SoLuong)
                {
                    TempData["ErrorMessage"] =
                        $"Sản phẩm {item.MaBienTheNavigation.MaSpNavigation.TenSp} " +
                        $"không đủ số lượng (còn {item.MaBienTheNavigation.SoLuongTon}).";
                    return RedirectToAction("Index");
                }
            }

            var totalPrice = cartItems.Sum(g => (g.MaBienTheNavigation.GiaBan ?? 0) * g.SoLuong);
            var phuongThucTT = phuongThucThanhToan ?? "Thanh toán khi giao hàng";
            var diaChiGH = diaChiGiaoHang ?? string.Empty;

            // ── VNPay: lưu thông tin tạm vào Session, chưa tạo đơn hàng ──
            if (phuongThucTT == "VNPay")
            {
                // Tạo mã tạm để làm TxnRef
                var maTam = "VNP" + DateTime.Now.ToString("yyyyMMddHHmmss") + userId;

                // Lưu thông tin đặt hàng vào Session
                var pendingOrder = new
                {
                    UserId = userId,
                    DiaChiGiaoHang = diaChiGH,
                    PhuongThucTT = phuongThucTT,
                    TotalPrice = totalPrice,
                    MaTam = maTam
                };
                HttpContext.Session.SetString("PendingOrder",
                    JsonSerializer.Serialize(pendingOrder));

                var payUrl = _vnPayService.TaoUrlThanhToan(
                    maTam,
                    totalPrice,
                    $"Thanh toan don hang {maTam}");

                return Redirect(payUrl);
            }

            // ── COD: tạo đơn hàng ngay ────────────────────────────────────
            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                var maDonHang = await TaoDonHangAsync(
                    userId, diaChiGH, phuongThucTT, totalPrice, cartItems);

                await transaction.CommitAsync();

                TempData["SuccessMessage"] = $"Đặt hàng thành công! Mã đơn hàng: {maDonHang}";
                return RedirectToAction("Index", "TrangChuNguoiDung");
            }
            catch
            {
                await transaction.RollbackAsync();
                TempData["ErrorMessage"] = "Có lỗi xảy ra khi đặt hàng. Vui lòng thử lại.";
                return RedirectToAction("Index");
            }
        }

        // ── Callback từ VNPay ─────────────────────────────────────────────
        [HttpGet]
        public async Task<IActionResult> VNPayKetQua()
        {
            var query = HttpContext.Request.Query;
            var isValid = _vnPayService.XacThucKetQua(query);
            var responseCode = query["vnp_ResponseCode"].ToString();
            var transactionStatus = query["vnp_TransactionStatus"].ToString();
            var maTam = query["vnp_TxnRef"].ToString();
            var amountText = query["vnp_Amount"].ToString();

            if (!isValid || responseCode != "00" || transactionStatus != "00")
            {
                HttpContext.Session.Remove("PendingOrder");
                TempData["ErrorMessage"] = "Thanh toán VNPay thất bại hoặc bị hủy.";
                return RedirectToAction("Index", "TrangChuNguoiDung");
            }

            // Lấy thông tin đặt hàng từ Session
            var pendingJson = HttpContext.Session.GetString("PendingOrder");
            if (string.IsNullOrEmpty(pendingJson))
            {
                TempData["ErrorMessage"] = "Phiên đặt hàng đã hết hạn. Vui lòng thử lại.";
                return RedirectToAction("Index");
            }

            var pending = JsonSerializer.Deserialize<JsonElement>(pendingJson);
            var userId = pending.GetProperty("UserId").GetString()!;
            var diaChiGH = pending.GetProperty("DiaChiGiaoHang").GetString()!;
            var phuongThucTT = pending.GetProperty("PhuongThucTT").GetString()!;
            var totalPrice = pending.GetProperty("TotalPrice").GetDecimal();
            var pendingMaTam = pending.GetProperty("MaTam").GetString() ?? string.Empty;

            var expectedAmount = (long)(totalPrice * 100);
            var isAmountValid = long.TryParse(amountText, out var paidAmount) && paidAmount == expectedAmount;
            var isTxnRefValid = maTam == pendingMaTam;

            if (!isAmountValid || !isTxnRefValid)
            {
                HttpContext.Session.Remove("PendingOrder");
                TempData["ErrorMessage"] = "Thông tin thanh toán không khớp đơn hàng.";
                return RedirectToAction("Index", "TrangChuNguoiDung");
            }

            // Lấy lại giỏ hàng
            var cartItems = await _context.Giohangs
                .Where(g => g.MaNguoiDung == userId)
                .Include(g => g.MaBienTheNavigation)
                    .ThenInclude(bt => bt.MaSpNavigation)
                .ToListAsync();

            if (!cartItems.Any())
            {
                TempData["ErrorMessage"] = "Giỏ hàng trống hoặc đơn hàng đã được xử lý.";
                return RedirectToAction("Index", "TrangChuNguoiDung");
            }

            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                var maDonHang = await TaoDonHangAsync(
                    userId, diaChiGH, phuongThucTT, totalPrice, cartItems,
                    trangThai: "Đã thanh toán");

                HttpContext.Session.Remove("PendingOrder");
                await transaction.CommitAsync();

                TempData["SuccessMessage"] =
                    $"Thanh toán VNPay thành công! Mã đơn hàng: {maDonHang}";
                return RedirectToAction("Index", "TrangChuNguoiDung");
            }
            catch
            {
                await transaction.RollbackAsync();
                TempData["ErrorMessage"] = "Thanh toán thành công nhưng lỗi khi tạo đơn hàng. " +
                                           "Vui lòng liên hệ hỗ trợ.";
                return RedirectToAction("Index", "TrangChuNguoiDung");
            }
        }

        // ── Helper tạo đơn hàng ───────────────────────────────────────────
        private async Task<string> TaoDonHangAsync(
            string userId,
            string diaChiGiaoHang,
            string phuongThucThanhToan,
            decimal totalPrice,
            List<Giohang> cartItems,
            string trangThai = "Chờ xác nhận")
        {
            var ngayDatHang = DateTime.Now;

            FormattableString sql = $@"
                INSERT INTO DONHANG
                    (MaDonHang, MaNguoiDung, NgayDatHang, TongTien,
                     TrangThai, PhuongThucThanhToan, DiaChiGiaoHang)
                VALUES
                    ('TEMP', {userId}, {ngayDatHang}, {totalPrice},
                     {trangThai}, {phuongThucThanhToan}, {diaChiGiaoHang})";

            await _context.Database.ExecuteSqlInterpolatedAsync(sql);

            var donHang = await _context.Donhangs
                .Where(d => d.MaNguoiDung == userId &&
                            d.TongTien == totalPrice &&
                            d.TrangThai == trangThai)
                .OrderByDescending(d => d.NgayDatHang)
                .FirstOrDefaultAsync();

            if (donHang == null)
                throw new Exception("Không tìm thấy đơn hàng vừa tạo.");

            foreach (var item in cartItems)
            {
                _context.Chitietdonhangs.Add(new Chitietdonhang
                {
                    MaDonHang = donHang.MaDonHang,
                    MaBienThe = item.MaBienThe,
                    SoLuong = item.SoLuong,
                    GiaTaiThoiDiemMua = item.MaBienTheNavigation.GiaBan ?? 0
                });

                item.MaBienTheNavigation.SoLuongTon -= item.SoLuong;
            }

            _context.Giohangs.RemoveRange(cartItems);
            await _context.SaveChangesAsync();

            return donHang.MaDonHang;
        }
    }
}