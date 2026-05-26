using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.EventSystems;
using XRMonitoring.Core;
using XRMonitoring.Data;

namespace XRMonitoring.UI
{
    public class UIButtonHandler : MonoBehaviour
    {
        [Header("Dependencies")]
        [SerializeField] private MonitoringDashboardController dashboardController;
        [SerializeField] private MonitoringEventBus eventBus;
        [SerializeField] private EnvironmentApiConfig apiConfig;

        [Header("City UI")]
        [Tooltip("Current city label text.")]
        [SerializeField] private TMP_Text currentCityText;

        [Header("Buttons (Assign In Inspector)")]
        [Tooltip("Cycles to the next configured city.")]
        public Button nextCityButton;
        [Tooltip("Cycles to the previous configured city.")]
        public Button previousCityButton;
        [Tooltip("Optional refresh button.")]
        public Button refreshDataButton;
        [Tooltip("Optional alert simulation button.")]
        public Button simulateAlertButton;
        [SerializeField] private bool autoBindButtonListeners = true;
        [SerializeField] private bool logInteractionDiagnostics = true;

        private void OnEnable()
        {
            if (autoBindButtonListeners)
            {
                BindButton(nextCityButton, NextCity);
                BindButton(previousCityButton, PreviousCity);
                BindButton(refreshDataButton, RefreshData);
                BindButton(simulateAlertButton, SimulateAlert);
            }

            if (eventBus != null)
            {
                eventBus.CityChanged += HandleCityChanged;
            }

            RefreshCurrentCityText();
            LogInteractionDiagnostics();
        }

        private void OnDisable()
        {
            if (autoBindButtonListeners)
            {
                UnbindButton(nextCityButton, NextCity);
                UnbindButton(previousCityButton, PreviousCity);
                UnbindButton(refreshDataButton, RefreshData);
                UnbindButton(simulateAlertButton, SimulateAlert);
            }

            if (eventBus != null)
            {
                eventBus.CityChanged -= HandleCityChanged;
            }
        }

        public void NextCity()
        {
            if (dashboardController == null)
            {
                Debug.LogWarning($"{nameof(UIButtonHandler)} has no dashboard reference.");
                return;
            }

            dashboardController.SelectNextCity();
            RefreshCurrentCityText();
        }

        public void PreviousCity()
        {
            if (dashboardController == null)
            {
                Debug.LogWarning($"{nameof(UIButtonHandler)} has no dashboard reference.");
                return;
            }

            dashboardController.SelectPreviousCity();
            RefreshCurrentCityText();
        }

        public void RefreshData()
        {
            if (dashboardController == null)
            {
                Debug.LogWarning($"{nameof(UIButtonHandler)} has no dashboard reference.");
                return;
            }

            dashboardController.RefreshNow();
        }

        public void SimulateAlert()
        {
            if (dashboardController == null)
            {
                Debug.LogWarning($"{nameof(UIButtonHandler)} has no dashboard reference.");
                return;
            }

            dashboardController.TriggerManualAlert();
        }

        private void HandleCityChanged(CityDefinition _)
        {
            RefreshCurrentCityText();
        }

        private void RefreshCurrentCityText()
        {
            if (currentCityText == null)
            {
                return;
            }

            var cityName = ResolveCurrentCityName();
            currentCityText.text = $"{cityName}";
        }

        private string ResolveCurrentCityName()
        {
            if (eventBus != null && eventBus.CurrentCity != null && !string.IsNullOrWhiteSpace(eventBus.CurrentCity.Name))
            {
                return eventBus.CurrentCity.Name;
            }

            if (apiConfig != null && apiConfig.DefaultCity != null && !string.IsNullOrWhiteSpace(apiConfig.DefaultCity.Name))
            {
                return apiConfig.DefaultCity.Name;
            }

            return "N/A";
        }

        private void LogInteractionDiagnostics()
        {
            if (!logInteractionDiagnostics)
            {
                return;
            }

            if (EventSystem.current == null)
            {
                Debug.LogWarning("UI interaction issue: no EventSystem found in scene.");
            }

            if (nextCityButton == null || previousCityButton == null)
            {
                Debug.LogWarning("UI interaction issue: Next/Previous button references are not assigned in UIButtonHandler.");
            }
        }

        private static void BindButton(Button button, UnityEngine.Events.UnityAction action)
        {
            if (button != null)
            {
                button.onClick.RemoveListener(action);
                button.onClick.AddListener(action);
            }
        }

        private static void UnbindButton(Button button, UnityEngine.Events.UnityAction action)
        {
            if (button != null)
            {
                button.onClick.RemoveListener(action);
            }
        }
    }
}
