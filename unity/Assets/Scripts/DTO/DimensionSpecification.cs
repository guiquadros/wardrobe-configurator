using System;
using UnityEngine;

namespace WardrobeConfigurator.DTO
{
    [Serializable]
    public sealed class DimensionSpecification
    {
        [SerializeField]
        private float min;

        [SerializeField]
        private float max;

        [SerializeField]
        private float step;

        public float Min
        {
            get => min;
            set => min = value;
        }

        public float Max
        {
            get => max;
            set => max = value;
        }

        public float Step
        {
            get => step;
            set => step = value;
        }
    }
}