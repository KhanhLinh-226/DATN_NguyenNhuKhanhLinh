using System.ComponentModel.DataAnnotations;

namespace Shop.ViewModels
{
    public class LienHeViewModel
    {
        [Required]
        public string HoTenNguoiGui { get; set; }

        public string? SoDienThoai { get; set; }

        [Required, EmailAddress]
        public string EmailNguoiGui { get; set; }

        [Required]
        public string TieuDe { get; set; }

        [Required]
        public string NoiDung { get; set; }
    }
}