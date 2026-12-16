using System;
using System.Globalization;
using System.Net;
using System.Net.Http;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Http;
using NzbDrone.Core.HealthCheck.Checks;
using NzbDrone.Core.Localization;
using NzbDrone.Core.MetadataSource;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.HealthCheck.Checks
{
    [TestFixture]
    public class SystemTimeCheckFixture : CoreTest<SystemTimeCheck>
    {
        private HttpRequest _request;

        [SetUp]
        public void Setup()
        {
            _request = null;

            Mocker.GetMock<IMetadataRequestBuilder>()
                  .Setup(s => s.GetRequestBuilder())
                  .Returns(new HttpRequestBuilder("https://metadata.example/{route}").CreateFactory());

            Mocker.GetMock<ILocalizationService>()
                  .Setup(s => s.GetLocalizedString(It.IsAny<string>()))
                  .Returns("System time is off by more than 1 day. Scheduled tasks may not run correctly until the time is corrected");
        }

        private void GivenServerTime(DateTime dateTime, HttpStatusCode statusCode = HttpStatusCode.OK)
        {
            var headers = new HttpHeader();
            headers.Add("Date", dateTime.ToString("R", CultureInfo.InvariantCulture));

            Mocker.GetMock<IHttpClient>()
                  .Setup(s => s.Execute(It.IsAny<HttpRequest>()))
                  .Returns<HttpRequest>(r =>
                  {
                      _request = r;
                      return new HttpResponse(r, headers, new byte[0], statusCode);
                  });
        }

        [Test]
        public void should_not_return_error_when_system_time_is_close_to_server_time()
        {
            GivenServerTime(DateTime.UtcNow);

            Subject.Check().ShouldBeOk();
        }

        [Test]
        public void should_return_error_when_system_time_is_more_than_one_day_from_server_time()
        {
            GivenServerTime(DateTime.UtcNow.AddDays(2));

            Subject.Check().ShouldBeError();
            ExceptionVerification.ExpectedErrors(1);
        }

        [Test]
        public void should_return_error_when_system_time_is_more_than_one_day_behind_server_time()
        {
            GivenServerTime(DateTime.UtcNow.AddDays(-2));

            Subject.Check().ShouldBeError();
            ExceptionVerification.ExpectedErrors(1);
        }

        [Test]
        public void should_read_the_date_from_an_error_response()
        {
            GivenServerTime(DateTime.UtcNow.AddDays(2), HttpStatusCode.Forbidden);

            Subject.Check().ShouldBeError();
            ExceptionVerification.ExpectedErrors(1);
        }

        [Test]
        public void should_not_return_error_when_the_request_fails()
        {
            Mocker.GetMock<IHttpClient>()
                  .Setup(s => s.Execute(It.IsAny<HttpRequest>()))
                  .Throws(new HttpRequestException("network is down"));

            Subject.Check().ShouldBeOk();
        }

        [Test]
        public void should_not_return_error_when_the_response_has_no_date_header()
        {
            Mocker.GetMock<IHttpClient>()
                  .Setup(s => s.Execute(It.IsAny<HttpRequest>()))
                  .Returns<HttpRequest>(r => new HttpResponse(r, new HttpHeader(), new byte[0]));

            Subject.Check().ShouldBeOk();
        }

        [Test]
        public void should_only_call_the_metadata_server()
        {
            GivenServerTime(DateTime.UtcNow);

            Subject.Check();

            _request.Url.Host.Should().Be("metadata.example");
            _request.Url.ToString().Should().NotContain("servarr.com");

            // The real client throws on an error status unless this is set, and the Date header is still wanted then.
            _request.SuppressHttpError.Should().BeTrue();
        }
    }
}
