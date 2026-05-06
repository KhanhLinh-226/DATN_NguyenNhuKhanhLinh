using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Shop.Models;

[Table("DANHMUC")]
[Index("TenDanhMuc", Name = "UQ__DANHMUC__650CAE4EE914DA22", IsUnique = true)]
public partial class Danhmuc
{
    [Key]
    [StringLength(10)]
    [Unicode(false)]
    public string MaDanhMuc { get; set; } = null!;

    [StringLength(100)]
    public string TenDanhMuc { get; set; } = null!;

    [InverseProperty("MaDanhMucNavigation")]
    public virtual ICollection<Sanpham> Sanphams { get; set; } = new List<Sanpham>();
}
