using System;
using System.Linq;
using System.Threading.Tasks;
using Hangfire;
using Microsoft.EntityFrameworkCore;
using Stratida.Onboarding.Api.Data;

namespace Stratida.Onboarding.Api.Jobs
{
    public class StalledApplicationDigestJob
    {
        private readonly OnboardingDbContext _db;

        public StalledApplicationDigestJob(OnboardingDbContext db)
        {
            _db = db;
        }

        // Scheduled via Hangfire RecurringJob: "0 8 * * *" (daily 08:00 UTC)
        [AutomaticRetry(Attempts = 3)]
        public async Task ExecuteAsync()
        {
            var cutoffUtc = DateTime.UtcNow.AddDays(-5);
            var stalledIds = await _db.OnboardingApplications
                .Where(a => a.CurrentStage == "Underwriting" && a.LastUpdatedUtc < cutoffUtc)
                .Select(a => a.ApplicationId)
                .ToListAsync();

            _ = stalledIds.Count;
        }
    }
}
