using NzbDrone.Common.Http;

namespace NzbDrone.Common.Cloud
{
    public interface IReadarrCloudRequestBuilder
    {
        IHttpRequestBuilderFactory Metadata { get; }
    }

    public class ReadarrCloudRequestBuilder : IReadarrCloudRequestBuilder
    {
        public ReadarrCloudRequestBuilder()
        {
            Metadata = new HttpRequestBuilder("https://api.bookinfo.pro/{route}")
                .CreateFactory();
        }

        public IHttpRequestBuilderFactory Metadata { get; }
    }
}
