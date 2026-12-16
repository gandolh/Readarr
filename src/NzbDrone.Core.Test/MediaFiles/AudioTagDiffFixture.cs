using System;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.MediaFiles
{
    [TestFixture]
    public class AudioTagDiffFixture : CoreTest
    {
        private static AudioTag GivenTag(DateTime? originalReleaseDate)
        {
            return new AudioTag
            {
                Performers = new string[0],
                BookAuthors = new string[0],
                Genres = new string[0],
                OriginalReleaseDate = originalReleaseDate
            };
        }

        [Test]
        public void should_report_removed_original_release_date_on_a_first_of_january_date()
        {
            var current = GivenTag(new DateTime(2020, 1, 1));
            var updated = GivenTag(null);

            var diff = current.Diff(updated);

            diff.Should().ContainKey("Original Release Date");
            diff["Original Release Date"].Item1.Should().Be("2020-01-01");
            diff["Original Release Date"].Item2.Should().BeNull();
        }

        [Test]
        public void should_report_added_original_release_date()
        {
            var current = GivenTag(null);
            var updated = GivenTag(new DateTime(2020, 5, 17));

            var diff = current.Diff(updated);

            diff["Original Release Date"].Item1.Should().BeNull();
            diff["Original Release Date"].Item2.Should().Be("2020-05-17");
        }

        [Test]
        public void should_report_only_the_year_when_both_dates_are_a_first_of_january()
        {
            var current = GivenTag(new DateTime(2020, 1, 1));
            var updated = GivenTag(new DateTime(2021, 1, 1));

            var diff = current.Diff(updated);

            diff.Should().ContainKey("Original Year");
            diff["Original Year"].Item1.Should().Be("2020");
            diff["Original Year"].Item2.Should().Be("2021");
            diff.Should().NotContainKey("Original Release Date");
        }
    }
}
