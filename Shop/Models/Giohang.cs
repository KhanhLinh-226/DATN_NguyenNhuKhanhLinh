using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Shop.Models;

[PrimaryKey("MaNguoiDung", "MaBienThe")]
[Table("GIOHANG")]
public partial class Giohang
{
    [Key]
    [StringLength(10)]
    [Unicode(false)]
    public string MaNguoiDung { get; set; } = null!;

    [Key]
    [StringLength(20)]
    [Unicode(false)]
    public string MaBienThe { get; set; } = null!;

    public int SoLuong { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime? NgayThem { get; set; }

    [ForeignKey("MaBienThe")]
    [InverseProperty("Giohangs")]
    public virtual Bienthesanpham MaBienTheNavigation { get; set; } = null!;

    [ForeignKey("MaNguoiDung")]
    [InverseProperty("Giohangs")]
    public virtual Nguoidung MaNguoiDungNavigation { get; set; } = null!;
}
