using System;

namespace XRMonitoring.Data
{
    [Serializable]
    public class CityDefinition
    {
        public string Name;
        public float Latitude;
        public float Longitude;
        public string Timezone;

        public CityDefinition()
        {
        }

        public CityDefinition(string name, float latitude, float longitude, string timezone)
        {
            Name = name;
            Latitude = latitude;
            Longitude = longitude;
            Timezone = timezone;
        }
    }

    public enum ConnectionState
    {
        Idle,
        Loading,
        Success,
        Error
    }

    public enum PollutionStatus
    {
        Good,
        Moderate,
        Poor,
        VeryPoor,
        Hazardous
    }

    public enum AlertSeverity
    {
        None,
        Info,
        Warning,
        Critical
    }

    [Serializable]
    public class WeatherTelemetry
    {
        public CityDefinition City;
        public float TemperatureC;
        public float FeelsLikeC;
        public int HumidityPercent;
        public float WindSpeedMetersPerSecond;
        public int PressureHPa;
        public float VisibilityKm;
        public int CloudCoveragePercent;
        public string Condition;
        public string ConditionDescription;
        public DateTime TimestampUtc;
    }

    [Serializable]
    public class AirQualityTelemetry
    {
        public CityDefinition City;
        public int AqiIndex;
        public float Pm25;
        public float Pm10;
        public PollutionStatus PollutionStatus;
        public DateTime TimestampUtc;
    }

    [Serializable]
    public class ApiStatusInfo
    {
        public string ApiName;
        public ConnectionState ConnectionState;
        public string Message;
        public long HttpStatusCode;
        public DateTime TimestampUtc;
    }

    [Serializable]
    public class AlertMessage
    {
        public AlertSeverity Severity;
        public string Title;
        public string Description;
        public DateTime TimestampUtc;
    }
}
