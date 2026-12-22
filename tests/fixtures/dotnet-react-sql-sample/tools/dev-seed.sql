-- Local developer seed script (excluded via ignore mode)
INSERT INTO dbo.OnboardingApplications (ApplicationId, ClientName, SubmittedDate, CurrentStage, CountryCode, LastUpdatedUtc)
VALUES ('APP-0001', 'Sample Corp', SYSUTCDATETIME(), 'Underwriting', 'US', DATEADD(day, -7, SYSUTCDATETIME()));
