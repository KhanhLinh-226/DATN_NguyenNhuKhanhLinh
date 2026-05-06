using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Shop.Models;

[Table("DONHANG")]
public partial class Donhang
{
    [Key]
    [StringLength(20)]
    [Unicode(false)]
    public string MaDonHang { get; set; } = null!;

    [StringLength(10)]
    [Unicode(false)]
    public string MaNguoiDung { get; set; } = null!;

    [Column(TypeName = "datetime")]
    public DateTime? NgayDatHang { get; set; }

    [Column(TypeName = "decimal(18, 0)")]
    public decimal TongTien { get; set; }

    [StringLength(50)]
    public string TrangThai { get; set; } = null!;

    [StringLength(50)]
    public string? PhuongThucThanhToan { get; set; }

    [StringLength(255)]
    public string? DiaChiGiaoHang { get; set; }

    [InverseProperty("MaDonHangNavigation")]
    public virtual ICollection<Chitietdonhang> Chitietdonhangs { get; set; } = new List<Chitietdonhang>();

    [ForeignKey("MaNguoiDung")]
    [InverseProperty("Donhangs")]
    public virtual Nguoidung? MaNguoiDungNavigation { get; set; }
}
