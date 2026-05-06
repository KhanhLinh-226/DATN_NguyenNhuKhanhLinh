using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Shop.Models;

[Table("TINNHAN")]
public partial class Tinnhan
{
    [Key]
    public int MaTinNhan { get; set; }

    [StringLength(10)]
    [Unicode(false)]
    public string MaNguoiDung { get; set; } = null!;

    [StringLength(150)]
    public string? HoTenNguoiGui { get; set; }

    [StringLength(100)]
    [Unicode(false)]
    public string? EmailNguoiGui { get; set; }

    [StringLength(255)]
    public string? TieuDe { get; set; }

    public string? NoiDung { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime? NgayGui { get; set; }

    [StringLength(20)]
    public string? TrangThaiDoc { get; set; }

    [ForeignKey("MaNguoiDung")]
    [InverseProperty("Tinnhans")]
    public virtual Nguoidung MaNguoiDungNavigation { get; set; } = null!;
}
