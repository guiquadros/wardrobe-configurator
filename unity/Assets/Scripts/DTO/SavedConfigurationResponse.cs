using System;
using UnityEngine;

namespace WardrobeConfigurator.DTO
{
    /// <summary>Body returned by <c>POST</c> and <c>PUT</c>: <c>{ "configuration": { ... } }</c>.</summary>
    [Serializable]
    public sealed class SavedConfigurationResponse
    {
        [SerializeField]
        private SavedConfiguration configuration;

        public SavedConfiguration Configuration
        {
            get => configuration;
            set => configuration = value;
        }
    }
}
