using System;
using System.Collections;
using System.Globalization;
using UnityEngine;
using XRMonitoring.Core;
using XRMonitoring.Data;

namespace XRMonitoring.API
{
    public class AirQualityAPIManager : BaseApiManager
    {
        [Header("Endpoints")]
        [Tooltip("OpenWeather air-pollution endpoint.")]
        [SerializeField] private string airPollutionBaseUrl = "https://api.openweathermap.org/data/2.5/air_pollution";

        protected override string ApiName => "AirQuality";

        protected override IEnumerator PerformFetch(CityDefinition cityDefinition)
        {
            if (apiConfig == null)
            {
                PublishStatus(ConnectionState.Error, "Missing EnvironmentApiConfig.");
                yield break;
            }

            if (!apiConfig.HasValidApiKey())
            {
                PublishStatus(ConnectionState.Error, "OpenWeather API key is missing.");
                yield break;
            }

            var lat = cityDefinition.Latitude.ToString(CultureInfo.InvariantCulture);
            var lon = cityDefinition.Longitude.ToString(CultureInfo.InvariantCulture);
            var url = $"{airPollutionBaseUrl}?lat={lat}&lon={lon}&appid={apiConfig.OpenWeatherApiKey}";

            var wasSuccessful = false;
            var payload = string.Empty;
            var statusCode = 0L;
            var requestError = string.Empty;

            yield return ApiRequestRunner.GetJson(
                url,
                apiConfig.RequestTimeoutSeconds,
                apiConfig.MaxRetries,
                apiConfig.RetryDelaySeconds,
                (body, httpCode) =>
                {
                    wasSuccessful = true;
                    payload = body;
                    statusCode = httpCode;
                },
                (message, httpCode, errorBody) =>
                {
                    wasSuccessful = false;
                    requestError = string.IsNullOrWhiteSpace(errorBody)
                        ? message
                        : $"{message} | {TrimForStatus(errorBody)}";
                    statusCode = httpCode;
                });

            if (!wasSuccessful)
            {
                PublishStatus(ConnectionState.Error, $"Air-quality request failed: {requestError}", statusCode);
                yield break;
            }

            OpenWeatherAirPollutionResponse response;
            try
            {
                response = JsonUtility.FromJson<OpenWeatherAirPollutionResponse>(payload);
            }
            catch (Exception exception)
            {
                PublishStatus(ConnectionState.Error, $"Air-quality parse error: {exception.Message}", statusCode);
                yield break;
            }

            if (response == null || response.list == null || response.list.Length == 0 || response.list[0] == null)
            {
                PublishStatus(ConnectionState.Error, "Air-quality response missing required fields.", statusCode);
                yield break;
            }

            var first = response.list[0];
            var aqi = first.main != null ? first.main.aqi : 0;
            var pm25 = first.components != null ? first.components.pm2_5 : 0f;
            var pm10 = first.components != null ? first.components.pm10 : 0f;

            var telemetry = new AirQualityTelemetry
            {
                City = cityDefinition,
                AqiIndex = aqi,
                Pm25 = pm25,
                Pm10 = pm10,
                PollutionStatus = MapPollutionStatus(aqi),
                TimestampUtc = DateTime.UtcNow
            };

            eventBus.PublishAirQuality(telemetry);
            PublishStatus(ConnectionState.Success, "Air quality updated.", statusCode);
        }

        private static string TrimForStatus(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return string.Empty;
            }

            const int maxLength = 180;
            return value.Length <= maxLength ? value : value.Substring(0, maxLength) + "...";
        }

        private static PollutionStatus MapPollutionStatus(int aqi)
        {
            switch (aqi)
            {
                case 1:
                    return PollutionStatus.Good;
                case 2:
                    return PollutionStatus.Moderate;
                case 3:
                    return PollutionStatus.Poor;
                case 4:
                    return PollutionStatus.VeryPoor;
                default:
                    return PollutionStatus.Hazardous;
            }
        }
    }
}
