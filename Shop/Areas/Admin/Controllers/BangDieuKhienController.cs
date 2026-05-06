using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Shop.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Shop.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class BangDieuKhienController : Controller
    {
        private readonly ApplicationDbContext _context;

        public BangDieuKhienController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var viewModel = new DashboardViewModel();

            var today = DateTime.Today;
            var sevenDaysAgo = today.AddDays(-6);

            // ✅ Kiểm tra có đơn hàng không
            var hasAnyOrder = await _context.Donhangs.AnyAsync(d => d.TrangThai != "Đã hủy");
            ViewBag.HasAnyOrder = hasAnyOrder;

            // 1. Doanh thu hôm nay — tính tất cả trạng thái
            var doanhThuHomNay = await _context.Donhangs
                .Where(d => d.NgayDatHang.HasValue &&
                            d.NgayDatHang.Value.Date == today)
                .SumAsync(d => (decimal?)d.TongTien) ?? 0;

            var doanhThuHomQua = await _context.Donhangs
                .Where(d => d.NgayDatHang.HasValue &&
                            d.NgayDatHang.Value.Date == today.AddDays(-1))
                .SumAsync(d => (decimal?)d.TongTien) ?? 0;

            viewModel.DoanhThuHomNay = doanhThuHomNay;
            viewModel.TyLeDoanhThu = hasAnyOrder && doanhThuHomQua > 0
                ? ((doanhThuHomNay - doanhThuHomQua) / doanhThuHomQua) * 100
                : 0;

            // 2. Đơn hàng mới hôm nay
            var donHangHomNay = await _context.Donhangs
                .Where(d => d.NgayDatHang.HasValue &&
                            d.NgayDatHang.Value.Date == today)
                .CountAsync();

            var donHangHomQua = await _context.Donhangs
                .Where(d => d.NgayDatHang.HasValue &&
                            d.NgayDatHang.Value.Date == today.AddDays(-1))
                .CountAsync();

            viewModel.DonHangMoi = donHangHomNay;
            viewModel.TyLeDonHang = hasAnyOrder && donHangHomQua > 0
                ? ((decimal)(donHangHomNay - donHangHomQua) / donHangHomQua) * 100
                : 0;

            // 3. Khách hàng — ✅ bỏ NgayTao vì không có trong model
            var khachHangThangNay = await _context.Nguoidungs
                .Where(n => n.VaiTro == "KhachHang")
                .CountAsync();

            viewModel.KhachHangMoi = khachHangThangNay;
            viewModel.TyLeKhachHang = khachHangThangNay > 0 ? 100 : 0;

            // 4. Sản phẩm bán chạy — tính tất cả trạng thái
            var sanPhamBanChay = await _context.Chitietdonhangs
                .Include(ct => ct.MaDonHangNavigation)
                .SumAsync(ct => (int?)ct.SoLuong) ?? 0;

            viewModel.SanPhamBanChay = sanPhamBanChay;
            viewModel.TyLeSanPham = sanPhamBanChay > 0 ? 100 : 0;

            // 5. Dữ liệu biểu đồ 7 ngày gần nhất
            var donHang7Ngay = await _context.Donhangs
                .Where(d => d.NgayDatHang.HasValue && d.NgayDatHang.Value.Date >= sevenDaysAgo && d.NgayDatHang.Value.Date <= today)
                .Select(d => new
                {
                    Ngay = d.NgayDatHang!.Value.Date,
                    d.TongTien,
                    TrangThai = d.TrangThai ?? string.Empty
                })
                .ToListAsync();

            var labels = new List<string>();
            var revenueData = new List<decimal>();
            var orderData = new List<int>();

            for (var i = 0; i < 7; i++)
            {
                var day = sevenDaysAgo.AddDays(i);
                var listByDay = donHang7Ngay.Where(x => x.Ngay == day).ToList();
                labels.Add(day.ToString("dd/MM"));
                revenueData.Add(listByDay.Sum(x => x.TongTien) / 1000000m);
                orderData.Add(listByDay.Count);
            }

            viewModel.BieuDoNhan = labels;
            viewModel.BieuDoDoanhThu = revenueData;
            viewModel.BieuDoDonHang = orderData;

            // 6. Phân loại sản phẩm theo danh mục
            viewModel.PhanLoaiSanPham = await _context.Sanphams
                .Include(sp => sp.MaDanhMucNavigation)
                .GroupBy(sp => sp.MaDanhMucNavigation != null ? sp.MaDanhMucNavigation.TenDanhMuc : "Khác")
                .Select(g => new { g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.Key, x => x.Count);

            // 7. Đơn hàng gần đây
            viewModel.DonHangGanDay = await _context.Donhangs
                .Include(d => d.MaNguoiDungNavigation)
                .OrderByDescending(d => d.NgayDatHang)
                .Take(5)
                .Select(d => new DonHangGanDay
                {
                    MaDonHang = d.MaDonHang,
                    TenKhachHang = d.MaNguoiDungNavigation.HoTen ?? "Khách hàng",
                    TongTien = d.TongTien,
                    TrangThai = d.TrangThai ?? "Chờ xác nhận",
                    ThoiGian = d.NgayDatHang.HasValue ? d.NgayDatHang.Value.ToString("dd/MM/yyyy HH:mm") : "--",
                    NgayDatHang = d.NgayDatHang ?? DateTime.MinValue
                })
                .ToListAsync();

            // 8. Top sản phẩm bán chạy
            var gradients = new[]
            {
                "linear-gradient(135deg,#3b82f6,#60a5fa)",
                "linear-gradient(135deg,#10b981,#34d399)",
                "linear-gradient(135deg,#f59e0b,#fbbf24)",
                "linear-gradient(135deg,#ef4444,#f87171)",
                "linear-gradient(135deg,#8b5cf6,#a78bfa)"
            };

            var topSanPham = await _context.Chitietdonhangs
                .Include(ct => ct.MaDonHangNavigation)
                .Include(ct => ct.MaBienTheNavigation)
                    .ThenInclude(bt => bt.MaSpNavigation)
                        .ThenInclude(sp => sp.MaDanhMucNavigation)
                .GroupBy(ct => new
                {
                    ct.MaBienTheNavigation.MaSpNavigation.MaSp,
                    ct.MaBienTheNavigation.MaSpNavigation.TenSp,
                    DanhMuc = ct.MaBienTheNavigation.MaSpNavigation.MaDanhMucNavigation != null
                        ? ct.MaBienTheNavigation.MaSpNavigation.MaDanhMucNavigation.TenDanhMuc
                        : "Khác"
                })
                .Select(g => new
                {
                    g.Key.MaSp,
                    g.Key.TenSp,
                    g.Key.DanhMuc,
                    SoLuongBan = g.Sum(x => x.SoLuong),
                    DoanhThu = g.Sum(x => x.SoLuong * x.GiaTaiThoiDiemMua)
                })
                .OrderByDescending(x => x.SoLuongBan)
                .Take(5)
                .ToListAsync();

            var topMaSp = topSanPham.Select(x => x.MaSp).ToList();
            var anhMap = await _context.Anhsanphams
                .Where(a => topMaSp.Contains(a.MaSp))
                .GroupBy(a => a.MaSp)
                .Select(g => new
                {
                    MaSp = g.Key,
                    DuongDanAnh = g
                        .OrderBy(x => x.MaAnh)
                        .Select(x => x.DuongDanAnh)
                        .FirstOrDefault()
                })
                .ToDictionaryAsync(x => x.MaSp, x => x.DuongDanAnh ?? string.Empty);

            viewModel.SanPhamBanChayList = topSanPham
                .Select((x, i) => new SanPhamBanChay
                {
                    MaSp = x.MaSp,
                    TenSp = x.TenSp,
                    TenDanhMuc = x.DanhMuc,
                    SoLuongBan = x.SoLuongBan,
                    DoanhThu = x.DoanhThu,
                    MauGradient = gradients[i % gradients.Length],
                    AnhSanPham = anhMap.ContainsKey(x.MaSp) ? anhMap[x.MaSp] : string.Empty
                })
                .ToList();

            return View(viewModel);
        }

        [HttpGet]
        public async Task<IActionResult> GetRevenueData(string period = "week")
        {
            period = (period ?? "week").Trim().ToLowerInvariant();
            var today = DateTime.Today;
            DateTime startDate;
            List<string> labels;

            if (period == "year")
            {
                startDate = new DateTime(today.Year, 1, 1);
                labels = Enumerable.Range(1, 12).Select(m => $"T{m}").ToList();
            }
            else if (period == "month")
            {
                startDate = new DateTime(today.Year, today.Month, 1);
                var days = DateTime.DaysInMonth(today.Year, today.Month);
                labels = Enumerable.Range(1, days).Select(d => d.ToString()).ToList();
            }
            else
            {
                startDate = today.AddDays(-6);
                labels = Enumerable.Range(0, 7).Select(i => startDate.AddDays(i).ToString("dd/MM")).ToList();
            }

            var donHangs = await _context.Donhangs
                .Where(d => d.NgayDatHang.HasValue && d.NgayDatHang.Value.Date >= startDate && d.NgayDatHang.Value.Date <= today)
                .Select(d => new
                {
                    Ngay = d.NgayDatHang!.Value.Date,
                    d.TongTien,
                    TrangThai = d.TrangThai ?? string.Empty
                })
                .ToListAsync();

            var revenue = new List<decimal>();
            var orders = new List<int>();

            if (period == "year")
            {
                for (int m = 1; m <= 12; m++)
                {
                    var byMonth = donHangs.Where(x => x.Ngay.Month == m).ToList();
                    revenue.Add(byMonth.Sum(x => x.TongTien) / 1000000m);
                    orders.Add(byMonth.Count);
                }
            }
            else if (period == "month")
            {
                var days = DateTime.DaysInMonth(today.Year, today.Month);
                for (int d = 1; d <= days; d++)
                {
                    var day = new DateTime(today.Year, today.Month, d);
                    var byDay = donHangs.Where(x => x.Ngay == day).ToList();
                    revenue.Add(byDay.Sum(x => x.TongTien) / 1000000m);
                    orders.Add(byDay.Count);
                }
            }
            else
            {
                for (int i = 0; i < 7; i++)
                {
                    var day = startDate.AddDays(i);
                    var byDay = donHangs.Where(x => x.Ngay == day).ToList();
                    revenue.Add(byDay.Sum(x => x.TongTien) / 1000000m);
                    orders.Add(byDay.Count);
                }
            }

            return Json(new { labels, revenue, orders });
        }
    }
}
