using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Networking;

namespace XRMonitoring.Core
{
    public static class ApiRequestRunner
    {
        public static IEnumerator GetJson(
            string url,
            int timeoutSeconds,
            int maxRetries,
            float retryDelaySeconds,
            Action<string, long> onSuccess,
            Action<string, long, string> onFailure)
        {
            if (string.IsNullOrWhiteSpace(url))
            {
                onFailure?.Invoke("Request URL was empty.", 0, string.Empty);
                yield break;
            }

            var totalAttempts = Mathf.Max(1, maxRetries + 1);

            for (var attempt = 1; attempt <= totalAttempts; attempt++)
            {
                using (var request = UnityWebRequest.Get(url))
                {
                    request.timeout = Mathf.Max(1, timeoutSeconds);
                    yield return request.SendWebRequest();

                    var hasNetworkError = request.result != UnityWebRequest.Result.Success;
                    var body = request.downloadHandler != null ? request.downloadHandler.text : string.Empty;

                    if (!hasNetworkError && !string.IsNullOrWhiteSpace(body))
                    {
                        onSuccess?.Invoke(body, request.responseCode);
                        yield break;
                    }

                    var errorMessage = hasNetworkError
                        ? request.error
                        : "Request succeeded but response body was empty.";

                    var canRetry = attempt < totalAttempts;
                    if (!canRetry)
                    {
                        onFailure?.Invoke(errorMessage, request.responseCode, body);
                        yield break;
                    }
                }

                var backoff = retryDelaySeconds * attempt;
                if (backoff > 0f)
                {
                    yield return new WaitForSeconds(backoff);
                }
            }
        }
    }
}
