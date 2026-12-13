using Microsoft.EntityFrameworkCore;
using VetClinic.Web.Models;

namespace VetClinic.Web.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Owner> Owners => Set<Owner>();
    public DbSet<Pet> Pets => Set<Pet>();
    public DbSet<Vet> Vets => Set<Vet>();
    public DbSet<Visit> Visits => Set<Visit>();
}
