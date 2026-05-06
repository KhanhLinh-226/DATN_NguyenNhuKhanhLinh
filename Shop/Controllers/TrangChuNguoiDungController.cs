using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Shop.Models;
using System.Security.Claims;

namespace Shop.Controllers
{
    [Authorize]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public class TrangChuNguoiDungController : Controller
    {
        private readonly ApplicationDbContext _context;

        public TrangChuNguoiDungController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            var nguoiDung = await _context.Nguoidungs
                .FirstOrDefaultAsync(u => u.MaNguoiDung == userId);

            if (nguoiDung == null)
                return RedirectToAction("Index", "DangNhap");

            var viewModel = new TrangChuNguoiDungViewModel
            {
                NguoiDung = nguoiDung
            };

            // Lấy tất cả đơn hàng của user
            var donHangs = await _context.Donhangs
                .Where(d => d.MaNguoiDung == userId)
                .OrderByDescending(d => d.NgayDatHang)
                .ToListAsync();

            // ✅ Chỉ tính đơn "Hoàn thành" — dùng Trim() phòng khoảng trắng thừa trong DB
            viewModel.TongDonHang = donHangs.Count;

            viewModel.TongChiTieu = donHangs
                // Cộng cả đơn "Đã thanh toán" và "Hoàn thành"
                .Where(d =>
                    d.TrangThai?.Trim() == "Đã thanh toán" ||
                    d.TrangThai?.Trim() == "Hoàn thành")
                .Sum(d => d.TongTien);

            viewModel.DonDangXuLy = donHangs
                .Count(d => d.TrangThai?.Trim() != "Hoàn thành"
                         && d.TrangThai?.Trim() != "Đã hủy");

            // ✅ Lịch sử: chỉ đơn "Hoàn thành"
            viewModel.DonHangGanDay = donHangs
                .Where(d => d.TrangThai?.Trim() == "Hoàn thành")
                .Select(d => new DonHangViewModel
                {
                    MaDonHang = d.MaDonHang,
                    NgayDatHang = d.NgayDatHang,
                    TongTien = d.TongTien,
                    TrangThai = d.TrangThai
                })
                .ToList();

            // Theo dõi: đơn chưa hoàn thành, chưa hủy
            var donHangTheoDoi = await _context.Donhangs
                .Include(d => d.Chitietdonhangs)
                    .ThenInclude(ct => ct.MaBienTheNavigation)
                        .ThenInclude(bt => bt.MaSpNavigation)
                .Where(d => d.MaNguoiDung == userId
                         && d.TrangThai != "Hoàn thành"
                         && d.TrangThai != "Đã hủy")
                .OrderByDescending(d => d.NgayDatHang)
                .Take(3)
                .ToListAsync();

            viewModel.DonHangTheoDoi = donHangTheoDoi.Select(d => new DonHangTheoDoiViewModel
            {
                MaDonHang = d.MaDonHang,
                TenSanPham = d.Chitietdonhangs.FirstOrDefault()
                                ?.MaBienTheNavigation?.MaSpNavigation?.TenSp ?? "Nhiều sản phẩm",
                TrangThai = d.TrangThai,
                Progress = TinhProgress(d.TrangThai ?? "")
            }).ToList();

            return View(viewModel);
        }

        [HttpGet]
        public async Task<IActionResult> DonHangCuaToi()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId))
                return RedirectToAction("Index", "DangNhap");

            var donHangs = await _context.Donhangs
                .Where(d => d.MaNguoiDung == userId)
                .OrderByDescending(d => d.NgayDatHang)
                .Select(d => new DonHangNguoiDungItemViewModel
                {
                    MaDonHang = d.MaDonHang,
                    NgayDatHang = d.NgayDatHang,
                    TongTien = d.TongTien,
                    TrangThai = d.TrangThai ?? string.Empty,
                    PhuongThucThanhToan = d.PhuongThucThanhToan ?? string.Empty
                })
                .ToListAsync();

            return View(new DonHangNguoiDungListViewModel
            {
                DonHangs = donHangs
            });
        }

        [HttpGet]
        public async Task<IActionResult> ChiTietDonHang(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
                return NotFound();

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId))
                return RedirectToAction("Index", "DangNhap");

            var donHang = await _context.Donhangs
                .Include(d => d.Chitietdonhangs)
                    .ThenInclude(ct => ct.MaBienTheNavigation)
                        .ThenInclude(bt => bt.MaSpNavigation)
                .FirstOrDefaultAsync(d => d.MaDonHang == id && d.MaNguoiDung == userId);

            if (donHang == null)
                return NotFound();

            var vm = new ChiTietDonHangNguoiDungViewModel
            {
                MaDonHang = donHang.MaDonHang,
                NgayDatHang = donHang.NgayDatHang,
                TrangThai = donHang.TrangThai ?? string.Empty,
                PhuongThucThanhToan = donHang.PhuongThucThanhToan ?? string.Empty,
                DiaChiGiaoHang = donHang.DiaChiGiaoHang ?? string.Empty,
                TongTien = donHang.TongTien,
                SanPhams = donHang.Chitietdonhangs.Select(ct => new ChiTietDonHangNguoiDungItemViewModel
                {
                    TenSanPham = ct.MaBienTheNavigation?.MaSpNavigation?.TenSp ?? "Sản phẩm",
                    MauSac = ct.MaBienTheNavigation?.MauSac ?? string.Empty,
                    KichCo = ct.MaBienTheNavigation?.KichCo ?? string.Empty,
                    SoLuong = ct.SoLuong,
                    GiaTaiThoiDiemMua = ct.GiaTaiThoiDiemMua
                }).ToList()
            };

            return View(vm);
        }

        private int TinhProgress(string trangThai) => trangThai switch
        {
            "Chờ xác nhận" => 25,
            "Đã xác nhận" => 50,
            "Đang giao hàng" => 75,
            "Hoàn thành" => 100,
            "Đã giao" => 100,
            "Đã hủy" => 0,
            _ => 0
        };
    }
}
