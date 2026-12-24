using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using UCR.EB.BioMicroscopeAdmin.Backend.Domain.Entities;

namespace UCR.EB.BioMicroscopeAdmin.Backend.Infrastructure.Persistence;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options)
    : IdentityDbContext<IdentityUser>(options)
{
    public DbSet<Group> Groups => Set<Group>();
    public DbSet<Box> Boxes => Set<Box>();
    public DbSet<Slide> Slides => Set<Slide>();
    public DbSet<Image> Images => Set<Image>();
    public DbSet<Annotation> Annotations => Set<Annotation>();
    public DbSet<SlideUsage> SlideUsages => Set<SlideUsage>();
    public DbSet<PendingFileDeletion> PendingFileDeletions => Set<PendingFileDeletion>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Creates the ASP.NET Core Identity tables (AspNetUsers, AspNetRoles, ...).
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}
