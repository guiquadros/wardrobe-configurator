using System;
using UnityEngine;

namespace WardrobeConfigurator.DTO
{
    [Serializable]
    public sealed class SavedConfigurationList
    {
        [SerializeField]
        private SavedConfiguration[] configurations;

        public SavedConfiguration[] Configurations
        {
            get => configurations;
            set => configurations = value;
        }
    }
}