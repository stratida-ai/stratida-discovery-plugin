using System;

namespace Stratida.Onboarding.Api.Contracts
{
    public class ApplicationSummaryDto
    {
        public string ApplicationId { get; set; } = string.Empty;
        public string ClientName { get; set; } = string.Empty;
        public DateTime SubmittedDate { get; set; }
        public string CurrentStage { get; set; } = string.Empty;
        public string? AssignedUnderwriter { get; set; }
        public string CountryCode { get; set; } = string.Empty;
        public string? CreditScoreTier { get; set; }
        public DateTime LastUpdatedUtc { get; set; }
        public bool IsStalledFlag { get; set; }
    }
}
