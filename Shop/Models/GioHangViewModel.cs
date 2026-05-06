namespace Shop.Models
{
    public class GioHangViewModel
    {
        public string MaBienThe { get; set; } = null!;
        public string TenSp { get; set; } = null!;
        public string MauSac { get; set; } = null!;
        public string KichCo { get; set; } = null!;
        public decimal? GiaBan { get; set; }
        public int SoLuong { get; set; }
        public decimal? ThanhTien => GiaBan * SoLuong;
    }
}

