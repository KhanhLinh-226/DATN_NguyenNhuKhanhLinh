using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Shop.Models;

[Table("ANHSANPHAM")]
public partial class Anhsanpham
{
    [Key]
    public int MaAnh { get; set; }

    [Column("MaSP")]
    [StringLength(20)]
    [Unicode(false)]
    public string MaSp { get; set; } = null!;

    [StringLength(255)]
    public string DuongDanAnh { get; set; } = null!;

    [ForeignKey("MaSp")]
    [InverseProperty("Anhsanphams")]
    public virtual Sanpham MaSpNavigation { get; set; } = null!;
}
