namespace WardrobeConfigurator.Wardrobe
{
    /// <summary>Vertical extent of the drawer stack, in meters from the floor.</summary>
    public sealed class DrawerBlock
    {
        public DrawerBlock(float startY, float endY, float drawerHeight)
        {
            StartY = startY;
            EndY = endY;
            DrawerHeight = drawerHeight;
        }

        public float StartY { get; }

        public float EndY { get; }

        public float DrawerHeight { get; }

        /// <summary>
        /// An interior part (shelf) whose center falls strictly inside the block is omitted, because the drawers
        /// occupy that compartment. A shelf the drawers rest on (center exactly at the base) is kept.
        /// </summary>
        public bool Contains(float centerY)
        {
            return centerY > StartY && centerY < EndY;
        }
    }
}
