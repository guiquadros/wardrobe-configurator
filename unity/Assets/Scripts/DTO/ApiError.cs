using System;
using UnityEngine;

namespace WardrobeConfigurator.DTO
{
    /// <summary>Body returned by the API for 4xx/5xx responses: <c>{ "error": "..." }</c>.</summary>
    [Serializable]
    public sealed class ApiError
    {
        [SerializeField]
        private string error;

        public string Error
        {
            get => error;
            set => error = value;
        }
    }
}
