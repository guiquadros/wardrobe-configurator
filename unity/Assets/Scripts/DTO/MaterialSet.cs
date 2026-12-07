using System;
using UnityEngine;

namespace WardrobeConfigurator.DTO
{
    [Serializable]
    public sealed class MaterialSet
    {
        [SerializeField]
        private MaterialSpecification door;

        [SerializeField]
        private MaterialSpecification metal;

        [SerializeField]
        private MaterialSpecification hardware;

        [SerializeField]
        private MaterialSpecification mirror;

        [SerializeField]
        private MaterialSpecification floor;

        public MaterialSpecification Door
        {
            get => door;
            set => door = value;
        }

        public MaterialSpecification Metal
        {
            get => metal;
            set => metal = value;
        }

        public MaterialSpecification Hardware
        {
            get => hardware;
            set => hardware = value;
        }

        public MaterialSpecification Mirror
        {
            get => mirror;
            set => mirror = value;
        }

        public MaterialSpecification Floor
        {
            get => floor;
            set => floor = value;
        }
    }
}