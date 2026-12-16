using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.HealthCheck;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.HealthCheck
{
    [TestFixture]
    public class ServerSideNotificationServiceFixture : CoreTest<ServerSideNotificationService>
    {
        [Test]
        public void should_return_no_server_checks()
        {
            Subject.GetServerChecks().Should().BeEmpty();
        }
    }
}
