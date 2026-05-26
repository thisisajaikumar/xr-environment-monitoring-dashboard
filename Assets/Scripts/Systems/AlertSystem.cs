using System;
using System.Collections.Generic;
using UnityEngine;
using XRMonitoring.Core;
using XRMonitoring.Data;

namespace XRMonitoring.Systems
{
    public class AlertSystem : MonoBehaviour
    {
        [Serializable]
        private class WeatherThresholds
        {
            [Tooltip("Temperature above this value triggers Warning.")]
            public float warningTempC = 38f;
            [Tooltip("Temperature above this value triggers Critical.")]
            public float criticalTempC = 45f;
            [Tooltip("Wind speed above this value triggers Warning.")]
            public float warningWindMps = 12f;
            [Tooltip("Wind speed above this value triggers Critical.")]
            public float criticalWindMps = 20f;
            [Tooltip("Humidity above this value triggers Warning.")]
            public int warningHumidityPercent = 85;
        }

        [Serializable]
        private class AirQualityThresholds
        {
            [Tooltip("PM2.5 above this value triggers Warning.")]
            public float warningPm25 = 35f;
            [Tooltip("PM2.5 above this value triggers Critical.")]
            public float criticalPm25 = 55f;
            [Tooltip("PM10 above this value triggers Warning.")]
            public float warningPm10 = 80f;
            [Tooltip("PM10 above this value triggers Critical.")]
            public float criticalPm10 = 120f;
        }

        [Header("Dependencies")]
        [SerializeField] private MonitoringEventBus eventBus;

        [Header("Thresholds")]
        [SerializeField] private WeatherThresholds weatherThresholds = new WeatherThresholds();
        [SerializeField] private AirQualityThresholds airThresholds = new AirQualityThresholds();

        private readonly List<AlertMessage> activeAlerts = new List<AlertMessage>(8);
        private WeatherTelemetry latestWeather;
        private AirQualityTelemetry latestAirQuality;

        private void OnEnable()
        {
            if (eventBus == null)
            {
                Debug.LogError($"{nameof(AlertSystem)} requires a {nameof(MonitoringEventBus)} reference.");
                enabled = false;
                return;
            }

            eventBus.WeatherUpdated += HandleWeatherUpdated;
            eventBus.AirQualityUpdated += HandleAirUpdated;
        }

        private void OnDisable()
        {
            if (eventBus == null)
            {
                return;
            }

            eventBus.WeatherUpdated -= HandleWeatherUpdated;
            eventBus.AirQualityUpdated -= HandleAirUpdated;
        }

        public void SimulateManualAlert()
        {
            activeAlerts.Clear();
            activeAlerts.Add(new AlertMessage
            {
                Severity = AlertSeverity.Critical,
                Title = "Manual Drill",
                Description = "Simulated critical environmental alarm triggered from UI.",
                TimestampUtc = DateTime.UtcNow
            });

            eventBus.PublishAlerts(activeAlerts, AlertSeverity.Critical);
        }

        private void HandleWeatherUpdated(WeatherTelemetry telemetry)
        {
            latestWeather = telemetry;
            EvaluateAlerts();
        }

        private void HandleAirUpdated(AirQualityTelemetry telemetry)
        {
            latestAirQuality = telemetry;
            EvaluateAlerts();
        }

        private void EvaluateAlerts()
        {
            activeAlerts.Clear();

            if (latestWeather != null)
            {
                if (latestWeather.TemperatureC >= weatherThresholds.criticalTempC)
                {
                    AddAlert(AlertSeverity.Critical, "Temperature Critical",
                        $"Temperature is {latestWeather.TemperatureC:F1}C.");
                }
                else if (latestWeather.TemperatureC >= weatherThresholds.warningTempC)
                {
                    AddAlert(AlertSeverity.Warning, "High Temperature",
                        $"Temperature is {latestWeather.TemperatureC:F1}C.");
                }

                if (latestWeather.WindSpeedMetersPerSecond >= weatherThresholds.criticalWindMps)
                {
                    AddAlert(AlertSeverity.Critical, "Wind Critical",
                        $"Wind speed is {latestWeather.WindSpeedMetersPerSecond:F1} m/s.");
                }
                else if (latestWeather.WindSpeedMetersPerSecond >= weatherThresholds.warningWindMps)
                {
                    AddAlert(AlertSeverity.Warning, "High Wind",
                        $"Wind speed is {latestWeather.WindSpeedMetersPerSecond:F1} m/s.");
                }

                if (latestWeather.HumidityPercent >= weatherThresholds.warningHumidityPercent)
                {
                    AddAlert(AlertSeverity.Warning, "High Humidity",
                        $"Humidity is {latestWeather.HumidityPercent}%.");
                }
            }

            if (latestAirQuality != null)
            {
                if (latestAirQuality.AqiIndex >= 5)
                {
                    AddAlert(AlertSeverity.Critical, "AQI Hazardous", $"AQI is {latestAirQuality.AqiIndex}.");
                }
                else if (latestAirQuality.AqiIndex >= 4)
                {
                    AddAlert(AlertSeverity.Warning, "AQI Elevated", $"AQI is {latestAirQuality.AqiIndex}.");
                }

                if (latestAirQuality.Pm25 >= airThresholds.criticalPm25)
                {
                    AddAlert(AlertSeverity.Critical, "PM2.5 Critical", $"PM2.5 is {latestAirQuality.Pm25:F1} ug/m3.");
                }
                else if (latestAirQuality.Pm25 >= airThresholds.warningPm25)
                {
                    AddAlert(AlertSeverity.Warning, "PM2.5 Elevated", $"PM2.5 is {latestAirQuality.Pm25:F1} ug/m3.");
                }

                if (latestAirQuality.Pm10 >= airThresholds.criticalPm10)
                {
                    AddAlert(AlertSeverity.Critical, "PM10 Critical", $"PM10 is {latestAirQuality.Pm10:F1} ug/m3.");
                }
                else if (latestAirQuality.Pm10 >= airThresholds.warningPm10)
                {
                    AddAlert(AlertSeverity.Warning, "PM10 Elevated", $"PM10 is {latestAirQuality.Pm10:F1} ug/m3.");
                }
            }

            var highestSeverity = DetermineHighestSeverity(activeAlerts);
            if (activeAlerts.Count == 0)
            {
                activeAlerts.Add(new AlertMessage
                {
                    Severity = AlertSeverity.Info,
                    Title = "Nominal",
                    Description = "All environmental metrics are within configured thresholds.",
                    TimestampUtc = DateTime.UtcNow
                });
                highestSeverity = AlertSeverity.Info;
            }

            eventBus.PublishAlerts(activeAlerts, highestSeverity);
        }

        private void AddAlert(AlertSeverity severity, string title, string description)
        {
            activeAlerts.Add(new AlertMessage
            {
                Severity = severity,
                Title = title,
                Description = description,
                TimestampUtc = DateTime.UtcNow
            });
        }

        private static AlertSeverity DetermineHighestSeverity(List<AlertMessage> alerts)
        {
            var highest = AlertSeverity.None;
            for (var i = 0; i < alerts.Count; i++)
            {
                if (alerts[i].Severity > highest)
                {
                    highest = alerts[i].Severity;
                }
            }

            return highest;
        }
    }
}
