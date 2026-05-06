using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Shop.Models;

[Table("BIENTHESANPHAM")]
public partial class Bienthesanpham
{
    [Key]
    [StringLength(20)]
    [Unicode(false)]
    [Display(Name = "Mã biến thể")]
    [Required(ErrorMessage = "Vui lòng nhập mã biến thể")]
    public string MaBienThe { get; set; } = null!;

    [Column("MaSP")]
    [StringLength(20)]
    [Unicode(false)]
    [Display(Name = "Sản phẩm")]
    [Required(ErrorMessage = "Vui lòng chọn sản phẩm")]
    public string MaSp { get; set; } = null!;

    [StringLength(10)]
    [Unicode(false)]
    [Display(Name = "Kích cỡ")]
    [Required(ErrorMessage = "Vui lòng nhập kích cỡ")]
    public string KichCo { get; set; } = null!;

    [StringLength(50)]
    [Display(Name = "Màu sắc")]
    [Required(ErrorMessage = "Vui lòng nhập màu sắc")]
    public string MauSac { get; set; } = null!;

    [Column(TypeName = "decimal(18, 0)")]
    [Display(Name = "Giá bán")]
    [Required(ErrorMessage = "Vui lòng nhập giá bán")] // Thêm Required nếu cần thiết
    [Range(0, double.MaxValue, ErrorMessage = "Giá bán phải lớn hơn hoặc bằng 0")]
    public decimal? GiaBan { get; set; }

    [Display(Name = "Số lượng tồn")]
    [Required(ErrorMessage = "Vui lòng nhập số lượng")]
    [Range(0, int.MaxValue, ErrorMessage = "Số lượng tồn không được âm")]
    public int SoLuongTon { get; set; }

    // ================== Navigation ==================
    // SỬA: Thêm dấu "?" để các thuộc tính này không tham gia vào quá trình Validation của Form

    [InverseProperty("MaBienTheNavigation")]
    public virtual ICollection<Chitietdonhang>? Chitietdonhangs { get; set; } = new List<Chitietdonhang>();

    [InverseProperty("MaBienTheNavigation")]
    public virtual ICollection<Giohang>? Giohangs { get; set; } = new List<Giohang>();

    [ForeignKey("MaSp")]
    [InverseProperty("Bienthesanphams")]
    public virtual Sanpham? MaSpNavigation { get; set; }
}