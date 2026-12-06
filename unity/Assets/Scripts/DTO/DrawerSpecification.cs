using System;
using UnityEngine;

namespace WardrobeConfigurator.DTO
{
    [Serializable]
    public sealed class DrawerSpecification
    {
        [SerializeField]
        private float bottomRatio;

        [SerializeField]
        private float middleRatio;

        [SerializeField]
        private float topRatio;

        [SerializeField]
        private float heightRatio;

        [SerializeField]
        private float maxHeightCm;

        [SerializeField]
        private float minimumDepthCm;

        [SerializeField]
        private float frontInsetCm;

        [SerializeField]
        private float frontThicknessCm;

        [SerializeField]
        private float handleRadiusCm;

        public float BottomRatio
        {
            get => bottomRatio;
            set => bottomRatio = value;
        }

        public float MiddleRatio
        {
            get => middleRatio;
            set => middleRatio = value;
        }

        public float TopRatio
        {
            get => topRatio;
            set => topRatio = value;
        }

        public float HeightRatio
        {
            get => heightRatio;
            set => heightRatio = value;
        }

        public float MaxHeightCm
        {
            get => maxHeightCm;
            set => maxHeightCm = value;
        }

        public float MinimumDepthCm
        {
            get => minimumDepthCm;
            set => minimumDepthCm = value;
        }

        public float FrontInsetCm
        {
            get => frontInsetCm;
            set => frontInsetCm = value;
        }

        public float FrontThicknessCm
        {
            get => frontThicknessCm;
            set => frontThicknessCm = value;
        }

        public float HandleRadiusCm
        {
            get => handleRadiusCm;
            set => handleRadiusCm = value;
        }
    }
}