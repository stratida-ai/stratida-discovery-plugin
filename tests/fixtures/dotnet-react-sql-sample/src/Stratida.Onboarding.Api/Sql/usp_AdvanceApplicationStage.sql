CREATE OR ALTER PROCEDURE dbo.usp_AdvanceApplicationStage
    @ApplicationId VARCHAR(20),
    @NewStage VARCHAR(50),
    @OptionalAuditColumn NVARCHAR(100) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE dbo.OnboardingApplications
    SET CurrentStage = @NewStage,
        LastUpdatedUtc = SYSUTCDATETIME()
    WHERE ApplicationId = @ApplicationId;

    -- Dynamic SQL hook for optional custom audit tracking
    IF @OptionalAuditColumn IS NOT NULL
    BEGIN
        DECLARE @sql NVARCHAR(MAX) = N'UPDATE dbo.OnboardingApplications SET ' + QUOTENAME(@OptionalAuditColumn) + N' = @p1 WHERE ApplicationId = @p2';
        EXEC sp_executesql @sql, N'@p1 NVARCHAR(100), @p2 VARCHAR(20)', @p1 = @NewStage, @p2 = @ApplicationId;
    END
END;
