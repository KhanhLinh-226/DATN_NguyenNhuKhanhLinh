namespace Shop.Models
{
    public class DonHangNguoiDungItemViewModel
    {
        public string MaDonHang { get; set; } = string.Empty;
        public DateTime? NgayDatHang { get; set; }
        public decimal TongTien { get; set; }
        public string TrangThai { get; set; } = string.Empty;
        public string PhuongThucThanhToan { get; set; } = string.Empty;
    }

    public class DonHangNguoiDungListViewModel
    {
        public List<DonHangNguoiDungItemViewModel> DonHangs { get; set; } = new();
    }

    public class ChiTietDonHangNguoiDungItemViewModel
    {
        public string TenSanPham { get; set; } = string.Empty;
        public string MauSac { get; set; } = string.Empty;
        public string KichCo { get; set; } = string.Empty;
        public int SoLuong { get; set; }
        public decimal GiaTaiThoiDiemMua { get; set; }
        public decimal ThanhTien => GiaTaiThoiDiemMua * SoLuong;
    }

    public class ChiTietDonHangNguoiDungViewModel
    {
        public string MaDonHang { get; set; } = string.Empty;
        public DateTime? NgayDatHang { get; set; }
        public string TrangThai { get; set; } = string.Empty;
        public string PhuongThucThanhToan { get; set; } = string.Empty;
        public string DiaChiGiaoHang { get; set; } = string.Empty;
        public decimal TongTien { get; set; }
        public List<ChiTietDonHangNguoiDungItemViewModel> SanPhams { get; set; } = new();
    }
}
