using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Models.Entities;

namespace VeterinerKlinik.Data;

public class UygulamaDbContext : IdentityDbContext<Kullanici>
{
    public UygulamaDbContext(DbContextOptions<UygulamaDbContext> options) : base(options) { }

    public DbSet<Klinik> Klinikler => Set<Klinik>();
    public DbSet<Hizmet> Hizmetler => Set<Hizmet>();
    public DbSet<Uzmanlik> Uzmanliklar => Set<Uzmanlik>();
    public DbSet<Veteriner> Veterinerler => Set<Veteriner>();
    public DbSet<MusaitlikSaati> MusaitlikSaatleri => Set<MusaitlikSaati>();
    public DbSet<EvcilHayvan> EvcilHayvanlar => Set<EvcilHayvan>();
    public DbSet<AsiKaydi> AsiKayitlari => Set<AsiKaydi>();
    public DbSet<Randevu> Randevular => Set<Randevu>();

    protected override void ConfigureConventions(ModelConfigurationBuilder builder)
    {
        // SQLite decimal üzerinde SUM/ORDER BY yapamaz; ciro raporu için double olarak saklıyoruz.
        builder.Properties<decimal>().HaveConversion<double>();
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder); // Identity tabloları

        // Veteriner <-> Hizmet ve Veteriner <-> Uzmanlık: çoka çok (ara tabloyu EF oluşturur)
        modelBuilder.Entity<Veteriner>()
            .HasMany(v => v.Hizmetler)
            .WithMany(h => h.Veterinerler)
            .UsingEntity(j => j.ToTable("VeterinerHizmetleri"));

        modelBuilder.Entity<Veteriner>()
            .HasMany(v => v.Uzmanliklar)
            .WithMany(u => u.Veterinerler)
            .UsingEntity(j => j.ToTable("VeterinerUzmanliklari"));

        // Bir Identity hesabı en fazla bir hekime bağlanabilir
        modelBuilder.Entity<Veteriner>()
            .HasOne(v => v.Kullanici)
            .WithMany()
            .HasForeignKey(v => v.KullaniciId)
            .OnDelete(DeleteBehavior.SetNull);
        modelBuilder.Entity<Veteriner>()
            .HasIndex(v => v.KullaniciId)
            .IsUnique();

        modelBuilder.Entity<EvcilHayvan>()
            .HasOne(e => e.Sahip)
            .WithMany(k => k.EvcilHayvanlar)
            .HasForeignKey(e => e.SahipId)
            .OnDelete(DeleteBehavior.Cascade);

        // Hayvan silinince aşı kayıtları da silinir
        modelBuilder.Entity<AsiKaydi>()
            .HasOne(a => a.EvcilHayvan)
            .WithMany(e => e.AsiKayitlari)
            .HasForeignKey(a => a.EvcilHayvanId)
            .OnDelete(DeleteBehavior.Cascade);

        // Randevusu olan hayvan/hekim/hizmet yanlışlıkla silinmesin
        modelBuilder.Entity<Randevu>(r =>
        {
            r.HasOne(x => x.EvcilHayvan).WithMany(e => e.Randevular)
                .HasForeignKey(x => x.EvcilHayvanId).OnDelete(DeleteBehavior.Restrict);
            r.HasOne(x => x.Veteriner).WithMany(v => v.Randevular)
                .HasForeignKey(x => x.VeterinerId).OnDelete(DeleteBehavior.Restrict);
            r.HasOne(x => x.Hizmet).WithMany()
                .HasForeignKey(x => x.HizmetId).OnDelete(DeleteBehavior.Restrict);
            r.HasIndex(x => new { x.VeterinerId, x.Baslangic }); // çakışma sorgusu için
        });

        modelBuilder.Entity<MusaitlikSaati>()
            .HasOne(m => m.Veteriner)
            .WithMany(v => v.MusaitlikSaatleri)
            .HasForeignKey(m => m.VeterinerId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
