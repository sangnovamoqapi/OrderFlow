using Microsoft.EntityFrameworkCore;
using OrderFlow.Api.Services;

namespace OrderFlow.Api.Data
{
    public sealed class AppDbContext(
        DbContextOptions<AppDbContext> options,
        TenantContext tenantContext) : DbContext(options)
    {
        private readonly TenantContext _tenantContext = tenantContext;

        public DbSet<Order> Orders => Set<Order>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Order>(entity =>
            {
                entity.HasKey(o => o.Id);
                entity.Property(o => o.Reference).HasMaxLength(100).IsRequired();
                entity.Property(o => o.CreatedBy).HasMaxLength(100).IsRequired();

                // Global Query Filter enforced on all LINQ queries
                entity.HasQueryFilter("TenantFilter", o => o.TenantId == _tenantContext.TenantId);
            });
        }
    }
}