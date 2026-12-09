using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;
using WardrobeConfigurator.DTO;

namespace WardrobeConfigurator.Api
{
    /// <summary>
    /// Coroutine-based client for the Next.js configuration Route Handlers. Each method returns an
    /// <see cref="IEnumerator"/> to be run with <c>StartCoroutine</c> and reports through callbacks.
    /// </summary>
    public sealed class ConfigurationsApiClient
    {
        private const int TimeoutSeconds = 10;

        private readonly string _collectionUrl;

        public ConfigurationsApiClient(string collectionUrl)
        {
            _collectionUrl = collectionUrl.TrimEnd('/');
        }

        /// <summary><c>GET /api/configurations</c></summary>
        public IEnumerator List(Action<SavedConfiguration[]> onSuccess, Action<string> onError)
        {
            return Send(_collectionUrl, UnityWebRequest.kHttpVerbGET, null, body =>
            {
                var response = JsonUtility.FromJson<SavedConfigurationList>(body);
                onSuccess(response is { Configurations: not null }
                    ? response.Configurations
                    : Array.Empty<SavedConfiguration>());
            }, onError);
        }

        /// <summary><c>GET /api/configurations/{id}</c></summary>
        public IEnumerator Get(string id, Action<SavedConfiguration> onSuccess, Action<string> onError)
        {
            return Send(ItemUrl(id), UnityWebRequest.kHttpVerbGET, null,
                body => onSuccess(JsonUtility.FromJson<SavedConfigurationResponse>(body).Configuration), onError);
        }

        /// <summary><c>POST /api/configurations</c></summary>
        public IEnumerator Create(ConfigurationRequest payload, Action<SavedConfiguration> onSuccess,
            Action<string> onError)
        {
            return Send(_collectionUrl, UnityWebRequest.kHttpVerbPOST, payload,
                body => onSuccess(JsonUtility.FromJson<SavedConfigurationResponse>(body).Configuration), onError);
        }

        /// <summary><c>PUT /api/configurations/{id}</c></summary>
        public IEnumerator Update(string id, ConfigurationRequest payload, Action<SavedConfiguration> onSuccess,
            Action<string> onError)
        {
            return Send(ItemUrl(id), UnityWebRequest.kHttpVerbPUT, payload,
                body => onSuccess(JsonUtility.FromJson<SavedConfigurationResponse>(body).Configuration), onError);
        }

        /// <summary><c>DELETE /api/configurations/{id}</c></summary>
        public IEnumerator Delete(string id, Action onSuccess, Action<string> onError)
        {
            return Send(ItemUrl(id), UnityWebRequest.kHttpVerbDELETE, null, _ => onSuccess(), onError);
        }

        private string ItemUrl(string id)
        {
            return _collectionUrl + "/" + UnityWebRequest.EscapeURL(id);
        }

        private static IEnumerator Send(string url, string method, ConfigurationRequest payload,
            Action<string> onSuccess, Action<string> onError)
        {
            using var request = new UnityWebRequest(url, method);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.timeout = TimeoutSeconds;
            if (payload != null)
            {
                request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(JsonUtility.ToJson(payload)));
                request.SetRequestHeader("Content-Type", "application/json");
            }

            yield return request.SendWebRequest();
            if (request.result != UnityWebRequest.Result.Success)
            {
                onError(DescribeError(request));
                yield break;
            }

            onSuccess(request.downloadHandler.text);
        }

        private static string DescribeError(UnityWebRequest request)
        {
            // Prefer the API's own message (for example, a validation error) over the generic transport error.
            var body = request.downloadHandler?.text;
            if (!string.IsNullOrEmpty(body))
            {
                try
                {
                    var apiError = JsonUtility.FromJson<ApiError>(body);
                    if (!string.IsNullOrEmpty(apiError?.Error))
                    {
                        return apiError.Error;
                    }
                }
                catch (ArgumentException)
                {
                    // The body was not JSON (for example, an HTML error page); fall back to the transport error.
                }
            }

            return request.error;
        }
    }
}
