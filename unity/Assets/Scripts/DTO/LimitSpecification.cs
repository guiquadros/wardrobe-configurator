using System;
using UnityEngine;

namespace WardrobeConfigurator.DTO
{
    [Serializable]
    public sealed class LimitSpecification
    {
        [SerializeField]
        private int nameMaxLength;

        [SerializeField]
        private int maxDrawerCount;

        public int NameMaxLength
        {
            get => nameMaxLength;
            set => nameMaxLength = value;
        }

        public int MaxDrawerCount
        {
            get => maxDrawerCount;
            set => maxDrawerCount = value;
        }
    }
}