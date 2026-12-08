using System;
using UnityEngine;

namespace WardrobeConfigurator.Api
{
    /// <summary>
    /// Resolves the configuration API URL. Order: the <c>FORMIFY_API_URL</c> environment variable, then
    /// <c>Assets/Resources/Formify/api-settings.json</c>, then <see cref="DefaultConfigurationsApiUrl"/>.
    /// </summary>
    public static class ApiSettings
    {
        public const string DefaultConfigurationsApiUrl = "http://localhost:3000/api/configurations";
        public const string EnvironmentVariable = "FORMIFY_API_URL";

        /// <summary>Path under <c>Assets/Resources</c>, without extension.</summary>
        public const string ResourcePath = "Formify/api-settings";

        public static string ConfigurationsApiUrl
        {
            get
            {
                var fromEnvironment = Environment.GetEnvironmentVariable(EnvironmentVariable);
                if (!string.IsNullOrWhiteSpace(fromEnvironment))
                {
                    return fromEnvironment.Trim();
                }

                var fromResources = LoadFromResources();
                return string.IsNullOrWhiteSpace(fromResources) ? DefaultConfigurationsApiUrl : fromResources.Trim();
            }
        }

        private static string LoadFromResources()
        {
            var asset = Resources.Load<TextAsset>(ResourcePath);
            if (!asset)
            {
                Debug.LogWarning("Resources/" + ResourcePath + " was not found; using " +
                                 DefaultConfigurationsApiUrl + ".");
                return null;
            }

            try
            {
                return JsonUtility.FromJson<SettingsFile>(asset.text)?.configurationsApiUrl;
            }
            catch (ArgumentException)
            {
                Debug.LogWarning("Resources/" + ResourcePath + " is not valid JSON; using " +
                                 DefaultConfigurationsApiUrl + ".");
                return null;
            }
        }

        [Serializable]
        private sealed class SettingsFile
        {
            public string configurationsApiUrl;
        }
    }
}
