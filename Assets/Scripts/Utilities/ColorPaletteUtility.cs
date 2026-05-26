using UnityEngine;
using XRMonitoring.Data;

namespace XRMonitoring.Utilities
{
    public static class ColorPaletteUtility
    {
        private static readonly Color SuccessColor = new Color(0.13f, 0.78f, 0.29f, 1f);
        private static readonly Color LoadingColor = new Color(0.96f, 0.71f, 0.14f, 1f);
        private static readonly Color ErrorColor = new Color(0.90f, 0.21f, 0.17f, 1f);
        private static readonly Color IdleColor = new Color(0.55f, 0.62f, 0.67f, 1f);

        public static Color ForConnection(ConnectionState state)
        {
            switch (state)
            {
                case ConnectionState.Success:
                    return SuccessColor;
                case ConnectionState.Loading:
                    return LoadingColor;
                case ConnectionState.Error:
                    return ErrorColor;
                default:
                    return IdleColor;
            }
        }

        public static Color ForAlertSeverity(AlertSeverity severity)
        {
            switch (severity)
            {
                case AlertSeverity.Critical:
                    return ErrorColor;
                case AlertSeverity.Warning:
                    return new Color(1f, 0.55f, 0.12f, 1f);
                case AlertSeverity.Info:
                    return new Color(0.2f, 0.73f, 0.95f, 1f);
                default:
                    return SuccessColor;
            }
        }

        public static Color ForPollution(PollutionStatus status)
        {
            switch (status)
            {
                case PollutionStatus.Good:
                    return new Color(0.14f, 0.78f, 0.32f, 1f);
                case PollutionStatus.Moderate:
                    return new Color(0.96f, 0.77f, 0.18f, 1f);
                case PollutionStatus.Poor:
                    return new Color(0.95f, 0.58f, 0.14f, 1f);
                case PollutionStatus.VeryPoor:
                    return new Color(0.90f, 0.30f, 0.20f, 1f);
                default:
                    return new Color(0.65f, 0.10f, 0.10f, 1f);
            }
        }
    }
}
