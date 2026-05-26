using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using XRMonitoring.Core;
using XRMonitoring.Data;
using XRMonitoring.Systems;
using XRMonitoring.Utilities;

namespace XRMonitoring.UI
{
    public class MonitoringDashboardController : MonoBehaviour
    {
        [Header("Dependencies")]
        [SerializeField] private MonitoringEventBus eventBus;
        [SerializeField] private EnvironmentApiConfig apiConfig;
        [SerializeField] private AlertSystem alertSystem;

        [Header("Top Left - Weather")]
        [SerializeField] private TMP_Text cityText;
        [SerializeField] private TMP_Text conditionText;
        [SerializeField] private TMP_Text temperatureText;
        [SerializeField] private TMP_Text humidityText;
        [SerializeField] private TMP_Text windText;
        [SerializeField] private Image weatherStatusLamp;

        [Header("Top Center - Analytics")]
        [SerializeField] private TMP_Text pressureText;
        [SerializeField] private TMP_Text visibilityText;
        [SerializeField] private TMP_Text feelsLikeText;
        [SerializeField] private TMP_Text extraTelemetryText;
        [SerializeField] private Image analyticsStatusLamp;

        [Header("Top Right - Alerts & AQI")]
        [SerializeField] private TMP_Text aqiText;
        [SerializeField] private TMP_Text pm25Text;
        [SerializeField] private TMP_Text pm10Text;
        [SerializeField] private TMP_Text pollutionStatusText;
        [SerializeField] private TMP_Text warningStateText;
        [SerializeField] private Image airQualityStatusLamp;
        [SerializeField] private Image alertsStatusLamp;

        [Header("Connection Status")]
        [SerializeField] private TMP_Text weatherApiStatusText;
        [SerializeField] private TMP_Text airApiStatusText;
        [SerializeField] private GameObject loadingIndicatorRoot;

        [Header("Status Icons")]
        [SerializeField] private Sprite clearSkySprite;
        [SerializeField] private Sprite cloudySprite;
        [SerializeField] private Sprite rainSprite;
        [SerializeField] private Sprite thunderSprite;
        [SerializeField] private Sprite snowSprite;
        [SerializeField] private Sprite mistSprite;
        [SerializeField] private Sprite defaultSprite;
        [SerializeField] private bool pulseCriticalAlertPanel = true;

        [Header("Animation")]
        [Tooltip("UI value interpolation duration in seconds.")]
        [SerializeField] private float telemetryAnimationDuration = 0.35f;
        [Tooltip("If enabled, auto-refreshes data in interval from config.")]
        [SerializeField] private bool enableAutoRefresh = true;

        private readonly Dictionary<string, ApiStatusInfo> apiStatuses = new Dictionary<string, ApiStatusInfo>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, float> numericSnapshots = new Dictionary<string, float>(16);
        private readonly Dictionary<string, Coroutine> animationCoroutines = new Dictionary<string, Coroutine>(16);

        private Coroutine autoRefreshCoroutine;
        private Coroutine alertPulseCoroutine;
        private AlertSeverity latestAlertSeverity = AlertSeverity.None;

        private void OnEnable()
        {
            if (eventBus == null || apiConfig == null)
            {
                Debug.LogError($"{nameof(MonitoringDashboardController)} is missing required references.");
                enabled = false;
                return;
            }

            eventBus.WeatherUpdated += HandleWeatherUpdated;
            eventBus.AirQualityUpdated += HandleAirUpdated;
            eventBus.ApiStatusUpdated += HandleApiStatusUpdated;
            eventBus.AlertsUpdated += HandleAlertsUpdated;
        }

        private void Start()
        {
            if (ShouldAssignDefaultCity(eventBus.CurrentCity) && apiConfig.DefaultCity != null)
            {
                eventBus.SetCity(apiConfig.DefaultCity);
            }

            if (enableAutoRefresh)
            {
                autoRefreshCoroutine = StartCoroutine(AutoRefreshRoutine());
            }

            eventBus.RequestRefresh(true);
        }

        private static bool ShouldAssignDefaultCity(CityDefinition city)
        {
            if (city == null)
            {
                return true;
            }

            return string.IsNullOrWhiteSpace(city.Name);
        }

        private void OnDisable()
        {
            if (eventBus != null)
            {
                eventBus.WeatherUpdated -= HandleWeatherUpdated;
                eventBus.AirQualityUpdated -= HandleAirUpdated;
                eventBus.ApiStatusUpdated -= HandleApiStatusUpdated;
                eventBus.AlertsUpdated -= HandleAlertsUpdated;
            }

            if (autoRefreshCoroutine != null)
            {
                StopCoroutine(autoRefreshCoroutine);
                autoRefreshCoroutine = null;
            }

            if (alertPulseCoroutine != null)
            {
                StopCoroutine(alertPulseCoroutine);
                alertPulseCoroutine = null;
            }
        }

        public void SelectCityByName(string cityName)
        {
            if (apiConfig.TryGetCity(cityName, out var city))
            {
                eventBus.SetCity(city);
                eventBus.RequestRefresh(true);
                return;
            }

            Debug.LogWarning($"City '{cityName}' is not configured in EnvironmentApiConfig.");
        }

