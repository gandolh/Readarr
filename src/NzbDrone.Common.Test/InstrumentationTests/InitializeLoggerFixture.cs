using System.Linq;
using FluentAssertions;
using NLog;
using NLog.Config;
using NUnit.Framework;
using NzbDrone.Common.Instrumentation;
using NzbDrone.Common.Instrumentation.Sentry;
using NzbDrone.Test.Common;

namespace NzbDrone.Common.Test.InstrumentationTests
{
    [TestFixture]
    public class InitializeLoggerFixture : TestBase<InitializeLogger>
    {
        [Test]
        public void should_not_throw_when_no_sentry_target_is_configured()
        {
            var original = LogManager.Configuration;

            try
            {
                LogManager.Configuration = new LoggingConfiguration();
                LogManager.Configuration.AllTargets.OfType<SentryTarget>().Should().BeEmpty();

                Subject.Invoking(s => s.Initialize()).Should().NotThrow();
            }
            finally
            {
                LogManager.Configuration = original;
            }
        }
    }
}
