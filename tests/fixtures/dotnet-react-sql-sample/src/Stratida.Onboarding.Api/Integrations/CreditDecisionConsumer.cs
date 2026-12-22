using System.Threading.Tasks;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using Stratida.Onboarding.Api.Data;

namespace Stratida.Onboarding.Api.Integrations
{
    public record CreditDecisionReceived(string ApplicationId, string CreditScoreTier);

    // Subscribes to Azure Service Bus topic: credit-decisions
    public class CreditDecisionConsumer : IConsumer<CreditDecisionReceived>
    {
        private readonly OnboardingDbContext _db;

        public CreditDecisionConsumer(OnboardingDbContext db)
        {
            _db = db;
        }

        public async Task Consume(ConsumeContext<CreditDecisionReceived> context)
        {
            var app = await _db.OnboardingApplications
                .FirstOrDefaultAsync(a => a.ApplicationId == context.Message.ApplicationId);

            if (app == null) return;

            app.CreditScoreTier = context.Message.CreditScoreTier;
            await _db.SaveChangesAsync();
        }
    }
}
