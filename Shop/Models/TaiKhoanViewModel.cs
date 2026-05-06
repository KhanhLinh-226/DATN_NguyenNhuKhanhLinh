using System.ComponentModel.DataAnnotations;

namespace Shop.Models
{
    public class TaiKhoanViewModel
    {
        [Required(ErrorMessage = "Vui lòng nhập họ tên.")]
        [StringLength(150)]
        [Display(Name = "Họ tên")]
        public string HoTen { get; set; } = null!;

        [Required(ErrorMessage = "Vui lòng nhập email.")]
        [EmailAddress(ErrorMessage = "Email không hợp lệ.")]
        [StringLength(100)]
        [Display(Name = "Email")]
        public string Email { get; set; } = null!;

        [StringLength(20)]
        [Display(Name = "Số điện thoại")]
        public string? SoDienThoai { get; set; }

        [StringLength(255)]
        [Display(Name = "Địa chỉ")]
        public string? DiaChi { get; set; }

        [StringLength(255)]
        [Display(Name = "Mật khẩu mới")]
        [DataType(DataType.Password)]
        public string? MatKhauMoi { get; set; }

        [StringLength(255)]
        [Display(Name = "Xác nhận mật khẩu")]
        [DataType(DataType.Password)]
        public string? XacNhanMatKhau { get; set; }
    }
}
