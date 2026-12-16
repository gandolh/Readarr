using System;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Update;

namespace NzbDrone.Core.Test.UpdateTests
{
    public class UpdatePackageProviderFixture : CoreTest<UpdatePackageProvider>
    {
        [Test]
        public void should_offer_no_update_even_when_version_is_old()
        {
            Subject.GetLatestUpdate("develop", new Version(0, 1)).Should().BeNull();
        }

        [Test]
        public void should_have_no_recent_updates()
        {
            Subject.GetRecentUpdates("develop", new Version(0, 1), null).Should().BeEmpty();
        }
    }
}
