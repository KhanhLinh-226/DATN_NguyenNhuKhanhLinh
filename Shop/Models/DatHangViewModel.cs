namespace Shop.Models
{
    public class DatHangViewModel
    {
        // Thông tin người dùng
        public string? HoTen { get; set; }
        public string? SoDienThoai { get; set; }
        public string? Email { get; set; }
        public string? DiaChi { get; set; }
        
        // Thông tin đơn hàng
        public string? PhuongThucThanhToan { get; set; } = "Thanh toán khi giao hàng";
        public string? DiaChiGiaoHang { get; set; }
        public decimal TongTien { get; set; }
        
        // Danh sách sản phẩm trong giỏ hàng
        public List<GioHangViewModel> SanPhams { get; set; } = new List<GioHangViewModel>();
    }
}

