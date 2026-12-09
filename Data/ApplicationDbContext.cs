using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Models;

namespace VetKlinik.Data;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : IdentityDbContext<ApplicationUser>(options)
{
    public DbSet<Klinik> Klinikler => Set<Klinik>();
    public DbSet<KlinikCalismaSaati> KlinikCalismaSaatleri => Set<KlinikCalismaSaati>();
    public DbSet<Hizmet> Hizmetler => Set<Hizmet>();
    public DbSet<UzmanlikAlani> UzmanlikAlanlari => Set<UzmanlikAlani>();
    public DbSet<VeterinerHekim> VeterinerHekimler => Set<VeterinerHekim>();
    public DbSet<HekimMusaitlik> HekimMusaitlikleri => Set<HekimMusaitlik>();
    public DbSet<EvcilHayvan> EvcilHayvanlar => Set<EvcilHayvan>();
    public DbSet<AsiKaydi> AsiKayitlari => Set<AsiKaydi>();
    public DbSet<Randevu> Randevular => Set<Randevu>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<Klinik>().HasIndex(k => k.Ad).IsUnique();

        builder.Entity<Hizmet>().Property(h => h.Ucret).HasPrecision(10, 2);
        builder.Entity<Hizmet>().HasIndex(h => new { h.KlinikId, h.Ad }).IsUnique();

        builder.Entity<UzmanlikAlani>().HasIndex(u => u.Ad).IsUnique();

        builder.Entity<VeterinerHekim>().HasIndex(h => h.KullaniciId).IsUnique();
        builder.Entity<VeterinerHekim>()
            .HasOne(h => h.Kullanici)
            .WithMany()
            .HasForeignKey(h => h.KullaniciId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<EvcilHayvan>().Property(h => h.Kilo).HasPrecision(5, 2);
        builder.Entity<EvcilHayvan>().HasIndex(h => h.SahipId);
        builder.Entity<EvcilHayvan>()
            .HasOne(h => h.Sahip)
            .WithMany()
            .HasForeignKey(h => h.SahipId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Randevu>().Property(r => r.Ucret).HasPrecision(10, 2);
        builder.Entity<Randevu>().HasIndex(r => r.Baslangic);
        builder.Entity<Randevu>()
            .HasOne(r => r.Hizmet)
            .WithMany()
            .HasForeignKey(r => r.HizmetId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Entity<Randevu>()
            .HasOne(r => r.VeterinerHekim)
            .WithMany(h => h.Randevular)
            .HasForeignKey(r => r.VeterinerHekimId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Entity<Randevu>()
            .HasOne(r => r.EvcilHayvan)
            .WithMany(h => h.Randevular)
            .HasForeignKey(r => r.EvcilHayvanId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
