using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Shop.Models;

[Table("NGUOIDUNG")]
[Index("Email", Name = "UQ__NGUOIDUN__A9D105346C60E125", IsUnique = true)]
public partial class Nguoidung
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.None)]
    [StringLength(10)]
    [Unicode(false)]
    public string? MaNguoiDung { get; set; }

    [StringLength(150)]
    public string HoTen { get; set; } = null!;

    [StringLength(100)]
    [Unicode(false)]
    public string Email { get; set; } = null!;

    [StringLength(255)]
    [Unicode(false)]
    public string MatKhau { get; set; } = null!;

    [StringLength(20)]
    [Unicode(false)]
    public string? SoDienThoai { get; set; }

    [StringLength(255)]
    public string? DiaChi { get; set; }

    [StringLength(50)]
    [Unicode(false)]
    public string? VaiTro { get; set; }

    [InverseProperty("MaNguoiDungNavigation")]
    public virtual ICollection<Donhang> Donhangs { get; set; } = new List<Donhang>();

    [InverseProperty("MaNguoiDungNavigation")]
    public virtual ICollection<Giohang> Giohangs { get; set; } = new List<Giohang>();

    [InverseProperty("MaNguoiDungNavigation")]
    public virtual ICollection<Tinnhan> Tinnhans { get; set; } = new List<Tinnhan>();
}
