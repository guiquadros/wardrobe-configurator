using System;
using UnityEngine;

namespace WardrobeConfigurator.DTO
{
    [Serializable]
    public sealed class MaterialSpecification
    {
        [SerializeField]
        private string color;

        [SerializeField]
        private float metalness;

        [SerializeField]
        private float roughness;

        public string Color
        {
            get => color;
            set => color = value;
        }

        public float Metalness
        {
            get => metalness;
            set => metalness = value;
        }

        public float Roughness
        {
            get => roughness;
            set => roughness = value;
        }
    }
}