using System;

namespace Stratida.Onboarding.Contracts
{
    public class ApplicationSummaryDto
    {
        // Currently rendered in OnboardingQueueGrid.tsx
        public string ApplicationId { get; set; }
        public string ClientName { get; set; }
        public DateTime SubmittedDate { get; set; }
        public string CurrentStage { get; set; }
        public string AssignedUnderwriter { get; set; }

        // Available in API payload, NOT currently displayed in UI grid
        public string CountryCode { get; set; }
        public string CreditScoreTier { get; set; }
        public DateTime LastUpdatedUtc { get; set; }
        public bool IsStalledFlag { get; set; }
    }
}