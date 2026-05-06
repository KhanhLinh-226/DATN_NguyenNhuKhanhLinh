using System;
using System.Collections.Generic;

namespace Shop.Models
{
    public class TrangChuNguoiDungViewModel
    {
        public Nguoidung NguoiDung { get; set; } = null!;

        // Thống kê
        public int TongDonHang { get; set; }
        public decimal TongChiTieu { get; set; }
        public int DonDangXuLy { get; set; }

        // Đơn hàng gần đây
        public List<DonHangViewModel> DonHangGanDay { get; set; } = new List<DonHangViewModel>();

        // Đơn hàng đang theo dõi
        public List<DonHangTheoDoiViewModel> DonHangTheoDoi { get; set; } = new List<DonHangTheoDoiViewModel>();
    }

    public class DonHangViewModel
    {
        public string MaDonHang { get; set; } = string.Empty;
        public DateTime? NgayDatHang { get; set; }
        public decimal TongTien { get; set; }
        public string TrangThai { get; set; } = string.Empty;
    }

    public class DonHangTheoDoiViewModel
    {
        public string MaDonHang { get; set; } = string.Empty;
        public string TenSanPham { get; set; } = string.Empty;
        public string TrangThai { get; set; } = string.Empty;
        public int Progress { get; set; } // 0-100
    }
}

