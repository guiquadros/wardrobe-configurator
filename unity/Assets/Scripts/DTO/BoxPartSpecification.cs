using System;
using UnityEngine;

namespace WardrobeConfigurator.DTO
{
    [Serializable]
    public sealed class BoxPartSpecification
    {
        [SerializeField]
        private string id;

        [SerializeField]
        private string label;

        [SerializeField]
        private string material;

        [SerializeField]
        private string[] layouts;

        [SerializeField]
        private string[] position;

        [SerializeField]
        private string[] size;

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

        public string Material
        {
            get => material;
            set => material = value;
        }

        public string[] Layouts
        {
            get => layouts;
            set => layouts = value;
        }

        public string[] Position
        {
            get => position;
            set => position = value;
        }

        public string[] Size
        {
            get => size;
            set => size = value;
        }
    }
}