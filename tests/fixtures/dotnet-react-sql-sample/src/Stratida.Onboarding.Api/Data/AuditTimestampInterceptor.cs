using System;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Stratida.Onboarding.Api.Data
{
    // Automatically stamps LastUpdatedUtc on every modified OnboardingApplicationEntity
    public class AuditTimestampInterceptor : SaveChangesInterceptor
    {
        public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
        {
            var context = eventData.Context;
            if (context == null) return result;

            foreach (var entry in context.ChangeTracker.Entries<OnboardingApplicationEntity>()
                .Where(e => e.State == EntityState.Modified || e.State == EntityState.Added))
            {
                entry.Entity.LastUpdatedUtc = DateTime.UtcNow;
            }

            return result;
        }
    }
}
