using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Common.Cache;
using NzbDrone.Common.EnvironmentInfo;
using NzbDrone.Core.Books;
using NzbDrone.Core.MediaCover;
using NzbDrone.Core.MetadataSource;
using NzbDrone.Test.Common;
using Readarr.Api.V1.Search;

namespace NzbDrone.Api.Test.SearchTests
{
    [TestFixture]
    public class SearchControllerFixture : TestBase<SearchController>
    {
        private const string CoverUrl = "https://covers.example.org/frankenstein.jpg";

        private Edition _edition;
        private Book _book;

        [SetUp]
        public void Setup()
        {
            Mocker.SetConstant<IAppFolderInfo>(new AppFolderInfo(Mocker.Resolve<IStartupContext>()));
            Mocker.SetConstant<ICacheManager>(new CacheManager());
            Mocker.SetConstant<IMediaCoverProxy>(Mocker.Resolve<MediaCoverProxy>());
            Mocker.SetConstant<IMapCoversToLocal>(Mocker.Resolve<MediaCoverService>());

            var metadata = new AuthorMetadata
            {
                ForeignAuthorId = "11139",
                Name = "Mary Shelley",
                Images = new List<MediaCover>()
            };

            _edition = new Edition
            {
                ForeignEditionId = "4836639",
                Title = "Frankenstein",
                Monitored = true,
                Images = new List<MediaCover> { new MediaCover(MediaCoverTypes.Cover, CoverUrl) }
            };

            _book = new Book
            {
                ForeignBookId = "3165",
                Title = "Frankenstein",
                AuthorMetadata = metadata,
                Author = new Author { Metadata = metadata },
                Editions = new List<Edition> { _edition },
                SeriesLinks = new List<SeriesBookLink>()
            };

            Mocker.GetMock<ISearchForNewEntity>()
                .Setup(s => s.SearchForNewEntity("author:11139"))
                .Returns(new List<object> { _book });
        }

        [Test]
        public void should_proxy_the_cover_of_a_book_without_changing_the_book()
        {
            var results = (List<SearchResource>)Subject.Search("author:11139");

            var cover = results.Single().Book.Images.Single();
            cover.Url.Should().StartWith("/MediaCoverProxy/");
            cover.RemoteUrl.Should().Be(CoverUrl);

            // The metadata source caches this book, and adding the author saves it from that cache.
            _edition.Images.Single().Url.Should().Be(CoverUrl);
        }

        [Test]
        public void should_return_a_book_with_no_monitored_edition()
        {
            _edition.Monitored = false;

            var results = (List<SearchResource>)Subject.Search("author:11139");

            var book = results.Single().Book;
            book.Title.Should().Be("Frankenstein");
            book.Editions.Single().ForeignEditionId.Should().Be("4836639");
        }
    }
}
