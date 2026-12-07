using System;
using UnityEngine;

namespace WardrobeConfigurator.DTO
{
    [Serializable]
    public sealed class AccentColorSpecification
    {
        [SerializeField]
        private string name;

        [SerializeField]
        private string value;

        public string Name
        {
            get => name;
            set => name = value;
        }

        public string Value
        {
            get => value;
            set => this.value = value;
        }
    }
}
