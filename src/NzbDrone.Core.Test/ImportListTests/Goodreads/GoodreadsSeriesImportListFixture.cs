using System.Linq;
using System.Xml.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.ImportLists;
using NzbDrone.Core.ImportLists.Goodreads;
using NzbDrone.Core.MetadataSource;
using NzbDrone.Core.MetadataSource.Goodreads;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.ImportListTests.Goodreads
{
    [TestFixture]
    public class GoodreadsSeriesImportListFixture : CoreTest<GoodreadsSeriesImportList>
    {
        [SetUp]
        public void Setup()
        {
            Subject.Definition = new ImportListDefinition
            {
                Id = 1,
                Name = "Series",
                Settings = new GoodreadsSeriesImportListSettings { SeriesId = 42 }
            };
        }

        private static SeriesResource GivenPage(params (long WorkId, string Title)[] works)
        {
            var series = new SeriesResource();

            foreach (var (workId, title) in works)
            {
                var work = new WorkResource();
                work.Parse(new XElement(
                    "work",
                    new XElement("id", workId),
                    new XElement("original_title", title),
                    new XElement(
                        "best_book",
                        new XElement("id", workId * 10),
                        new XElement("title", title),
                        new XElement("author", new XElement("id", 5), new XElement("name", "Some Author")))));

                series.Works.Add(work);
            }

            return series;
        }

        private void GivenPageResult(int page, SeriesResource series)
        {
            Mocker.GetMock<IProvideSeriesInfo>()
                  .Setup(s => s.GetSeriesInfo(42, page, It.IsAny<bool>()))
                  .Returns(series);
        }

        [Test]
        public void should_fetch_every_page_until_one_comes_back_empty()
        {
            GivenPageResult(1, GivenPage((1, "One"), (2, "Two")));
            GivenPageResult(2, GivenPage((3, "Three")));
            GivenPageResult(3, GivenPage());

            var items = Subject.Fetch();

            items.Select(i => i.Book).Should().Equal("One", "Two", "Three");
            items.Select(i => i.EditionGoodreadsId).Should().Equal("10", "20", "30");

            Mocker.GetMock<IProvideSeriesInfo>()
                  .Verify(s => s.GetSeriesInfo(42, 4, It.IsAny<bool>()), Times.Never());
        }

        [Test]
        public void should_return_nothing_for_an_empty_series()
        {
            GivenPageResult(1, GivenPage());

            Subject.Fetch().Should().BeEmpty();
        }
    }
}
