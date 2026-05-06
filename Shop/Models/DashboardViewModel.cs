using System;
using System.Collections.Generic;

namespace Shop.Models;

public class DashboardViewModel
{
    // Thống kê tổng quan
    public decimal DoanhThuHomNay { get; set; }
    public decimal TyLeDoanhThu { get; set; }
    public int DonHangMoi { get; set; }
    public decimal TyLeDonHang { get; set; }
    public int KhachHangMoi { get; set; }
    public decimal TyLeKhachHang { get; set; }
    public int SanPhamBanChay { get; set; }
    public decimal TyLeSanPham { get; set; }

    // Dữ liệu biểu đồ doanh thu
    public List<string> BieuDoNhan { get; set; } = new List<string>();
    public List<decimal> BieuDoDoanhThu { get; set; } = new List<decimal>();
    public List<int> BieuDoDonHang { get; set; } = new List<int>();

    // Phân loại sản phẩm
    public Dictionary<string, int> PhanLoaiSanPham { get; set; } = new Dictionary<string, int>();

    // Đơn hàng gần đây
    public List<DonHangGanDay> DonHangGanDay { get; set; } = new List<DonHangGanDay>();

    // Sản phẩm bán chạy
    public List<SanPhamBanChay> SanPhamBanChayList { get; set; } = new List<SanPhamBanChay>();
}

public class DonHangGanDay
{
    public string MaDonHang { get; set; } = string.Empty;
    public string TenKhachHang { get; set; } = string.Empty;
    public decimal TongTien { get; set; }
    public string TrangThai { get; set; } = string.Empty;
    public string ThoiGian { get; set; } = string.Empty;
    public DateTime NgayDatHang { get; set; }
}

public class SanPhamBanChay
{
    public string MaSp { get; set; } = string.Empty;
    public string TenSp { get; set; } = string.Empty;
    public string TenDanhMuc { get; set; } = string.Empty;
    public int SoLuongBan { get; set; }
    public decimal DoanhThu { get; set; }
    public string MauGradient { get; set; } = string.Empty;
    public string AnhSanPham { get; set; } = string.Empty;
}