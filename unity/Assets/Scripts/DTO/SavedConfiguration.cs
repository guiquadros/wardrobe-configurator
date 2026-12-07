using System;
using UnityEngine;

namespace WardrobeConfigurator.DTO
{
    [Serializable]
    public sealed class SavedConfiguration
    {
        [SerializeField]
        private string id;

        [SerializeField]
        private string updatedAt;

        [SerializeField]
        private string name;

        [SerializeField]
        private float width;

        [SerializeField]
        private float height;

        [SerializeField]
        private float depth;

        [SerializeField]
        private string finish;

        [SerializeField]
        private string accentColor;

        [SerializeField]
        private string doorStyle;

        [SerializeField]
        private string mirror;

        [SerializeField]
        private string interiorLayout;

        [SerializeField]
        private int drawerCount;

        [SerializeField]
        private string drawerPosition;

        public string Id
        {
            get => id;
            set => id = value;
        }

        public string UpdatedAt
        {
            get => updatedAt;
            set => updatedAt = value;
        }

        public string Name
        {
            get => name;
            set => name = value;
        }

        public float Width
        {
            get => width;
            set => width = value;
        }

        public float Height
        {
            get => height;
            set => height = value;
        }

        public float Depth
        {
            get => depth;
            set => depth = value;
        }

        public string Finish
        {
            get => finish;
            set => finish = value;
        }

        public string AccentColor
        {
            get => accentColor;
            set => accentColor = value;
        }

        public string DoorStyle
        {
            get => doorStyle;
            set => doorStyle = value;
        }

        public string Mirror
        {
            get => mirror;
            set => mirror = value;
        }

        public string InteriorLayout
        {
            get => interiorLayout;
            set => interiorLayout = value;
        }

        public int DrawerCount
        {
            get => drawerCount;
            set => drawerCount = value;
        }

        public string DrawerPosition
        {
            get => drawerPosition;
            set => drawerPosition = value;
        }
    }
}