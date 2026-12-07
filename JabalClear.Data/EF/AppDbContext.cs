using JabalClear.Data.Entities;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;


namespace JabalClear.Data.EF
{
    public class AppDbContext : IdentityDbContext<AppUser, AppRole, int>
    {
        public AppDbContext(DbContextOptions<AppDbContext> options)
            : base(options)
        {
        }

        public DbSet<Shipment> Shipments => Set<Shipment>();
        public DbSet<ShipmentDocument> ShipmentDocuments => Set<ShipmentDocument>();
        public DbSet<ReconciledItem> ReconciledItems => Set<ReconciledItem>();
        public DbSet<TariffClassification> TariffClassifications => Set<TariffClassification>();
        public DbSet<TariffKnowledgeBase> TariffKnowledgeBases => Set<TariffKnowledgeBase>();
        public DbSet<AgentExecutionLog> AgentExecutionLogs => Set<AgentExecutionLog>();
        public DbSet<RemediationAction> RemediationActions => Set<RemediationAction>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            //auto-apply all IEntityTypeConfiguration<> in this assembly, my Configuration Folder
            modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
        }

    }
}
