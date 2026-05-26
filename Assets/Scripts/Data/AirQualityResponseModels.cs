using System;

namespace XRMonitoring.Data
{
    [Serializable]
    public class OpenWeatherAirPollutionResponse
    {
        public OpenWeatherAirPollutionItem[] list;
    }

    [Serializable]
    public class OpenWeatherAirPollutionItem
    {
        public OpenWeatherAirQualityMain main;
        public OpenWeatherPollutionComponents components;
    }

    [Serializable]
    public class OpenWeatherAirQualityMain
    {
        public int aqi;
    }

    [Serializable]
    public class OpenWeatherPollutionComponents
    {
        public float pm2_5;
        public float pm10;
    }
}
