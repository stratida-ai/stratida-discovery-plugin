using System;
using Microsoft.EntityFrameworkCore;

namespace Stratida.Onboarding.Api.Data
{
    public class OnboardingApplicationEntity
    {
        public string ApplicationId { get; set; } = string.Empty;
        public string ClientName { get; set; } = string.Empty;
        public DateTime SubmittedDate { get; set; }
        public string CurrentStage { get; set; } = string.Empty;
        public string? AssignedUnderwriter { get; set; }
        public string CountryCode { get; set; } = string.Empty;
        public string? CreditScoreTier { get; set; }
        public DateTime LastUpdatedUtc { get; set; }
    }

    public class OnboardingDbContext : DbContext
    {
        public DbSet<OnboardingApplicationEntity> OnboardingApplications => Set<OnboardingApplicationEntity>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<OnboardingApplicationEntity>(entity =>
            {
                entity.ToTable("OnboardingApplications", "dbo");
                entity.HasKey(e => e.ApplicationId);
                entity.HasIndex(e => e.SubmittedDate).HasDatabaseName("IX_OnboardingApplications_SubmittedDate");
                entity.HasIndex(e => e.CurrentStage).HasDatabaseName("IX_OnboardingApplications_CurrentStage");
            });
        }
    }
}
