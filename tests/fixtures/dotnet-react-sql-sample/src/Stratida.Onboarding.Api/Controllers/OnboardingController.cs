using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Stratida.Onboarding.Api.Contracts;
using Stratida.Onboarding.Api.Data;

namespace Stratida.Onboarding.Api.Controllers
{
    [ApiController]
    [Route("api/onboarding")]
    [Authorize(Policy = "OperationsManagerOnly")]
    public class OnboardingController : ControllerBase
    {
        private readonly OnboardingDbContext _db;

        public OnboardingController(OnboardingDbContext db)
        {
            _db = db;
        }

        [HttpGet("applications")]
        public ActionResult<IEnumerable<ApplicationSummaryDto>> GetApplications([FromQuery] string sortBy = "SubmittedDate")
        {
            // Business Rule: Applications sitting in 'Underwriting' for > 5 days are flagged as stalled
            var cutoffUtc = DateTime.UtcNow.AddDays(-5);

            var results = _db.OnboardingApplications
                .Select(app => new ApplicationSummaryDto
                {
                    ApplicationId = app.ApplicationId,
                    ClientName = app.ClientName,
                    SubmittedDate = app.SubmittedDate,
                    CurrentStage = app.CurrentStage,
                    AssignedUnderwriter = app.AssignedUnderwriter,
                    CountryCode = app.CountryCode,
                    CreditScoreTier = app.CreditScoreTier,
                    LastUpdatedUtc = app.LastUpdatedUtc,
                    IsStalledFlag = app.CurrentStage == "Underwriting" && app.LastUpdatedUtc < cutoffUtc
                });

            return Ok(results.ToList());
        }
    }
}