        public void SelectNextCity()
        {
            SelectCityByOffset(1);
        }

        public void SelectPreviousCity()
        {
            SelectCityByOffset(-1);
        }

        public void RefreshNow()
        {
            eventBus.RequestRefresh(true);
        }

        public void TriggerManualAlert()
        {
            if (alertSystem != null)
            {
                alertSystem.SimulateManualAlert();
            }
        }

        private IEnumerator AutoRefreshRoutine()
        {
            while (true)
            {
                yield return new WaitForSeconds(apiConfig.RefreshIntervalSeconds);
                eventBus.RequestRefresh(false);
            }
        }

        private void SelectCityByOffset(int offset)
        {
            var cities = apiConfig.Cities;
            if (cities == null || cities.Count == 0)
            {
                Debug.LogWarning("No cities configured in EnvironmentApiConfig.");
                return;
            }

            var currentIndex = FindCurrentCityIndex(cities);
            if (currentIndex < 0)
            {
                currentIndex = 0;
            }

            var nextIndex = (currentIndex + offset + cities.Count) % cities.Count;
            var nextCity = cities[nextIndex];
            if (nextCity == null || string.IsNullOrWhiteSpace(nextCity.Name))
            {
                Debug.LogWarning($"City at index {nextIndex} is invalid.");
                return;
            }

            eventBus.SetCity(nextCity);
            eventBus.RequestRefresh(true);
        }

        private int FindCurrentCityIndex(IReadOnlyList<CityDefinition> cities)
        {
            var currentCityName = eventBus.CurrentCity != null ? eventBus.CurrentCity.Name : string.Empty;
            if (string.IsNullOrWhiteSpace(currentCityName))
            {
                return -1;
            }

            for (var i = 0; i < cities.Count; i++)
            {
                if (cities[i] != null && string.Equals(cities[i].Name, currentCityName, StringComparison.OrdinalIgnoreCase))
                {
                    return i;
                }
            }

            return -1;
        }

        private void HandleWeatherUpdated(WeatherTelemetry telemetry)
        {
            if (telemetry == null)
            {
                return;
            }

            SetText(cityText, FormatLabeledValue("City", telemetry.City != null ? telemetry.City.Name : "N/A"));
            SetText(conditionText, FormatLabeledValue("Condition", string.IsNullOrWhiteSpace(telemetry.Condition) ? "N/A" : telemetry.Condition));
            AnimateNumericText("temp", temperatureText, telemetry.TemperatureC, "F1", " C", "Temperature");
            AnimateNumericText("humidity", humidityText, telemetry.HumidityPercent, "F0", " %", "Humidity");
            AnimateNumericText("wind", windText, telemetry.WindSpeedMetersPerSecond, "F1", " m/s", "Wind");

            AnimateNumericText("pressure", pressureText, telemetry.PressureHPa, "F0", " hPa", "Pressure");
            AnimateNumericText("visibility", visibilityText, telemetry.VisibilityKm, "F1", " km", "Visibility");
            AnimateNumericText("feelsLike", feelsLikeText, telemetry.FeelsLikeC, "F1", " C", "Feels Like");
            SetText(extraTelemetryText, FormatLabeledValue("Cloud Cover", $"{telemetry.CloudCoveragePercent}%"));

            UpdateWeatherIcon(telemetry.Condition);
        }

        private void HandleAirUpdated(AirQualityTelemetry telemetry)
        {
            if (telemetry == null)
            {
                return;
            }

            AnimateNumericText("aqi", aqiText, telemetry.AqiIndex, "F0", string.Empty, "AQI");
            AnimateNumericText("pm25", pm25Text, telemetry.Pm25, "F1", " ug/m3", "PM2.5");
            AnimateNumericText("pm10", pm10Text, telemetry.Pm10, "F1", " ug/m3", "PM10");

            SetText(pollutionStatusText, FormatLabeledValue("Pollution Status", telemetry.PollutionStatus.ToString()));
            if (pollutionStatusText != null)
            {
                pollutionStatusText.color = ColorPaletteUtility.ForPollution(telemetry.PollutionStatus);
            }

            if (airQualityStatusLamp != null)
            {
                airQualityStatusLamp.color = ColorPaletteUtility.ForPollution(telemetry.PollutionStatus);
            }
        }

        private void HandleAlertsUpdated(IReadOnlyList<AlertMessage> alerts, AlertSeverity highestSeverity)
        {
            if (alerts == null || alerts.Count == 0)
            {
                return;
            }

            var first = alerts[0];
            var summary = $"{first.Title}: {first.Description}";
            summary = FormatLabeledValue("Alert", summary);
            SetText(warningStateText, summary);

            var severityColor = ColorPaletteUtility.ForAlertSeverity(highestSeverity);
            if (warningStateText != null)
            {
                warningStateText.color = severityColor;
            }

            if (alertsStatusLamp != null)
            {
                alertsStatusLamp.color = severityColor;
            }

            latestAlertSeverity = highestSeverity;
            UpdateAlertPulseState();
        }

