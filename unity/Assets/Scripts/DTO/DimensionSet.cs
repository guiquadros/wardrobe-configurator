using System;
using UnityEngine;

namespace WardrobeConfigurator.DTO
{
    [Serializable]
    public sealed class DimensionSet
    {
        [SerializeField]
        private DimensionSpecification width;

        [SerializeField]
        private DimensionSpecification height;

        [SerializeField]
        private DimensionSpecification depth;

        public DimensionSpecification Width
        {
            get => width;
            set => width = value;
        }

        public DimensionSpecification Height
        {
            get => height;
            set => height = value;
        }

        public DimensionSpecification Depth
        {
            get => depth;
            set => depth = value;
        }
    }
}