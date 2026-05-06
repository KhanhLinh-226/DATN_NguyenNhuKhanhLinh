using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;
using Shop.Models;
using System;
using System.Linq;
using System.Threading.Tasks;
using ClosedXML.Excel;
using System.IO;
using iText.Kernel.Pdf;
using iText.Kernel.Colors;
using iText.Layout;
using iText.Layout.Element;
using iText.Layout.Properties;
using System.Security.Claims;


namespace Shop.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize]
    public class ChiTietBaoCaoController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ChiTietBaoCaoController(ApplicationDbContext context)
        {
            _context = context;
        }

        /// <summary>
        /// Trang chi tiết báo cáo
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> Index(string? loaiThoiGian = "ngay", DateTime? tuNgay = null, DateTime? denNgay = null, string? thang = null, int? nam = null)
        {
            if (!LaTaiKhoanAdmin())
            {
                return RedirectToAction("Index", "DangNhap", new { area = "" });
            }

            var today = DateTime.Today;
            DateTime start, end;
            loaiThoiGian = ChuanHoaLoaiThoiGian(loaiThoiGian);

            // Xử lý khoảng thời gian
            if (loaiThoiGian == "thang" && !string.IsNullOrEmpty(thang))
            {
                var parts = thang.Split('-');
                if (parts.Length == 2 && int.TryParse(parts[0], out int year) && int.TryParse(parts[1], out int month))
                {
                    start = new DateTime(year, month, 1);
                    end = start.AddMonths(1).AddDays(-1);
                }
                else
                {
                    start = new DateTime(today.Year, today.Month, 1);
                    end = today;
                }
            }
            else if (loaiThoiGian == "nam" && nam.HasValue)
            {
                start = new DateTime(nam.Value, 1, 1);
                end = new DateTime(nam.Value, 12, 31);
            }
            else if (loaiThoiGian == "ngay")
            {
                start = tuNgay ?? today;
                end = denNgay ?? today;
            }
            else
            {
                // Nếu không chọn loại thống kê thì mặc định theo thời gian hiện tại
                loaiThoiGian = "ngay";
                start = today;
                end = today;
            }

            start = start.Date;
            end = end.Date.AddDays(1).AddTicks(-1);

            try
            {
                var model = await LayDuLieuBaoCao(start, end, loaiThoiGian ?? "ngay");
                return View(model);
            }
            catch
            {
                ViewBag.DbError = "Không thể kết nối cơ sở dữ liệu để tổng hợp báo cáo.";
                return View(new BaoCaoViewModel
                {
                    LoaiBaoCao = loaiThoiGian ?? "ngay",
                    TuNgay = start,
                    DenNgay = end
                });
            }
        }

        /// <summary>
        /// Lấy dữ liệu báo cáo
        /// </summary>
        private async Task<BaoCaoViewModel> LayDuLieuBaoCao(DateTime start, DateTime end, string loaiBaoCao)
        {
            // Lấy đơn hàng
            var donhangs = await _context.Donhangs
                .Include(d => d.MaNguoiDungNavigation)
                .Where(d => d.NgayDatHang.HasValue
                            && d.NgayDatHang.Value >= start
                            && d.NgayDatHang.Value <= end)
                .ToListAsync();

            // Lấy chi tiết đơn hàng
            var chitietList = await _context.Chitietdonhangs
                .Include(ct => ct.MaDonHangNavigation)
                .Include(ct => ct.MaBienTheNavigation)
                    .ThenInclude(bt => bt.MaSpNavigation)
                        .ThenInclude(sp => sp.MaDanhMucNavigation)
                .Where(ct => ct.MaDonHangNavigation.NgayDatHang.HasValue
                             && ct.MaDonHangNavigation.NgayDatHang.Value >= start
                             && ct.MaDonHangNavigation.NgayDatHang.Value <= end)
                .ToListAsync();

            var model = new BaoCaoViewModel
            {
                LoaiBaoCao = loaiBaoCao,
                TuNgay = start,
                DenNgay = end
            };

            // Tổng quan
            var donHangThanhCong = donhangs.Where(d => d.TrangThai == "Đã giao" || d.TrangThai == "Hoàn thành").ToList();
            model.TongDoanhThu = donHangThanhCong.Any() ? donHangThanhCong.Sum(d => d.TongTien) : 0;
            model.TongDonHang = donhangs.Count;
            model.TongKhachHang = donhangs.Any() ? donhangs.Select(d => d.MaNguoiDung).Distinct().Count() : 0;
            model.TongSanPhamBan = chitietList.Any() ? chitietList.Where(ct => ct.MaDonHangNavigation.TrangThai != "Đã hủy").Sum(ct => ct.SoLuong) : 0;
            model.GiaTriDonHangTrungBinh = model.TongDonHang > 0 ? model.TongDoanhThu / model.TongDonHang : 0;

            // Doanh thu theo ngày - bao gồm cả thống kê trạng thái
            model.DoanhThuTheoNgayList = donhangs.Any() ? donhangs
                .GroupBy(d => d.NgayDatHang!.Value.Date)
                .Select(g => new DoanhThuTheoNgay
                {
                    Ngay = g.Key,
                    DoanhThu = g.Where(x => x.TrangThai == "Đã giao" || x.TrangThai == "Hoàn thành").Sum(x => x.TongTien),
                    SoDonHang = g.Count(),
                    SoSanPham = chitietList
                        .Where(ct => ct.MaDonHangNavigation.NgayDatHang!.Value.Date == g.Key)
                        .Sum(ct => ct.SoLuong),
                    DonThanhCong = g.Count(x => x.TrangThai == "Đã giao" || x.TrangThai == "Hoàn thành"),
                    DonDangXuLy = g.Count(x => x.TrangThai == "Đang xử lý" || x.TrangThai == "Đang giao"),
                    DonHuy = g.Count(x => x.TrangThai == "Đã hủy")
                })
                .OrderBy(x => x.Ngay)
                .ToList() : new List<DoanhThuTheoNgay>();

            // Đơn hàng theo ngày (cho bảng riêng với tỷ lệ thành công)
            model.DonHangTheoNgayList = model.DoanhThuTheoNgayList.Any() ? model.DoanhThuTheoNgayList.Select(d => new DonHangTheoNgay
            {
                Ngay = d.Ngay,
                TongDonHang = d.SoDonHang,
                DonThanhCong = d.DonThanhCong,
                DonDangXuLy = d.DonDangXuLy,
                DonHuy = d.DonHuy,
                TyLeThanhCong = d.SoDonHang > 0 ? (decimal)d.DonThanhCong / d.SoDonHang * 100 : 0
            }).ToList() : new List<DonHangTheoNgay>();

            // Top sản phẩm bán chạy
            model.TopSanPham = chitietList.Any() ? chitietList
                .Where(ct => ct.MaDonHangNavigation.TrangThai != "Đã hủy")
                .GroupBy(ct => new
                {
                    ct.MaBienTheNavigation.MaSpNavigation.MaSp,
                    ct.MaBienTheNavigation.MaSpNavigation.TenSp,
                    TenDanhMuc = ct.MaBienTheNavigation.MaSpNavigation.MaDanhMucNavigation?.TenDanhMuc ?? "Khác"
                })
                .Select(g => new SanPhamBaoCao
                {
                    MaSp = g.Key.MaSp,
                    TenSp = g.Key.TenSp,
                    TenDanhMuc = g.Key.TenDanhMuc,
                    SoLuongBan = g.Sum(x => x.SoLuong),
                    DoanhThu = g.Sum(x => x.SoLuong * x.GiaTaiThoiDiemMua),
                    GiaTrungBinh = g.Sum(x => x.SoLuong) > 0
                        ? g.Sum(x => x.SoLuong * x.GiaTaiThoiDiemMua) / g.Sum(x => x.SoLuong)
                        : 0
                })
                .OrderByDescending(x => x.SoLuongBan)
                .Take(10)
                .ToList() : new List<SanPhamBaoCao>();

            // Top sản phẩm bán chậm (sản phẩm có ít đơn nhất)
            var tatCaSanPham = await _context.Sanphams
                .Include(sp => sp.MaDanhMucNavigation)
                .Include(sp => sp.Bienthesanphams)
                .ToListAsync();

            if (tatCaSanPham.Any())
            {
                var sanPhamBanChay = chitietList
                    .Where(ct => ct.MaDonHangNavigation.TrangThai != "Đã hủy")
                    .GroupBy(ct => ct.MaBienTheNavigation.MaSpNavigation.MaSp)
                    .Select(g => new { MaSp = g.Key, SoLuong = g.Sum(x => x.SoLuong) })
                    .ToDictionary(x => x.MaSp, x => x.SoLuong);

                model.TopSanPhamBanCham = tatCaSanPham
                    .Select(sp => {
                        var soLuongBan = sanPhamBanChay.ContainsKey(sp.MaSp) ? sanPhamBanChay[sp.MaSp] : 0;
                        var tongSoLuongTon = sp.Bienthesanphams.Any() ? sp.Bienthesanphams.Sum(bt => bt.SoLuongTon) : 0;
                        var ngayTao = sp.NgayTao?.ToDateTime(TimeOnly.MinValue) ?? DateTime.Now;
                        var soNgayTon = (DateTime.Now - ngayTao).Days;

                        return new SanPhamBanCham
                        {
                            MaSp = sp.MaSp,
                            TenSp = sp.TenSp,
                            TenDanhMuc = sp.MaDanhMucNavigation?.TenDanhMuc ?? "Khác",
                            SoLuongBan = soLuongBan,
                            SoLuongTon = tongSoLuongTon,
                            NgayCapNhat = ngayTao,
                            SoNgayTon = soNgayTon,
                            TrangThai = soNgayTon > 60 && soLuongBan == 0 ? "Ứ đọng" :
                                       soNgayTon > 30 && soLuongBan < 5 ? "Bán chậm" : "Bình thường"
                        };
                    })
                    .OrderBy(x => x.SoLuongBan)
                    .ThenByDescending(x => x.SoNgayTon)
                    .Take(10)
                    .ToList();
            }
            else
            {
                model.TopSanPhamBanCham = new List<SanPhamBanCham>();
            }

            // Top khách hàng
            model.TopKhachHang = donhangs.Any() ? donhangs
                .Where(d => d.TrangThai != "Đã hủy")
                .GroupBy(d => new
                {
                    d.MaNguoiDung,
                    d.MaNguoiDungNavigation.HoTen,
                    d.MaNguoiDungNavigation.Email,
                    d.MaNguoiDungNavigation.SoDienThoai
                })
                .Select(g => new KhachHangBaoCao
                {
                    MaNguoiDung = g.Key.MaNguoiDung,
                    HoTen = g.Key.HoTen ?? "",
                    Email = g.Key.Email ?? "",
                    SoDienThoai = g.Key.SoDienThoai ?? "",
                    SoDonHang = g.Count(),
                    TongChiTieu = g.Sum(x => x.TongTien),
                    GiaTriTrungBinh = g.Count() > 0 ? g.Average(x => x.TongTien) : 0
                })
                .OrderByDescending(x => x.TongChiTieu)
                .Take(10)
                .Select(x => {
                    x.XepHang = x.TongChiTieu > 10000000 ? "VIP" : x.TongChiTieu > 5000000 ? "Gold" : "Silver";
                    return x;
                })
                .ToList() : new List<KhachHangBaoCao>();

            // Thống kê danh mục
            var tongDoanhThu = model.TongDoanhThu;
            model.ThongKeDanhMucList = chitietList.Any() ? chitietList
                .Where(ct => ct.MaDonHangNavigation.TrangThai != "Đã hủy")
                .GroupBy(ct => ct.MaBienTheNavigation.MaSpNavigation.MaDanhMucNavigation?.TenDanhMuc ?? "Khác")
                .Select(g => new ThongKeDanhMuc
                {
                    TenDanhMuc = g.Key,
                    SoSanPham = g.Select(x => x.MaBienTheNavigation.MaSpNavigation.MaSp).Distinct().Count(),
                    SoLuongBan = g.Sum(x => x.SoLuong),
                    DoanhThu = g.Sum(x => x.SoLuong * x.GiaTaiThoiDiemMua),
                    PhanTram = tongDoanhThu > 0 ? (g.Sum(x => x.SoLuong * x.GiaTaiThoiDiemMua) * 100 / tongDoanhThu) : 0
                })
                .OrderByDescending(x => x.DoanhThu)
                .ToList() : new List<ThongKeDanhMuc>();

            // Thống kê trạng thái
            model.ThongKeTrangThai = donhangs.Any() ? donhangs
                .GroupBy(d => d.TrangThai ?? "Chưa xác định")
                .ToDictionary(g => g.Key, g => g.Count()) : new Dictionary<string, int>();

            return model;
        }

        #region Export Excel

        [HttpGet]
        public async Task<IActionResult> ExportExcel(string type, string? loaiThoiGian = "ngay", DateTime? tuNgay = null, DateTime? denNgay = null, string? thang = null, int? nam = null)
        {
            if (!LaTaiKhoanAdmin())
            {
                return RedirectToAction("Index", "DangNhap", new { area = "" });
            }

            var today = DateTime.Today;
            DateTime start, end;
            loaiThoiGian = ChuanHoaLoaiThoiGian(loaiThoiGian);

            // Xử lý khoảng thời gian (giống như Index)
            if (loaiThoiGian == "thang" && !string.IsNullOrEmpty(thang))
            {
                var parts = thang.Split('-');
                if (parts.Length == 2 && int.TryParse(parts[0], out int year) && int.TryParse(parts[1], out int month))
                {
                    start = new DateTime(year, month, 1);
                    end = start.AddMonths(1).AddDays(-1);
                }
                else
                {
                    start = new DateTime(today.Year, today.Month, 1);
                    end = today;
                }
            }
            else if (loaiThoiGian == "nam" && nam.HasValue)
            {
                start = new DateTime(nam.Value, 1, 1);
                end = new DateTime(nam.Value, 12, 31);
            }
            else // ngay
            {
                start = tuNgay ?? today.AddDays(-7);
                end = denNgay ?? today;
            }

            start = start.Date;
            end = end.Date.AddDays(1).AddTicks(-1);

            BaoCaoViewModel model;
            try
            {
                model = await LayDuLieuBaoCao(start, end, loaiThoiGian ?? "ngay");
            }
            catch
            {
                TempData["ErrorMessage"] = "Không thể kết nối cơ sở dữ liệu để xuất báo cáo.";
                return RedirectToAction(nameof(Index), new { loaiThoiGian, tuNgay, denNgay, thang, nam });
            }

            using var workbook = new XLWorkbook();
            IXLWorksheet worksheet;

            switch (type?.ToLower())
            {
                case "donhang":
                case "đơnhang":
                    worksheet = workbook.Worksheets.Add("Đơn hàng theo ngày");
                    ExportDonHangExcel(worksheet, model.DonHangTheoNgayList);
                    break;

                case "doanhthu":
                    worksheet = workbook.Worksheets.Add("Doanh thu theo ngày");
                    ExportDoanhThuExcel(worksheet, model.DoanhThuTheoNgayList);
                    break;

                case "nguoidung":
                    worksheet = workbook.Worksheets.Add("Top người dùng");
                    ExportNguoiDungExcel(worksheet, model.TopKhachHang);
                    break;

                case "sanphambanchay":
                    worksheet = workbook.Worksheets.Add("Top sản phẩm bán chạy");
                    ExportSanPhamBanChayExcel(worksheet, model.TopSanPham);
                    break;

                case "sanphamcham":
                    worksheet = workbook.Worksheets.Add("Sản phẩm bán chậm");
                    ExportSanPhamChamExcel(worksheet, model.TopSanPhamBanCham);
                    break;

                default:
                    return BadRequest("Loại báo cáo không hợp lệ");
            }

            using var stream = new MemoryStream();
            workbook.SaveAs(stream);
            var content = stream.ToArray();

            return File(content, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"BaoCao_{type}_{DateTime.Now:yyyyMMdd}.xlsx");
        }

        private void ExportDonHangExcel(IXLWorksheet ws, List<DonHangTheoNgay> data)
        {
            // Header với định dạng
            ws.Cell(1, 1).Value = "Ngày";
            ws.Cell(1, 2).Value = "Số đơn hàng";
            ws.Cell(1, 3).Value = "Đơn thành công";
            ws.Cell(1, 4).Value = "Đơn đang xử lý";
            ws.Cell(1, 5).Value = "Đơn hủy";
            ws.Cell(1, 6).Value = "Tỷ lệ thành công (%)";

            // Format header
            var headerRange = ws.Range(1, 1, 1, 6);
            headerRange.Style.Font.Bold = true;
            headerRange.Style.Fill.BackgroundColor = XLColor.LightGray;
            headerRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

            int row = 2;
            foreach (var item in data)
            {
                ws.Cell(row, 1).Value = item.Ngay.ToString("dd/MM/yyyy");
                ws.Cell(row, 2).Value = item.TongDonHang;
                ws.Cell(row, 3).Value = item.DonThanhCong;
                ws.Cell(row, 4).Value = item.DonDangXuLy;
                ws.Cell(row, 5).Value = item.DonHuy;
                ws.Cell(row, 6).Value = item.TyLeThanhCong;
                ws.Cell(row, 6).Style.NumberFormat.Format = "0.00";
                row++;
            }

            ws.Columns().AdjustToContents();
        }

        private void ExportDoanhThuExcel(IXLWorksheet ws, List<DoanhThuTheoNgay> data)
        {
            ws.Cell(1, 1).Value = "Ngày";
            ws.Cell(1, 2).Value = "Doanh thu (VNĐ)";
            ws.Cell(1, 3).Value = "Số đơn hàng";
            ws.Cell(1, 4).Value = "Giá trị TB/đơn";
            ws.Cell(1, 5).Value = "Số sản phẩm";

            // Format header
            var headerRange = ws.Range(1, 1, 1, 5);
            headerRange.Style.Font.Bold = true;
            headerRange.Style.Fill.BackgroundColor = XLColor.LightGray;
            headerRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

            int row = 2;
            foreach (var item in data)
            {
                var giaTriTB = item.SoDonHang > 0 ? item.DoanhThu / item.SoDonHang : 0;
                ws.Cell(row, 1).Value = item.Ngay.ToString("dd/MM/yyyy");
                ws.Cell(row, 2).Value = (double)item.DoanhThu;
                ws.Cell(row, 2).Style.NumberFormat.Format = "#,##0";
                ws.Cell(row, 3).Value = item.SoDonHang;
                ws.Cell(row, 4).Value = (double)giaTriTB;
                ws.Cell(row, 4).Style.NumberFormat.Format = "#,##0";
                ws.Cell(row, 5).Value = item.SoSanPham;
                row++;
            }

            ws.Columns().AdjustToContents();
        }

        private void ExportNguoiDungExcel(IXLWorksheet ws, List<KhachHangBaoCao> data)
        {
            ws.Cell(1, 1).Value = "STT";
            ws.Cell(1, 2).Value = "Mã KH";
            ws.Cell(1, 3).Value = "Họ tên";
            ws.Cell(1, 4).Value = "Email";
            ws.Cell(1, 5).Value = "Số điện thoại";
            ws.Cell(1, 6).Value = "Số đơn hàng";
            ws.Cell(1, 7).Value = "Tổng chi tiêu";
            ws.Cell(1, 8).Value = "Giá trị TB";
            ws.Cell(1, 9).Value = "Xếp hạng";

            // Format header
            var headerRange = ws.Range(1, 1, 1, 9);
            headerRange.Style.Font.Bold = true;
            headerRange.Style.Fill.BackgroundColor = XLColor.LightGray;
            headerRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

            int row = 2;
            int stt = 1;
            foreach (var item in data)
            {
                ws.Cell(row, 1).Value = stt++;
                ws.Cell(row, 2).Value = item.MaNguoiDung;
                ws.Cell(row, 3).Value = item.HoTen;
                ws.Cell(row, 4).Value = item.Email;
                ws.Cell(row, 5).Value = item.SoDienThoai;
                ws.Cell(row, 6).Value = item.SoDonHang;
                ws.Cell(row, 7).Value = (double)item.TongChiTieu;
                ws.Cell(row, 7).Style.NumberFormat.Format = "#,##0";
                ws.Cell(row, 8).Value = (double)item.GiaTriTrungBinh;
                ws.Cell(row, 8).Style.NumberFormat.Format = "#,##0";
                ws.Cell(row, 9).Value = item.XepHang;
                row++;
            }

            ws.Columns().AdjustToContents();
        }

        private void ExportSanPhamBanChayExcel(IXLWorksheet ws, List<SanPhamBaoCao> data)
        {
            ws.Cell(1, 1).Value = "STT";
            ws.Cell(1, 2).Value = "Mã SP";
            ws.Cell(1, 3).Value = "Tên sản phẩm";
            ws.Cell(1, 4).Value = "Danh mục";
            ws.Cell(1, 5).Value = "Số lượng bán";
            ws.Cell(1, 6).Value = "Doanh thu";
            ws.Cell(1, 7).Value = "Giá TB";

            // Format header
            var headerRange = ws.Range(1, 1, 1, 7);
            headerRange.Style.Font.Bold = true;
            headerRange.Style.Fill.BackgroundColor = XLColor.LightGray;
            headerRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

            int row = 2;
            int stt = 1;
            foreach (var item in data)
            {
                ws.Cell(row, 1).Value = stt++;
                ws.Cell(row, 2).Value = item.MaSp;
                ws.Cell(row, 3).Value = item.TenSp;
                ws.Cell(row, 4).Value = item.TenDanhMuc;
                ws.Cell(row, 5).Value = item.SoLuongBan;
                ws.Cell(row, 6).Value = (double)item.DoanhThu;
                ws.Cell(row, 6).Style.NumberFormat.Format = "#,##0";
                ws.Cell(row, 7).Value = (double)item.GiaTrungBinh;
                ws.Cell(row, 7).Style.NumberFormat.Format = "#,##0";
                row++;
            }

            ws.Columns().AdjustToContents();
        }

        private void ExportSanPhamChamExcel(IXLWorksheet ws, List<SanPhamBanCham> data)
        {
            ws.Cell(1, 1).Value = "STT";
            ws.Cell(1, 2).Value = "Mã SP";
            ws.Cell(1, 3).Value = "Tên sản phẩm";
            ws.Cell(1, 4).Value = "Danh mục";
            ws.Cell(1, 5).Value = "Số lượng bán";
            ws.Cell(1, 6).Value = "Số lượng tồn";
            ws.Cell(1, 7).Value = "Ngày cập nhật";
            ws.Cell(1, 8).Value = "Số ngày tồn";
            ws.Cell(1, 9).Value = "Trạng thái";

            // Format header
            var headerRange = ws.Range(1, 1, 1, 9);
            headerRange.Style.Font.Bold = true;
            headerRange.Style.Fill.BackgroundColor = XLColor.LightGray;
            headerRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

            int row = 2;
            int stt = 1;
            foreach (var item in data)
            {
                ws.Cell(row, 1).Value = stt++;
                ws.Cell(row, 2).Value = item.MaSp;
                ws.Cell(row, 3).Value = item.TenSp;
                ws.Cell(row, 4).Value = item.TenDanhMuc;
                ws.Cell(row, 5).Value = item.SoLuongBan;
                ws.Cell(row, 6).Value = item.SoLuongTon;
                ws.Cell(row, 7).Value = item.NgayCapNhat.ToString("dd/MM/yyyy");
                ws.Cell(row, 8).Value = item.SoNgayTon;
                ws.Cell(row, 9).Value = item.TrangThai;
                row++;
            }

            ws.Columns().AdjustToContents();
        }

        #endregion

        #region Export PDF
        [HttpGet]
        public async Task<IActionResult> ExportPDF(string type, string? loaiThoiGian = "ngay",
            DateTime? tuNgay = null, DateTime? denNgay = null, string? thang = null, int? nam = null)
        {
            if (!LaTaiKhoanAdmin())
            {
                return RedirectToAction("Index", "DangNhap", new { area = "" });
            }

            var today = DateTime.Today;
            DateTime start, end;
            loaiThoiGian = ChuanHoaLoaiThoiGian(loaiThoiGian);

            if (loaiThoiGian == "thang" && !string.IsNullOrEmpty(thang))
            {
                var p = thang.Split('-');
                start = new DateTime(int.Parse(p[0]), int.Parse(p[1]), 1);
                end = start.AddMonths(1).AddDays(-1);
            }
            else if (loaiThoiGian == "nam" && nam.HasValue)
            {
                start = new DateTime(nam.Value, 1, 1);
                end = new DateTime(nam.Value, 12, 31);
            }
            else
            {
                start = tuNgay ?? today.AddDays(-7);
                end = denNgay ?? today;
            }

            start = start.Date;
            end = end.Date.AddDays(1).AddTicks(-1);

            BaoCaoViewModel model;
            try
            {
                model = await LayDuLieuBaoCao(start, end, loaiThoiGian!);
            }
            catch
            {
                TempData["ErrorMessage"] = "Không thể kết nối cơ sở dữ liệu để xuất báo cáo.";
                return RedirectToAction(nameof(Index), new { loaiThoiGian, tuNgay, denNgay, thang, nam });
            }

            using var ms = new MemoryStream();
            using var writer = new PdfWriter(ms);
            using var pdf = new PdfDocument(writer);
            using var doc = new Document(pdf);

            string title = type?.ToLower() switch
            {
                "donhang" => "BÁO CÁO ĐƠN HÀNG",
                "doanhthu" => "BÁO CÁO DOANH THU",
                "nguoidung" => "BÁO CÁO KHÁCH HÀNG",
                "sanphambanchay" => "BÁO CÁO SẢN PHẨM BÁN CHẠY",
                "sanphamcham" => "BÁO CÁO SẢN PHẨM BÁN CHẬM",
                _ => "BÁO CÁO"
            };

            doc.Add(new Paragraph()
                .Add(new Text(title))
                .SetTextAlignment(TextAlignment.CENTER)
                .SetFontSize(18)
                .SetMarginBottom(10));

            doc.Add(new Paragraph($"Từ {start:dd/MM/yyyy} đến {end:dd/MM/yyyy}")
                .SetTextAlignment(TextAlignment.CENTER)
                .SetFontSize(12));

            doc.Add(new Paragraph($"Ngày xuất: {DateTime.Now:dd/MM/yyyy HH:mm}")
                .SetTextAlignment(TextAlignment.CENTER)
                .SetFontSize(10)
                .SetFontColor(ColorConstants.GRAY)
                .SetMarginBottom(20));

            switch (type?.ToLower())
            {
                case "donhang":
                    CreateDonHangPdf(doc, model.DonHangTheoNgayList);
                    break;
                case "doanhthu":
                    CreateDoanhThuPdf(doc, model.DoanhThuTheoNgayList);
                    break;
                case "nguoidung":
                    CreateNguoiDungPdf(doc, model.TopKhachHang);
                    break;
                case "sanphambanchay":
                    CreateSanPhamBanChayPdf(doc, model.TopSanPham);
                    break;
                case "sanphamcham":
                    CreateSanPhamChamPdf(doc, model.TopSanPhamBanCham);
                    break;
            }

            doc.Close();
            return File(ms.ToArray(), "application/pdf", $"BaoCao_{type}_{DateTime.Now:yyyyMMdd}.pdf");
        }

        private void AddHeader(Table t, string text)
        {
            t.AddHeaderCell(
                new Cell().Add(new Paragraph(new Text(text)))
                    .SetBackgroundColor(ColorConstants.LIGHT_GRAY)
                    .SetTextAlignment(TextAlignment.CENTER));
        }

        private void CreateDonHangPdf(Document doc, List<DonHangTheoNgay> data)
        {
            if (!data.Any())
            {
                doc.Add(new Paragraph("Không có dữ liệu"));
                return;
            }

            var table = new Table(6).UseAllAvailableWidth();

            AddHeader(table, "Ngày");
            AddHeader(table, "Tổng đơn");
            AddHeader(table, "Thành công");
            AddHeader(table, "Đang xử lý");
            AddHeader(table, "Hủy");
            AddHeader(table, "Tỷ lệ (%)");

            foreach (var i in data)
            {
                table.AddCell(i.Ngay.ToString("dd/MM/yyyy"));
                table.AddCell(i.TongDonHang.ToString());
                table.AddCell(i.DonThanhCong.ToString());
                table.AddCell(i.DonDangXuLy.ToString());
                table.AddCell(i.DonHuy.ToString());
                table.AddCell(i.TyLeThanhCong.ToString("0.00"));
            }

            doc.Add(table);
        }

        private void CreateDoanhThuPdf(Document doc, List<DoanhThuTheoNgay> data)
        {
            if (!data.Any())
            {
                doc.Add(new Paragraph("Không có dữ liệu"));
                return;
            }

            var table = new Table(5).UseAllAvailableWidth();

            AddHeader(table, "Ngày");
            AddHeader(table, "Doanh thu");
            AddHeader(table, "Số đơn");
            AddHeader(table, "TB/đơn");
            AddHeader(table, "SP");

            foreach (var i in data)
            {
                table.AddCell(i.Ngay.ToString("dd/MM/yyyy"));
                table.AddCell(i.DoanhThu.ToString("N0") + " đ");
                table.AddCell(i.SoDonHang.ToString());
                table.AddCell((i.SoDonHang > 0 ? i.DoanhThu / i.SoDonHang : 0).ToString("N0") + " đ");
                table.AddCell(i.SoSanPham.ToString());
            }

            doc.Add(table);
        }

        private void CreateNguoiDungPdf(Document doc, List<KhachHangBaoCao> data)
        {
            if (!data.Any())
            {
                doc.Add(new Paragraph("Không có dữ liệu"));
                return;
            }

            var table = new Table(5).UseAllAvailableWidth();

            AddHeader(table, "Họ tên");
            AddHeader(table, "Email");
            AddHeader(table, "SĐT");
            AddHeader(table, "Số đơn");
            AddHeader(table, "Xếp hạng");

            foreach (var i in data)
            {
                table.AddCell(i.HoTen);
                table.AddCell(i.Email);
                table.AddCell(i.SoDienThoai);
                table.AddCell(i.SoDonHang.ToString());
                table.AddCell(i.XepHang);
            }

            doc.Add(table);
        }

        private void CreateSanPhamBanChayPdf(Document doc, List<SanPhamBaoCao> data)
        {
            var table = new Table(5).UseAllAvailableWidth();

            AddHeader(table, "Tên SP");
            AddHeader(table, "Danh mục");
            AddHeader(table, "SL bán");
            AddHeader(table, "Doanh thu");
            AddHeader(table, "Giá TB");

            foreach (var i in data)
            {
                table.AddCell(i.TenSp);
                table.AddCell(i.TenDanhMuc);
                table.AddCell(i.SoLuongBan.ToString());
                table.AddCell(i.DoanhThu.ToString("N0") + " đ");
                table.AddCell(i.GiaTrungBinh.ToString("N0") + " đ");
            }

            doc.Add(table);
        }

        private void CreateSanPhamChamPdf(Document doc, List<SanPhamBanCham> data)
        {
            var table = new Table(5).UseAllAvailableWidth();

            AddHeader(table, "Tên SP");
            AddHeader(table, "Danh mục");
            AddHeader(table, "SL bán");
            AddHeader(table, "SL tồn");
            AddHeader(table, "Trạng thái");

            foreach (var i in data)
            {
                table.AddCell(i.TenSp);
                table.AddCell(i.TenDanhMuc);
                table.AddCell(i.SoLuongBan.ToString());
                table.AddCell(i.SoLuongTon.ToString());
                table.AddCell(i.TrangThai);
            }

            doc.Add(table);
        }

        #endregion

        private string ChuanHoaLoaiThoiGian(string? loaiThoiGian)
        {
            if (string.IsNullOrWhiteSpace(loaiThoiGian))
            {
                return "ngay";
            }

            var value = loaiThoiGian.Trim().ToLowerInvariant();
            if (value == "ngày")
            {
                return "ngay";
            }

            if (value != "ngay" && value != "thang" && value != "nam")
            {
                return "ngay";
            }

            return value;
        }

        private bool LaTaiKhoanAdmin()
        {
            if (User?.Identity?.IsAuthenticated != true)
            {
                return false;
            }

            var role = User.FindFirstValue(ClaimTypes.Role) ?? string.Empty;
            var normalized = role.Trim().ToLowerInvariant().Replace(" ", string.Empty).Replace("_", string.Empty);
            return normalized.Contains("admin") || normalized.Contains("quantri") || normalized.Contains("administrator");
        }
    }
}
