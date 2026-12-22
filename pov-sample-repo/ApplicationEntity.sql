CREATE TABLE dbo.OnboardingApplications (
    ApplicationId VARCHAR(20) NOT NULL PRIMARY KEY,
    ClientName NVARCHAR(200) NOT NULL,
    SubmittedDate DATETIME2 NOT NULL,
    CurrentStage VARCHAR(50) NOT NULL,
    AssignedUnderwriter NVARCHAR(100) NULL,
    CountryCode CHAR(2) NOT NULL,
    CreditScoreTier VARCHAR(20) NULL,
    LastUpdatedUtc DATETIME2 NOT NULL
);

CREATE INDEX IX_OnboardingApplications_SubmittedDate ON dbo.OnboardingApplications (SubmittedDate);
CREATE INDEX IX_OnboardingApplications_CurrentStage ON dbo.OnboardingApplications (CurrentStage);