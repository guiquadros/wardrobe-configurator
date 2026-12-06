using WardrobeConfigurator.DTO;

namespace WardrobeConfigurator
{
    public sealed partial class WardrobeDemoBootstrap
    {
        private sealed class WardrobeConfiguration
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
        }
    }
}