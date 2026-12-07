using System;
using UnityEngine;

namespace WardrobeConfigurator.DTO
{
    [Serializable]
    public sealed class DoorSpecification
    {
        [SerializeField]
        private float hingedOpenDegrees;

        [SerializeField]
        private float hingedGapCm;

        [SerializeField]
        private float mirrorWidthRatio;

        [SerializeField]
        private float mirrorOffsetRatio;

        [SerializeField]
        private float slidingClosedRatio;

        [SerializeField]
        private float slidingOpenRatio;

        [SerializeField]
        private float openDamping;

        public float HingedOpenDegrees
        {
            get => hingedOpenDegrees;
            set => hingedOpenDegrees = value;
        }

        public float HingedGapCm
        {
            get => hingedGapCm;
            set => hingedGapCm = value;
        }

        public float MirrorWidthRatio
        {
            get => mirrorWidthRatio;
            set => mirrorWidthRatio = value;
        }

        public float MirrorOffsetRatio
        {
            get => mirrorOffsetRatio;
            set => mirrorOffsetRatio = value;
        }

        public float SlidingClosedRatio
        {
            get => slidingClosedRatio;
            set => slidingClosedRatio = value;
        }

        public float SlidingOpenRatio
        {
            get => slidingOpenRatio;
            set => slidingOpenRatio = value;
        }

        public float OpenDamping
        {
            get => openDamping;
            set => openDamping = value;
        }
    }
}