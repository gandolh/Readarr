using System.Collections.Generic;

namespace NzbDrone.Core.HealthCheck
{
    public interface IServerSideNotificationService
    {
        public List<HealthCheck> GetServerChecks();
    }

    // Messages used to come from the Servarr team's servers. The fork has no such service,
    // so there are never any server side checks.
    public class ServerSideNotificationService : IServerSideNotificationService
    {
        public List<HealthCheck> GetServerChecks()
        {
            return new List<HealthCheck>();
        }
    }
}
