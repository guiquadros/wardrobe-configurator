using System;
using UnityEngine;

namespace WardrobeConfigurator.DTO
{
    [Serializable]
    public sealed class GeometrySpecification
    {
        [SerializeField]
        private float panelThicknessCm;

        [SerializeField]
        private float shelfThicknessCm;

        [SerializeField]
        private float doorThicknessCm;

        [SerializeField]
        private float shelfLowRatio;

        [SerializeField]
        private float shelfHighRatio;

        [SerializeField]
        private float shelfMiddleRatio;

        [SerializeField]
        private float mixedRailRatio;

        [SerializeField]
        private float hangingRailRatio;

        [SerializeField]
        private float railRadiusCm;

        [SerializeField]
        private DrawerSpecification drawer;

        [SerializeField]
        private DoorSpecification doors;

        public float PanelThicknessCm
        {
            get => panelThicknessCm;
            set => panelThicknessCm = value;
        }

        public float ShelfThicknessCm
        {
            get => shelfThicknessCm;
            set => shelfThicknessCm = value;
        }

        public float DoorThicknessCm
        {
            get => doorThicknessCm;
            set => doorThicknessCm = value;
        }

        public float ShelfLowRatio
        {
            get => shelfLowRatio;
            set => shelfLowRatio = value;
        }

        public float ShelfHighRatio
        {
            get => shelfHighRatio;
            set => shelfHighRatio = value;
        }

        public float ShelfMiddleRatio
        {
            get => shelfMiddleRatio;
            set => shelfMiddleRatio = value;
        }

        public float MixedRailRatio
        {
            get => mixedRailRatio;
            set => mixedRailRatio = value;
        }

        public float HangingRailRatio
        {
            get => hangingRailRatio;
            set => hangingRailRatio = value;
        }

        public float RailRadiusCm
        {
            get => railRadiusCm;
            set => railRadiusCm = value;
        }

        public DrawerSpecification Drawer
        {
            get => drawer;
            set => drawer = value;
        }

        public DoorSpecification Doors
        {
            get => doors;
            set => doors = value;
        }
    }
}