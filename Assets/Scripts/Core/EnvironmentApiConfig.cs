using System;
using System.Collections.Generic;
using UnityEngine;
using XRMonitoring.Data;

namespace XRMonitoring.Core
{
    [CreateAssetMenu(fileName = "EnvironmentApiConfig", menuName = "XR Monitoring/Environment API Config")]
    public class EnvironmentApiConfig : ScriptableObject
    {
        [Header("OpenWeather")]
        [Tooltip("API key from https://openweathermap.org/ . Used for weather and air quality endpoints.")]
        [SerializeField] private string openWeatherApiKey = string.Empty;

        [Header("Polling")]
        [Tooltip("Auto refresh cadence in seconds. Keep this >= 20 for free-tier APIs.")]
        [SerializeField] private float refreshIntervalSeconds = 60f;
        [Tooltip("HTTP timeout in seconds for each request.")]
        [SerializeField] private int requestTimeoutSeconds = 10;
        [Tooltip("Number of retry attempts after the first failed request.")]
        [SerializeField] private int maxRetries = 2;
        [Tooltip("Base delay in seconds between retries (uses linear backoff).")]
        [SerializeField] private float retryDelaySeconds = 1.5f;

        [Header("City Catalog")]
        [Tooltip("Available cities for dashboard selection.")]
        [SerializeField] private List<CityDefinition> cities = new List<CityDefinition>
        {
            new CityDefinition("Bangalore", 12.9716f, 77.5946f, "Asia/Kolkata"),
            new CityDefinition("Chennai", 13.0827f, 80.2707f, "Asia/Kolkata"),
            new CityDefinition("Delhi", 28.6139f, 77.2090f, "Asia/Kolkata"),
            new CityDefinition("Tokyo", 35.6762f, 139.6503f, "Asia/Tokyo"),
            new CityDefinition("London", 51.5072f, -0.1276f, "Europe/London")
        };

        public string OpenWeatherApiKey => openWeatherApiKey;
        public float RefreshIntervalSeconds => Mathf.Max(5f, refreshIntervalSeconds);
        public int RequestTimeoutSeconds => Mathf.Max(3, requestTimeoutSeconds);
        public int MaxRetries => Mathf.Clamp(maxRetries, 0, 5);
        public float RetryDelaySeconds => Mathf.Max(0.25f, retryDelaySeconds);
        public IReadOnlyList<CityDefinition> Cities => cities;
        public CityDefinition DefaultCity => cities != null && cities.Count > 0 ? cities[0] : null;

        public bool HasValidApiKey()
        {
            return !string.IsNullOrWhiteSpace(openWeatherApiKey);
        }

        public bool TryGetCity(string cityName, out CityDefinition cityDefinition)
        {
            cityDefinition = null;
            if (string.IsNullOrWhiteSpace(cityName) || cities == null)
            {
                return false;
            }

            for (var i = 0; i < cities.Count; i++)
            {
                if (cities[i] == null || string.IsNullOrWhiteSpace(cities[i].Name))
                {
                    continue;
                }

                if (string.Equals(cities[i].Name, cityName, StringComparison.OrdinalIgnoreCase))
                {
                    cityDefinition = cities[i];
                    return true;
                }
            }

            return false;
        }
    }
}
