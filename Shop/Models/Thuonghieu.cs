using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Shop.Models;

[Table("THUONGHIEU")]
[Index("TenThuongHieu", Name = "UQ__THUONGHI__98D6A8347BE7693E", IsUnique = true)]
public partial class Thuonghieu
{
    [Key]
    [StringLength(10)]
    [Unicode(false)]
    public string MaThuongHieu { get; set; } = null!;

    [StringLength(100)]
    public string TenThuongHieu { get; set; } = null!;

    [InverseProperty("MaThuongHieuNavigation")]
    public virtual ICollection<Sanpham> Sanphams { get; set; } = new List<Sanpham>();
}
