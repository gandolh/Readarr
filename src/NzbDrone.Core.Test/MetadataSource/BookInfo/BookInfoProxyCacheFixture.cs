using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Text.Json;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Http;
using NzbDrone.Core.Books;
using NzbDrone.Core.Http;
using NzbDrone.Core.MetadataSource;
using NzbDrone.Core.MetadataSource.BookInfo;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.MetadataSource.Goodreads
{
    [TestFixture]
    public class BookInfoProxyCacheFixture : CoreTest<BookInfoProxy>
    {
        private const string AuthorId = "1";

        private AuthorResource _author;

        [SetUp]
        public void Setup()
        {
            _author = new AuthorResource
            {
                ForeignId = 1,
                Name = "Mira Tallow",
                Works = new List<WorkResource>
                {
                    GivenWork(11, "The Paper Lighthouse", GivenEdition(111, 100), GivenEdition(112, 10)),
                    GivenWork(12, "A Clock for the Sea", GivenEdition(121, 100), GivenEdition(122, 10)),
                    GivenWork(13, "Letters from the Salt Road", GivenEdition(131, 100))
                },
                Series = new List<SeriesResource>
                {
                    new SeriesResource
                    {
                        ForeignId = 5,
                        Title = "The Salt Coast",
                        LinkItems = new List<SeriesWorkLinkResource>
                        {
                            new SeriesWorkLinkResource { ForeignWorkId = 11, PositionInSeries = "1", SeriesPosition = 1, Primary = true },
                            new SeriesWorkLinkResource { ForeignWorkId = 12, PositionInSeries = "2", SeriesPosition = 2, Primary = true }
                        }
                    }
                }
            };

            _author.Works[0].Genres = new List<string> { "fantasy" };
            _author.Works[0].RelatedWorks = new List<int> { 12 };

            Mocker.GetMock<IMetadataRequestBuilder>()
                .Setup(x => x.GetRequestBuilder())
                .Returns(new HttpRequestBuilder("http://localhost/{route}").CreateFactory());

            GivenServerAnswers(JsonSerializer.Serialize(_author), HttpStatusCode.OK);
        }

        private static WorkResource GivenWork(int id, string title, params BookResource[] editions)
        {
            return new WorkResource { ForeignId = id, Title = title, Books = editions.ToList() };
        }

        private static BookResource GivenEdition(int id, int ratingCount)
        {
            return new BookResource
            {
                ForeignId = id,
                Title = $"Edition {id}",
                RatingCount = ratingCount,
                AverageRating = 4,
                Contributors = new List<ContributorResource> { new ContributorResource { ForeignId = 1 } }
            };
        }

        private void GivenServerAnswers(string content, HttpStatusCode statusCode)
        {
            Mocker.GetMock<ICachedHttpResponseService>()
                .Setup(x => x.Get(It.IsAny<HttpRequest>(), It.IsAny<bool>(), It.IsAny<TimeSpan>()))
                .Returns((HttpRequest request, bool useCache, TimeSpan ttl) => new HttpResponse(request, new HttpHeader(), content, statusCode));
        }

        private void GivenBookInLibrary(string foreignBookId, string chosenEditionId)
        {
            Mocker.GetMock<IBookService>()
                .Setup(x => x.FindById(foreignBookId))
                .Returns(new Book { Id = 7, ForeignBookId = foreignBookId });

            Mocker.GetMock<IEditionService>()
                .Setup(x => x.GetEditionsByBook(7))
                .Returns(new List<Edition> { new Edition { ForeignEditionId = chosenEditionId, Monitored = true } });
        }

        private static List<string> ChosenEditions(IEnumerable<Book> books)
        {
            return books.SelectMany(x => x.Editions.Value).Where(x => x.Monitored).Select(x => x.ForeignEditionId).ToList();
        }

        [Test]
        public void should_give_each_caller_its_own_author()
        {
            var first = Subject.GetAuthorInfo(AuthorId);
            var second = Subject.GetAuthorInfo(AuthorId);

            second.Should().NotBeSameAs(first);
            second.Metadata.Value.Should().NotBeSameAs(first.Metadata.Value);
            second.Series.Value.Single().Should().NotBeSameAs(first.Series.Value.Single());

            for (var i = 0; i < 3; i++)
            {
                second.Books.Value[i].Should().NotBeSameAs(first.Books.Value[i]);
                second.Books.Value[i].Editions.Value[0].Should().NotBeSameAs(first.Books.Value[i].Editions.Value[0]);
            }
        }

        [Test]
        public void should_keep_all_books_when_an_earlier_caller_replaced_the_book_list()
        {
            var first = Subject.GetAuthorInfo(AuthorId);
            first.Books = new List<Book> { first.Books.Value[0] };

            var second = Subject.GetAuthorInfo(AuthorId);

            second.Books.Value.Select(x => x.ForeignBookId).Should().Equal("11", "12", "13");
        }

        [Test]
        public void should_keep_genres_and_related_books_when_an_earlier_caller_changed_them()
        {
            var first = Subject.GetAuthorInfo(AuthorId).Books.Value[0];
            first.Genres.Add("history");
            first.RelatedBooks.Clear();

            var second = Subject.GetAuthorInfo(AuthorId).Books.Value[0];

            second.Genres.Should().Equal("fantasy");
            second.RelatedBooks.Should().Equal(12);
        }

        [Test]
        public void should_keep_chosen_editions_after_a_search_with_a_book_in_the_library()
        {
            GivenBookInLibrary("11", "112");

            var found = Subject.SearchForNewBook("author:1", null);
            var author = Subject.GetAuthorInfo(AuthorId);

            ChosenEditions(found).Should().Equal("112", "121", "131");
            ChosenEditions(author.Books.Value).Should().Equal("111", "121", "131");
        }

        [Test]
        public void should_keep_chosen_editions_after_a_search_for_one_edition()
        {
            var headers = new HttpHeader { { "Location", "http://localhost/author/1" } };

            Mocker.GetMock<IHttpClient>()
                .Setup(x => x.Get(It.IsAny<HttpRequest>()))
                .Returns((HttpRequest request) => new HttpResponse(request, headers, string.Empty, HttpStatusCode.Redirect));

            var found = Subject.SearchForNewBook("edition:112", null, false);
            var author = Subject.GetAuthorInfo(AuthorId);

            ChosenEditions(found).Should().Equal("112");
            ChosenEditions(author.Books.Value).Should().Equal("111", "121", "131");
        }

        [Test]
        public void should_answer_a_second_lookup_without_the_server()
        {
            Subject.GetAuthorInfo(AuthorId);

            GivenServerAnswers(string.Empty, HttpStatusCode.InternalServerError);

            Subject.GetAuthorInfo(AuthorId).Books.Value.Should().HaveCount(3);
        }

        [Test]
        public void should_ask_the_server_again_when_the_cache_is_not_wanted()
        {
            Subject.GetAuthorInfo(AuthorId);

            _author.Name = "Mira Tallow-Reed";
            GivenServerAnswers(JsonSerializer.Serialize(_author), HttpStatusCode.OK);

            Subject.GetAuthorInfo(AuthorId, false).Name.Should().Be("Mira Tallow-Reed");
        }
    }
}
