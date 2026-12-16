using System.Net;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Http;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.HealthCheck.Checks;
using NzbDrone.Core.Localization;
using NzbDrone.Core.MetadataSource;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.HealthCheck.Checks
{
    [TestFixture]
    public class ProxyCheckFixture : CoreTest<ProxyCheck>
    {
        private HttpRequest _request;

        [SetUp]
        public void Setup()
        {
            _request = null;

            Mocker.GetMock<IMetadataRequestBuilder>()
                  .Setup(s => s.GetRequestBuilder())
                  .Returns(new HttpRequestBuilder("https://metadata.example/{route}").CreateFactory());

            Mocker.GetMock<IConfigService>().SetupGet(s => s.ProxyEnabled).Returns(true);
            Mocker.GetMock<IConfigService>().SetupGet(s => s.ProxyHostname).Returns("127.0.0.1");

            Mocker.GetMock<ILocalizationService>()
                  .Setup(s => s.GetLocalizedString(It.IsAny<string>()))
                  .Returns("localized");
        }

        private void GivenResponse(HttpStatusCode statusCode)
        {
            Mocker.GetMock<IHttpClient>()
                  .Setup(s => s.Execute(It.IsAny<HttpRequest>()))
                  .Returns<HttpRequest>(r =>
                  {
                      _request = r;
                      return new HttpResponse(r, new HttpHeader(), new byte[0], statusCode);
                  });
        }

        [Test]
        public void should_return_error_on_a_400_response()
        {
            GivenResponse(HttpStatusCode.BadRequest);

            Subject.Check().ShouldBeError();
            ExceptionVerification.ExpectedErrors(1);
        }

        [TestCase(HttpStatusCode.OK)]
        [TestCase(HttpStatusCode.Forbidden)]
        [TestCase(HttpStatusCode.NotFound)]
        public void should_ignore_other_responses(HttpStatusCode statusCode)
        {
            GivenResponse(statusCode);

            Subject.Check().ShouldBeOk();
        }

        [Test]
        public void should_test_the_proxy_against_the_metadata_server()
        {
            GivenResponse(HttpStatusCode.OK);

            Subject.Check();

            _request.Url.Host.Should().Be("metadata.example");
            _request.Url.ToString().Should().NotContain("servarr.com");

            // The real client throws on an error status unless this is set, and only a 400 should fail the check.
            _request.SuppressHttpError.Should().BeTrue();
        }

        [Test]
        public void should_not_send_a_request_when_the_proxy_is_disabled()
        {
            Mocker.GetMock<IConfigService>().SetupGet(s => s.ProxyEnabled).Returns(false);

            Subject.Check().ShouldBeOk();

            Mocker.GetMock<IHttpClient>().Verify(s => s.Execute(It.IsAny<HttpRequest>()), Times.Never());
        }
    }
}
