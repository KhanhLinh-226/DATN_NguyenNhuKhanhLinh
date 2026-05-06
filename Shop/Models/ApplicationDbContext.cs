using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;

namespace Shop.Models;

public partial class ApplicationDbContext : DbContext
{
    public ApplicationDbContext()
    {
    }

    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public virtual DbSet<Anhsanpham> Anhsanphams { get; set; }

    public virtual DbSet<Bienthesanpham> Bienthesanphams { get; set; }

    public virtual DbSet<Chitietdonhang> Chitietdonhangs { get; set; }

    public virtual DbSet<Danhmuc> Danhmucs { get; set; }

    public virtual DbSet<Donhang> Donhangs { get; set; }

    public virtual DbSet<Giohang> Giohangs { get; set; }

    public virtual DbSet<Nguoidung> Nguoidungs { get; set; }

    public virtual DbSet<Sanpham> Sanphams { get; set; }

    public virtual DbSet<Thuonghieu> Thuonghieus { get; set; }

    public virtual DbSet<Tinnhan> Tinnhans { get; set; }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
#warning To protect potentially sensitive information in your connection string, you should move it out of source code. You can avoid scaffolding the connection string by using the Name= syntax to read it from configuration - see https://go.microsoft.com/fwlink/?linkid=2131148. For more guidance on storing connection strings, see https://go.microsoft.com/fwlink/?LinkId=723263.
        => optionsBuilder.UseSqlServer("Server=DESKTOP-5VUG09F\\SQLEXPRESS;Database=QLShop;Trusted_Connection=True;TrustServerCertificate=True");

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Anhsanpham>(entity =>
        {
            entity.HasKey(e => e.MaAnh).HasName("PK__ANHSANPH__356240DF422CAF9C");

            entity.HasOne(d => d.MaSpNavigation).WithMany(p => p.Anhsanphams)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__ANHSANPHAM__MaSP__32E0915F");
        });

        modelBuilder.Entity<Bienthesanpham>(entity =>
        {
            entity.HasKey(e => e.MaBienThe).HasName("PK__BIENTHES__3987CEF579AF8B8C");

            entity.ToTable("BIENTHESANPHAM", tb => tb.HasTrigger("TR_BIENTHESANPHAM_Insert"));

            entity.HasOne(d => d.MaSpNavigation).WithMany(p => p.Bienthesanphams)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__BIENTHESAN__MaSP__300424B4");
        });

        modelBuilder.Entity<Chitietdonhang>(entity =>
        {
            entity.HasOne(d => d.MaBienTheNavigation).WithMany(p => p.Chitietdonhangs)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__CHITIETDO__MaBie__3E52440B");

            entity.HasOne(d => d.MaDonHangNavigation).WithMany(p => p.Chitietdonhangs)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__CHITIETDO__MaDon__3D5E1FD2");
        });

        modelBuilder.Entity<Danhmuc>(entity =>
        {
            entity.HasKey(e => e.MaDanhMuc).HasName("PK__DANHMUC__B3750887CAC3B9D4");

            entity.ToTable("DANHMUC", tb => tb.HasTrigger("TR_DANHMUC_Insert"));
        });

        modelBuilder.Entity<Donhang>(entity =>
        {
            entity.HasKey(e => e.MaDonHang).HasName("PK__DONHANG__129584AD4BEA5DF0");

            entity.ToTable("DONHANG", tb => tb.HasTrigger("TR_DONHANG_Insert"));

            entity.Property(e => e.NgayDatHang).HasDefaultValueSql("(getdate())");

            entity.HasOne(d => d.MaNguoiDungNavigation).WithMany(p => p.Donhangs)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__DONHANG__MaNguoi__3A81B327");
        });

        modelBuilder.Entity<Giohang>(entity =>
        {
            entity.Property(e => e.NgayThem).HasDefaultValueSql("(getdate())");

            entity.HasOne(d => d.MaBienTheNavigation).WithMany(p => p.Giohangs)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__GIOHANG__MaBienT__4316F928");

            entity.HasOne(d => d.MaNguoiDungNavigation).WithMany(p => p.Giohangs)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__GIOHANG__MaNguoi__4222D4EF");
        });

        modelBuilder.Entity<Nguoidung>(entity =>
        {
            entity.HasKey(e => e.MaNguoiDung).HasName("PK__NGUOIDUN__C539D762A6FCE375");

            entity.ToTable("NGUOIDUNG", tb => tb.HasTrigger("TR_NGUOIDUNG_Insert"));

            entity.Property(e => e.VaiTro).HasDefaultValue("KhachHang");
        });

        modelBuilder.Entity<Sanpham>(entity =>
        {
            entity.HasKey(e => e.MaSp).HasName("PK__SANPHAM__2725081C0958D8BD");

            entity.ToTable("SANPHAM", tb => tb.HasTrigger("TR_SANPHAM_Insert"));

            entity.Property(e => e.NgayTao).HasDefaultValueSql("(getdate())");

            entity.HasOne(d => d.MaDanhMucNavigation).WithMany(p => p.Sanphams).HasConstraintName("FK__SANPHAM__MaDanhM__2C3393D0");

            entity.HasOne(d => d.MaThuongHieuNavigation).WithMany(p => p.Sanphams).HasConstraintName("FK__SANPHAM__MaThuon__2B3F6F97");
        });

        modelBuilder.Entity<Thuonghieu>(entity =>
        {
            entity.HasKey(e => e.MaThuongHieu).HasName("PK__THUONGHI__A3733E2C95CD446F");

            entity.ToTable("THUONGHIEU", tb => tb.HasTrigger("TR_THUONGHIEU_Insert"));
        });

        modelBuilder.Entity<Tinnhan>(entity =>
        {
            entity.HasKey(e => e.MaTinNhan).HasName("PK__TINNHAN__E5B3062A2CDC6ACC");

            entity.Property(e => e.NgayGui).HasDefaultValueSql("(getdate())");
            entity.Property(e => e.TrangThaiDoc).HasDefaultValue("Chưa đọc");

            entity.HasOne(d => d.MaNguoiDungNavigation).WithMany(p => p.Tinnhans)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__TINNHAN__MaNguoi__47DBAE45");
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
