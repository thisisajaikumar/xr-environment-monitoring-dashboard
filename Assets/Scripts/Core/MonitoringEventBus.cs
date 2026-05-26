using System;
using System.Collections.Generic;
using UnityEngine;
using XRMonitoring.Data;

namespace XRMonitoring.Core
{
    public class MonitoringEventBus : MonoBehaviour
    {
        [Tooltip("Current city selected by the monitoring station.")]
        [SerializeField] private CityDefinition currentCity;

        public CityDefinition CurrentCity => currentCity;

        public event Action<CityDefinition> CityChanged;
        public event Action<bool> RefreshRequested;
        public event Action<WeatherTelemetry> WeatherUpdated;
        public event Action<AirQualityTelemetry> AirQualityUpdated;
        public event Action<ApiStatusInfo> ApiStatusUpdated;
        public event Action<IReadOnlyList<AlertMessage>, AlertSeverity> AlertsUpdated;

        public void SetCity(CityDefinition cityDefinition)
        {
            if (cityDefinition == null)
            {
                Debug.LogWarning("MonitoringEventBus.SetCity received a null city.");
                return;
            }

            currentCity = cityDefinition;
            CityChanged?.Invoke(cityDefinition);
        }

        public void RequestRefresh(bool force = false)
        {
            RefreshRequested?.Invoke(force);
        }

        public void PublishWeather(WeatherTelemetry telemetry)
        {
            WeatherUpdated?.Invoke(telemetry);
        }

        public void PublishAirQuality(AirQualityTelemetry telemetry)
        {
            AirQualityUpdated?.Invoke(telemetry);
        }

        public void PublishApiStatus(ApiStatusInfo statusInfo)
        {
            ApiStatusUpdated?.Invoke(statusInfo);
        }

        public void PublishAlerts(IReadOnlyList<AlertMessage> alerts, AlertSeverity highestSeverity)
        {
            AlertsUpdated?.Invoke(alerts, highestSeverity);
        }
    }
}