        private void HandleApiStatusUpdated(ApiStatusInfo statusInfo)
        {
            if (statusInfo == null || string.IsNullOrWhiteSpace(statusInfo.ApiName))
            {
                return;
            }

            apiStatuses[statusInfo.ApiName] = statusInfo;

            switch (statusInfo.ApiName)
            {
                case "Weather":
                    UpdateStatusText(weatherApiStatusText, statusInfo);
                    break;
                case "AirQuality":
                    UpdateStatusText(airApiStatusText, statusInfo);
                    if (airQualityStatusLamp != null)
                    {
                        airQualityStatusLamp.color = ColorPaletteUtility.ForConnection(statusInfo.ConnectionState);
                    }
                    break;
            }

            UpdateLoadingIndicator();
        }

        private void UpdateLoadingIndicator()
        {
            var anyLoading = false;
            foreach (var pair in apiStatuses)
            {
                if (pair.Value != null && pair.Value.ConnectionState == ConnectionState.Loading)
                {
                    anyLoading = true;
                    break;
                }
            }

            if (loadingIndicatorRoot != null)
            {
                loadingIndicatorRoot.SetActive(anyLoading);
            }
        }

        private void UpdateStatusText(TMP_Text target, ApiStatusInfo info)
        {
            if (target == null || info == null)
            {
                return;
            }

            var message = string.IsNullOrWhiteSpace(info.Message) ? "No details." : info.Message;
            target.text = $"{info.ApiName}: {info.ConnectionState} ({info.HttpStatusCode})\n{message}";
            target.color = ColorPaletteUtility.ForConnection(info.ConnectionState);
        }

        private void AnimateNumericText(string key, TMP_Text target, float destination, string numberFormat, string suffix, string label)
        {
            if (target == null)
            {
                return;
            }

            if (!numericSnapshots.TryGetValue(key, out var origin))
            {
                origin = destination;
            }

            numericSnapshots[key] = destination;

            if (animationCoroutines.TryGetValue(key, out var active) && active != null)
            {
                StopCoroutine(active);
            }

            animationCoroutines[key] = StartCoroutine(AnimateNumericRoutine(target, origin, destination, numberFormat, suffix, label));
        }

        private IEnumerator AnimateNumericRoutine(TMP_Text target, float origin, float destination, string numberFormat, string suffix, string label)
        {
            var duration = Mathf.Max(0.05f, telemetryAnimationDuration);
            var elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                var t = Mathf.Clamp01(elapsed / duration);
                var value = Mathf.Lerp(origin, destination, t);
                target.text = FormatLabeledValue(label, value.ToString(numberFormat) + suffix);
                yield return null;
            }

            target.text = FormatLabeledValue(label, destination.ToString(numberFormat) + suffix);
        }

        private static void SetText(TMP_Text target, string value)
        {
            if (target != null)
            {
                target.text = value;
            }
        }

        private static string FormatLabeledValue(string label, string value)
        {
            return $"{label}: {value}";
        }

        private void UpdateWeatherIcon(string condition)
        {
            if (weatherStatusLamp == null)
            {
                return;
            }

            var normalized = string.IsNullOrWhiteSpace(condition) ? string.Empty : condition.ToLowerInvariant();
            var sprite = defaultSprite;

            if (normalized.Contains("clear"))
            {
                sprite = clearSkySprite;
            }
            else if (normalized.Contains("cloud"))
            {
                sprite = cloudySprite;
            }
            else if (normalized.Contains("rain"))
            {
                sprite = rainSprite;
            }
            else if (normalized.Contains("thunder"))
            {
                sprite = thunderSprite;
            }
            else if (normalized.Contains("snow"))
            {
                sprite = snowSprite;
            }
            else if (normalized.Contains("mist") || normalized.Contains("fog"))
            {
                sprite = mistSprite;
            }

            if (sprite != null)
            {
                weatherStatusLamp.sprite = sprite;
            }
        }

        private void UpdateAlertPulseState()
        {
            if (!pulseCriticalAlertPanel || alertsStatusLamp == null)
            {
                return;
            }

            if (latestAlertSeverity == AlertSeverity.Critical)
            {
                if (alertPulseCoroutine == null)
                {
                    alertPulseCoroutine = StartCoroutine(AlertPulseRoutine());
                }
            }
            else if (alertPulseCoroutine != null)
            {
                StopCoroutine(alertPulseCoroutine);
                alertPulseCoroutine = null;
                alertsStatusLamp.color = ColorPaletteUtility.ForAlertSeverity(latestAlertSeverity);
            }
        }

        private IEnumerator AlertPulseRoutine()
        {
            while (latestAlertSeverity == AlertSeverity.Critical && alertsStatusLamp != null)
            {
                var pulse = Mathf.PingPong(Time.time * 2f, 1f);
                alertsStatusLamp.color = Color.Lerp(Color.red, new Color(1f, 0.3f, 0.3f), pulse);
                yield return null;
            }

            alertPulseCoroutine = null;
        }
    }
}
