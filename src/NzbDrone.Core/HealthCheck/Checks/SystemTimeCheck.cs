using System;
using System.Globalization;
using NLog;
using NzbDrone.Common.Http;
using NzbDrone.Core.Localization;
using NzbDrone.Core.MetadataSource;

namespace NzbDrone.Core.HealthCheck.Checks
{
    public class SystemTimeCheck : HealthCheckBase
    {
        private readonly IHttpClient _client;
        private readonly IMetadataRequestBuilder _metadataRequestBuilder;
        private readonly Logger _logger;

        public SystemTimeCheck(IHttpClient client, IMetadataRequestBuilder metadataRequestBuilder, ILocalizationService localizationService, Logger logger)
            : base(localizationService)
        {
            _client = client;
            _metadataRequestBuilder = metadataRequestBuilder;
            _logger = logger;
        }

        public override HealthCheck Check()
        {
            var serverTime = GetServerTime();

            // Without a server time there is nothing to compare, and a clock check must not fail because the network is down.
            if (serverTime == null)
            {
                return new HealthCheck(GetType());
            }

            var systemTime = DateTime.UtcNow;

            // +/- more than 1 day
            if (Math.Abs(serverTime.Value.Subtract(systemTime).TotalDays) >= 1)
            {
                _logger.Error("System time mismatch. SystemTime: {0} Expected Time: {1}. Update system time", systemTime, serverTime.Value);
                return new HealthCheck(GetType(), HealthCheckResult.Error, _localizationService.GetLocalizedString("SystemTimeCheckMessage"), "#system-time-off");
            }

            return new HealthCheck(GetType());
        }

        private DateTime? GetServerTime()
        {
            try
            {
                // Any answer carries the server's clock in its Date header, so errors are fine here.
                var request = _metadataRequestBuilder.GetRequestBuilder().Create()
                                                     .SetSegment("route", "")
                                                     .Build();
                request.SuppressHttpError = true;

                var response = _client.Execute(request);
                var date = response.Headers.GetSingleValue("Date");

                if (date != null && DateTimeOffset.TryParse(date, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var parsed))
                {
                    return parsed.UtcDateTime;
                }
            }
            catch (Exception ex)
            {
                _logger.Debug(ex, "Could not get the server time, skipping the system time check");
            }

            return null;
        }
    }
}
