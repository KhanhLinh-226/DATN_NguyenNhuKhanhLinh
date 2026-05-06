using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Shop.Models;

[PrimaryKey("MaDonHang", "MaBienThe")]
[Table("CHITIETDONHANG")]
public partial class Chitietdonhang
{
    [Key]
    [StringLength(20)]
    [Unicode(false)]
    public string MaDonHang { get; set; } = null!;

    [Key]
    [StringLength(20)]
    [Unicode(false)]
    public string MaBienThe { get; set; } = null!;

    public int SoLuong { get; set; }

    [Column(TypeName = "decimal(18, 0)")]
    public decimal GiaTaiThoiDiemMua { get; set; }

    [ForeignKey("MaBienThe")]
    [InverseProperty("Chitietdonhangs")]
    public virtual Bienthesanpham MaBienTheNavigation { get; set; } = null!;

    [ForeignKey("MaDonHang")]
    [InverseProperty("Chitietdonhangs")]
    public virtual Donhang MaDonHangNavigation { get; set; } = null!;
}
