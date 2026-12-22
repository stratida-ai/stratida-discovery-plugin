using System;
using System.Data.SqlClient;

namespace Stratida.Legacy.WebForms
{
    // Legacy nightly sync job (excluded in boundary mode — still writes to shared table)
    public class LegacyBatchSync
    {
        public void SyncUnderwriterAssignments(SqlConnection conn, string applicationId, string underwriter)
        {
            using var cmd = conn.CreateCommand();
            cmd.CommandText = @"
                UPDATE dbo.OnboardingApplications
                SET AssignedUnderwriter = @Underwriter,
                    LastUpdatedUtc = GETUTCDATE()
                WHERE ApplicationId = @ApplicationId";
            cmd.Parameters.AddWithValue("@Underwriter", underwriter);
            cmd.Parameters.AddWithValue("@ApplicationId", applicationId);
            cmd.ExecuteNonQuery();
        }
    }
}
