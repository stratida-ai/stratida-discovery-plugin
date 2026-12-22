using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Stratida.Onboarding.Api.Controllers
{
    [ApiController]
    [Route("api/onboarding")]
    public class OnboardingController : ControllerBase
    {
        [HttpGet("applications")]
        public ActionResult<IEnumerable<ApplicationSummaryDto>> GetApplications([FromQuery] string sortBy = "SubmittedDate")
        {
            // Business Rule: Applications sitting in 'Underwriting' for > 5 days are flagged as stalled
            var cutoffUtc = DateTime.UtcNow.AddDays(-5);

            var results = _repository.QueryApplications()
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