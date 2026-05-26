using System.Collections;
using UnityEngine;
using XRMonitoring.Core;
using XRMonitoring.Data;

namespace XRMonitoring.API
{
    public abstract class BaseApiManager : MonoBehaviour
    {
        [Header("Dependencies")]
        [Tooltip("Shared event bus used for city changes, refresh requests, and telemetry events.")]
        [SerializeField] protected MonitoringEventBus eventBus;
        [Tooltip("Project-wide API config asset with keys, retries, and city catalog.")]
        [SerializeField] protected EnvironmentApiConfig apiConfig;

        [Header("Behavior")]
        [Tooltip("If true, fetches immediately whenever city changes.")]
        [SerializeField] private bool fetchOnCityChanged = true;
        [Tooltip("If true, fetches when refresh is requested.")]
        [SerializeField] private bool fetchOnRefreshRequested = true;

        private Coroutine activeFetchCoroutine;
        private bool refreshQueued;
        private CityDefinition queuedCity;

        protected abstract string ApiName { get; }

        protected virtual void OnEnable()
        {
            if (eventBus == null)
            {
                Debug.LogError($"{GetType().Name} requires a {nameof(MonitoringEventBus)} reference.");
                enabled = false;
                return;
            }

            eventBus.CityChanged += HandleCityChanged;
            eventBus.RefreshRequested += HandleRefreshRequested;
        }

        protected virtual void OnDisable()
        {
            if (eventBus == null)
            {
                return;
            }

            eventBus.CityChanged -= HandleCityChanged;
            eventBus.RefreshRequested -= HandleRefreshRequested;
        }

        public void ForceRefresh()
        {
            if (eventBus == null || eventBus.CurrentCity == null)
            {
                return;
            }

            QueueFetch(eventBus.CurrentCity);
        }

        private void HandleCityChanged(CityDefinition cityDefinition)
        {
            if (!fetchOnCityChanged)
            {
                return;
            }

            QueueFetch(cityDefinition);
        }

        private void HandleRefreshRequested(bool _)
        {
            if (!fetchOnRefreshRequested || eventBus.CurrentCity == null)
            {
                return;
            }

            QueueFetch(eventBus.CurrentCity);
        }

        private void QueueFetch(CityDefinition cityDefinition)
        {
            if (cityDefinition == null || !isActiveAndEnabled)
            {
                return;
            }

            if (activeFetchCoroutine != null)
            {
                refreshQueued = true;
                queuedCity = cityDefinition;
                return;
            }

            activeFetchCoroutine = StartCoroutine(FetchRoutine(cityDefinition));
        }

        private IEnumerator FetchRoutine(CityDefinition cityDefinition)
        {
            PublishStatus(ConnectionState.Loading, $"Loading {ApiName}...");
            yield return PerformFetch(cityDefinition);

            activeFetchCoroutine = null;

            if (refreshQueued)
            {
                refreshQueued = false;
                var nextCity = queuedCity ?? cityDefinition;
                queuedCity = null;
                QueueFetch(nextCity);
            }
        }

        protected void PublishStatus(ConnectionState state, string message, long statusCode = 0)
        {
            eventBus.PublishApiStatus(new ApiStatusInfo
            {
                ApiName = ApiName,
                ConnectionState = state,
                Message = message,
                HttpStatusCode = statusCode,
                TimestampUtc = System.DateTime.UtcNow
            });
        }

        protected abstract IEnumerator PerformFetch(CityDefinition cityDefinition);
    }
}
