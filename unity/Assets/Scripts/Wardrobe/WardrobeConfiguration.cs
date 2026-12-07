using WardrobeConfigurator.DTO;

namespace WardrobeConfigurator.Wardrobe
{
    public sealed class WardrobeConfiguration
    {
        public WardrobeConfiguration(Defaults defaults)
        {
            Name = defaults.Name;
            Width = defaults.Width;
            Height = defaults.Height;
            Depth = defaults.Depth;
            Finish = defaults.Finish;
            AccentColor = defaults.AccentColor;
            DoorStyle = defaults.DoorStyle;
            Mirror = defaults.Mirror;
            InteriorLayout = defaults.InteriorLayout;
            DrawerCount = defaults.DrawerCount;
            DrawerPosition = defaults.DrawerPosition;
        }

        public string Name { get; set; }

        public float Width { get; set; }

        public float Height { get; set; }

        public float Depth { get; set; }

        public string Finish { get; set; }

        public string AccentColor { get; set; }

        public string DoorStyle { get; set; }

        public string Mirror { get; set; }

        public string InteriorLayout { get; set; }

        public int DrawerCount { get; set; }

        public string DrawerPosition { get; set; }

        /// <summary>Copies a saved design into the editable state. The API has already normalized legacy values.</summary>
        public void Apply(SavedConfiguration saved)
        {
            Name = saved.Name;
            Width = saved.Width;
            Height = saved.Height;
            Depth = saved.Depth;
            Finish = saved.Finish;
            AccentColor = saved.AccentColor;
            DoorStyle = saved.DoorStyle;
            Mirror = saved.Mirror;
            InteriorLayout = saved.InteriorLayout;
            DrawerCount = saved.DrawerCount;
            DrawerPosition = saved.DrawerPosition;
        }

        /// <summary>Creates the request body expected by <c>POST</c> and <c>PUT</c> on the configuration API.</summary>
        public ConfigurationRequest ToRequest(int version)
        {
            return new ConfigurationRequest
            {
                Version = version,
                Name = Name.Trim(),
                Width = Width,
                Height = Height,
                Depth = Depth,
                Finish = Finish,
                AccentColor = AccentColor,
                DoorStyle = DoorStyle,
                Mirror = Mirror,
                InteriorLayout = InteriorLayout,
                DrawerCount = DrawerCount,
                DrawerPosition = DrawerPosition
            };
        }
    }
}