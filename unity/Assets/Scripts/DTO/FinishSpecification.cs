using System;
using UnityEngine;

namespace WardrobeConfigurator.DTO
{
    [Serializable]
    public sealed class FinishSpecification
    {
        [SerializeField]
        private string id;

        [SerializeField]
        private string label;

        [SerializeField]
        private string kind;

        [SerializeField]
        private string lightWood;

        [SerializeField]
        private string darkWood;

        [SerializeField]
        private float grainScale;

        [SerializeField]
        private string baseColor;

        [SerializeField]
        private float roughness;

        public string Id
        {
            get => id;
            set => id = value;
        }

        public string Label
        {
            get => label;
            set => label = value;
        }

        public string Kind
        {
            get => kind;
            set => kind = value;
        }

        public string LightWood
        {
            get => lightWood;
            set => lightWood = value;
        }

        public string DarkWood
        {
            get => darkWood;
            set => darkWood = value;
        }

        public float GrainScale
        {
            get => grainScale;
            set => grainScale = value;
        }

        public string BaseColor
        {
            get => baseColor;
            set => baseColor = value;
        }

        public float Roughness
        {
            get => roughness;
            set => roughness = value;
        }
    }
}