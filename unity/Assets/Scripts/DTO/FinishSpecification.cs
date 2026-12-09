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
        private string lightWood;

        [SerializeField]
        private string darkWood;

        [SerializeField]
        private float grainScale;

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
    }
}