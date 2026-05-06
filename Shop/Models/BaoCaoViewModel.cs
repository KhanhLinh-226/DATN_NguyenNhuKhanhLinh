using System;
using System.Collections.Generic;

namespace Shop.Models
{
    public class BaoCaoViewModel
    {
        public string LoaiBaoCao { get; set; } = string.Empty;
        public DateTime TuNgay { get; set; }
        public DateTime DenNgay { get; set; }

        // Tổng quan
        public decimal TongDoanhThu { get; set; }
        public int TongDonHang { get; set; }
        public int TongKhachHang { get; set; }
        public int TongSanPhamBan { get; set; }
        public decimal GiaTriDonHangTrungBinh { get; set; }

        // Chi tiết theo ngày
        public List<DoanhThuTheoNgay> DoanhThuTheoNgayList { get; set; } = new();

        // Top sản phẩm
        public List<SanPhamBaoCao> TopSanPham { get; set; } = new();

        // Top sản phẩm bán chậm
        public List<SanPhamBanCham> TopSanPhamBanCham { get; set; } = new();

        // Top khách hàng
        public List<KhachHangBaoCao> TopKhachHang { get; set; } = new();

        // Thống kê theo danh mục
        public List<ThongKeDanhMuc> ThongKeDanhMucList { get; set; } = new();

        // Thống kê trạng thái đơn hàng
        public Dictionary<string, int> ThongKeTrangThai { get; set; } = new();

        // Thống kê đơn hàng theo ngày (mới thêm)
        public List<DonHangTheoNgay> DonHangTheoNgayList { get; set; } = new();
    }

    public class DoanhThuTheoNgay
    {
        public DateTime Ngay { get; set; }
        public decimal DoanhThu { get; set; }
        public int SoDonHang { get; set; }
        public int SoSanPham { get; set; }
        public int DonThanhCong { get; set; }
        public int DonDangXuLy { get; set; }
        public int DonHuy { get; set; }
    }

    public class DonHangTheoNgay
    {
        public DateTime Ngay { get; set; }
        public int TongDonHang { get; set; }
        public int DonThanhCong { get; set; }
        public int DonDangXuLy { get; set; }
        public int DonHuy { get; set; }
        public decimal TyLeThanhCong { get; set; }
    }

    public class SanPhamBaoCao
    {
        public string MaSp { get; set; } = string.Empty;
        public string TenSp { get; set; } = string.Empty;
        public string TenDanhMuc { get; set; } = string.Empty;
        public int SoLuongBan { get; set; }
        public decimal DoanhThu { get; set; }
        public decimal GiaTrungBinh { get; set; }
        public int SoLuongTon { get; set; }
        public double DanhGia { get; set; }
    }

    public class SanPhamBanCham
    {
        public string MaSp { get; set; } = string.Empty;
        public string TenSp { get; set; } = string.Empty;
        public string TenDanhMuc { get; set; } = string.Empty;
        public int SoLuongBan { get; set; }
        public int SoLuongTon { get; set; }
        public DateTime NgayCapNhat { get; set; }
        public int SoNgayTon { get; set; }
        public string TrangThai { get; set; } = string.Empty;
    }

    public class KhachHangBaoCao
    {
        public string MaNguoiDung { get; set; } = string.Empty;
        public string HoTen { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string SoDienThoai { get; set; } = string.Empty;
        public int SoDonHang { get; set; }
        public decimal TongChiTieu { get; set; }
        public decimal GiaTriTrungBinh { get; set; }
        public string XepHang { get; set; } = string.Empty;
    }

    public class ThongKeDanhMuc
    {
        public string TenDanhMuc { get; set; } = string.Empty;
        public int SoSanPham { get; set; }
        public int SoLuongBan { get; set; }
        public decimal DoanhThu { get; set; }
        public decimal PhanTram { get; set; }
    }
}