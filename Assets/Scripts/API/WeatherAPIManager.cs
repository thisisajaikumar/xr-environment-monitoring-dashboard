using System;
using System.Collections;
using System.Globalization;
using UnityEngine;
using XRMonitoring.Core;
using XRMonitoring.Data;

namespace XRMonitoring.API
{
    public class WeatherAPIManager : BaseApiManager
    {
        [Header("Endpoints")]
        [Tooltip("OpenWeather current-weather endpoint.")]
        [SerializeField] private string weatherBaseUrl = "https://api.openweathermap.org/data/2.5/weather";

        protected override string ApiName => "Weather";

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
            var url = $"{weatherBaseUrl}?lat={lat}&lon={lon}&appid={apiConfig.OpenWeatherApiKey}&units=metric";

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
                PublishStatus(ConnectionState.Error, $"Weather request failed: {requestError}", statusCode);
                yield break;
            }

            OpenWeatherCurrentResponse response;
            try
            {
                response = JsonUtility.FromJson<OpenWeatherCurrentResponse>(payload);
            }
            catch (Exception exception)
            {
                PublishStatus(ConnectionState.Error, $"Weather parse error: {exception.Message}", statusCode);
                yield break;
            }

            if (response == null || response.main == null || response.wind == null)
            {
                PublishStatus(ConnectionState.Error, "Weather response missing required fields.", statusCode);
                yield break;
            }

            var telemetry = new WeatherTelemetry
            {
                City = cityDefinition,
                TemperatureC = response.main.temp,
                FeelsLikeC = response.main.feels_like,
                HumidityPercent = response.main.humidity,
                WindSpeedMetersPerSecond = response.wind.speed,
                PressureHPa = response.main.pressure,
                VisibilityKm = response.visibility > 0 ? response.visibility / 1000f : 0f,
                CloudCoveragePercent = response.clouds != null ? response.clouds.all : 0,
                Condition = response.weather != null && response.weather.Length > 0 ? response.weather[0].main : "N/A",
                ConditionDescription = response.weather != null && response.weather.Length > 0 ? response.weather[0].description : "N/A",
                TimestampUtc = DateTime.UtcNow
            };

            eventBus.PublishWeather(telemetry);
            PublishStatus(ConnectionState.Success, "Weather updated.", statusCode);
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
    }
}
