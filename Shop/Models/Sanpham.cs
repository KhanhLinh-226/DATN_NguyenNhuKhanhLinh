using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Shop.Models;

[Table("SANPHAM")]
public partial class Sanpham
{
    [Key]
    [Column("MaSP")]
    [StringLength(20)]
    [Unicode(false)]
    [DatabaseGenerated(DatabaseGeneratedOption.None)]
    public string MaSp { get; set; } = null!;

    [Column("TenSP")]
    [StringLength(255)]
    public string TenSp { get; set; } = null!;

    public string? MoTa { get; set; }

    [StringLength(10)]
    [Unicode(false)]
    public string? MaThuongHieu { get; set; }

    [StringLength(10)]
    [Unicode(false)]
    public string? MaDanhMuc { get; set; }

    public DateOnly? NgayTao { get; set; }

    [InverseProperty("MaSpNavigation")]
    public virtual ICollection<Anhsanpham> Anhsanphams { get; set; } = new List<Anhsanpham>();

    [InverseProperty("MaSpNavigation")]
    public virtual ICollection<Bienthesanpham> Bienthesanphams { get; set; } = new List<Bienthesanpham>();

    [ForeignKey("MaDanhMuc")]
    [InverseProperty("Sanphams")]
    public virtual Danhmuc? MaDanhMucNavigation { get; set; }

    [ForeignKey("MaThuongHieu")]
    [InverseProperty("Sanphams")]
    public virtual Thuonghieu? MaThuongHieuNavigation { get; set; }
}
