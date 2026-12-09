using System;
using UnityEngine;

namespace WardrobeConfigurator.DTO
{
    [Serializable]
    public sealed class WardrobeSpecification
    {
        [SerializeField]
        private int schemaVersion;

        [SerializeField]
        private string unit;

        [SerializeField]
        private DimensionSet dimensions;

        [SerializeField]
        private LimitSpecification limits;

        [SerializeField]
        private Defaults defaults;

        [SerializeField]
        private FinishSpecification[] finishes;

        [SerializeField]
        private AccentColorSpecification[] accentColors;

        [SerializeField]
        private MaterialSet materials;

        [SerializeField]
        private GeometrySpecification geometry;

        [SerializeField]
        private BoxPartSpecification[] boxParts;

        public int SchemaVersion
        {
            get => schemaVersion;
            set => schemaVersion = value;
        }

        public string Unit
        {
            get => unit;
            set => unit = value;
        }

        public DimensionSet Dimensions
        {
            get => dimensions;
            set => dimensions = value;
        }

        public LimitSpecification Limits
        {
            get => limits;
            set => limits = value;
        }

        public Defaults Defaults
        {
            get => defaults;
            set => defaults = value;
        }

        public FinishSpecification[] Finishes
        {
            get => finishes;
            set => finishes = value;
        }

        public AccentColorSpecification[] AccentColors
        {
            get => accentColors;
            set => accentColors = value;
        }

        public MaterialSet Materials
        {
            get => materials;
            set => materials = value;
        }

        public GeometrySpecification Geometry
        {
            get => geometry;
            set => geometry = value;
        }

        public BoxPartSpecification[] BoxParts
        {
            get => boxParts;
            set => boxParts = value;
        }
    }
}