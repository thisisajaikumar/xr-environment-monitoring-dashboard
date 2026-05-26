using System;

namespace XRMonitoring.Data
{
    [Serializable]
    public class OpenWeatherCurrentResponse
    {
        public string name;
        public OpenWeatherMain main;
        public OpenWeatherWind wind;
        public OpenWeatherWeather[] weather;
        public OpenWeatherClouds clouds;
        public int visibility;
    }

    [Serializable]
    public class OpenWeatherMain
    {
        public float temp;
        public float feels_like;
        public int pressure;
        public int humidity;
    }

    [Serializable]
    public class OpenWeatherWind
    {
        public float speed;
    }

    [Serializable]
    public class OpenWeatherWeather
    {
        public string main;
        public string description;
    }

    [Serializable]
    public class OpenWeatherClouds
    {
        public int all;
    }
}
