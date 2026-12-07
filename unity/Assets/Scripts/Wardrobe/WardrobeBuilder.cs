using System.Collections.Generic;
using UnityEngine;
using WardrobeConfigurator.DTO;

namespace WardrobeConfigurator.Wardrobe
{
    /// <summary>
    /// Builds the procedural wardrobe hierarchy from the shared recipe and a configuration. Each call to
    /// <see cref="Build"/> replaces the previous hierarchy and destroys the materials created for it.
    /// </summary>
    /// <remarks>
    /// Three.js is right-handed and Unity is left-handed. Instead of flipping Z, this port mirrors X: the
    /// default camera looks from +Z, where Unity's screen-right is world -X, so the viewer's left door is
    /// built at +X. The recipe's symmetric carcass panels are unaffected.
    /// </remarks>
    public sealed class WardrobeBuilder
    {
        private readonly List<DoorMotion> _doorMotions = new();
        private readonly List<Material> _materials = new();
        private readonly WardrobeSpecification _specification;
        private Transform _root;

        public WardrobeBuilder(WardrobeSpecification specification)
        {
            _specification = specification;
        }

        public IReadOnlyList<DoorMotion> DoorMotions => _doorMotions;

        public void Build(WardrobeConfiguration configuration, bool doorsOpen)
        {
            Clear();
            _root = new GameObject("Procedural wardrobe").transform;

            var materials = _specification.Materials;
            var bodyMaterial = Track(MaterialFactory.CreateWood(FindFinish(configuration.Finish)));
            var frontMaterial = Track(MaterialFactory.CreateStandard(materials.Door, configuration.AccentColor));
            var metalMaterial = Track(MaterialFactory.CreateStandard(materials.Metal));
            var hardwareMaterial = Track(MaterialFactory.CreateStandard(materials.Hardware));
            var mirrorMaterial = Track(MaterialFactory.CreateStandard(materials.Mirror));

            var geometry = _specification.Geometry;
            var layout = new WardrobeLayout(configuration, geometry);
            var drawerBlock = layout.GetDrawerBlock(configuration.DrawerCount, configuration.DrawerPosition,
                geometry.Drawer);

            foreach (var part in _specification.BoxParts)
            {
                if (!RecipeExpression.PartSupportsLayout(part, configuration.InteriorLayout))
                {
                    continue;
                }

                var position = RecipeExpression.EvaluateVector(part.Position, layout.Variables);
                if (part.Material == "interior" && drawerBlock != null && drawerBlock.Contains(position.y))
                {
                    continue;
                }

                CreatePart(
                    _root,
                    part.Label,
                    position,
                    RecipeExpression.EvaluateVector(part.Size, layout.Variables),
                    bodyMaterial);
            }

            if (configuration.InteriorLayout != "shelves")
            {
                var railRatio = configuration.InteriorLayout == "mixed"
                    ? geometry.MixedRailRatio
                    : geometry.HangingRailRatio;
                CreateRail(new Vector3(0f, layout.BodyHeight * railRatio, 0f), layout.InnerWidth * 0.88f,
                    WardrobeLayout.Centimeters(geometry.RailRadiusCm), metalMaterial);
            }

            BuildDrawers(configuration, layout, drawerBlock, bodyMaterial, frontMaterial, hardwareMaterial);

            var leftMirror = configuration.Mirror == "full" || configuration.Mirror == "left";
            var rightMirror = configuration.Mirror == "full" || configuration.Mirror == "right";
            var doorZ = layout.Depth / 2f + layout.DoorThickness / 2f;
            if (configuration.DoorStyle == "hinged")
            {
                CreateHingedDoor("Left door", 1,
                    new Vector3(layout.Width / 2f - layout.Thickness, layout.Height / 2f, doorZ),
                    layout, leftMirror, doorsOpen, frontMaterial, mirrorMaterial, hardwareMaterial);
                CreateHingedDoor("Right door", -1,
                    new Vector3(-layout.Width / 2f + layout.Thickness, layout.Height / 2f, doorZ),
                    layout, rightMirror, doorsOpen, frontMaterial, mirrorMaterial, hardwareMaterial);
            }
            else
            {
                CreateSlidingDoor("Left sliding door", 1, layout, leftMirror, doorsOpen, frontMaterial,
                    mirrorMaterial, hardwareMaterial);
                CreateSlidingDoor("Right sliding door", -1, layout, rightMirror, doorsOpen, frontMaterial,
                    mirrorMaterial, hardwareMaterial);
            }
        }

        public void Clear()
        {
            if (_root)
            {
                Object.Destroy(_root.gameObject);
            }

            foreach (var material in _materials)
            {
                Object.Destroy(material);
            }

            _root = null;
            _materials.Clear();
            _doorMotions.Clear();
        }

        private Material Track(Material material)
        {
            _materials.Add(material);
            return material;
        }

        private FinishSpecification FindFinish(string id)
        {
            foreach (var finish in _specification.Finishes)
            {
                if (finish.Id == id)
                {
                    return finish;
                }
            }

            return _specification.Finishes[0];
        }

        private void BuildDrawers(WardrobeConfiguration configuration, WardrobeLayout layout, DrawerBlock block,
            Material bodyMaterial, Material frontMaterial, Material handleMaterial)
        {
            if (block == null)
            {
                return;
            }

            var drawer = _specification.Geometry.Drawer;
            var drawerHeight = block.DrawerHeight;
            var drawerDepth = Mathf.Max(WardrobeLayout.Centimeters(drawer.MinimumDepthCm),
                layout.Depth - layout.Thickness * 2f - 0.12f);
            var drawerWidth = layout.InnerWidth * 0.94f;
            var frontZ = layout.Depth / 2f - layout.Thickness - WardrobeLayout.Centimeters(drawer.FrontInsetCm);

            for (var index = 0; index < configuration.DrawerCount; index++)
            {
                var y = block.StartY + drawerHeight * index;
                var drawerRoot = new GameObject("Drawer " + (index + 1)).transform;
                drawerRoot.SetParent(_root, false);
                drawerRoot.localPosition = new Vector3(0f, y, 0f);
                CreatePart(drawerRoot, "Drawer box", new Vector3(0f, drawerHeight / 2f, 0f),
                    new Vector3(drawerWidth * 0.96f, drawerHeight, drawerDepth), bodyMaterial);
                CreatePart(drawerRoot, "Drawer front", new Vector3(0f, drawerHeight / 2f, frontZ),
                    new Vector3(drawerWidth, drawerHeight * 0.94f, WardrobeLayout.Centimeters(drawer.FrontThicknessCm)),
                    frontMaterial);
                CreateSphere(drawerRoot, "Drawer handle", new Vector3(0f, drawerHeight / 2f, frontZ + 0.018f),
                    WardrobeLayout.Centimeters(drawer.HandleRadiusCm), handleMaterial);
            }
        }

        private void CreateHingedDoor(string doorName, int direction, Vector3 hingePosition, WardrobeLayout layout,
            bool hasMirror, bool startOpen, Material frontMaterial, Material mirrorMaterial, Material handleMaterial)
        {
            var doors = _specification.Geometry.Doors;
            var doorWidth = layout.HingedDoorWidth;
            var doorThickness = layout.DoorThickness;

            // The empty pivot sits on the hinge edge; rotating it swings the panel around that edge.
            var pivot = new GameObject(doorName + " hinge").transform;
            pivot.SetParent(_root, false);
            pivot.localPosition = hingePosition;
            var localDoorX = direction < 0 ? doorWidth / 2f : -doorWidth / 2f;
            CreatePart(pivot, doorName, new Vector3(localDoorX, 0f, 0f),
                new Vector3(doorWidth, layout.DoorHeight, doorThickness), frontMaterial);
            if (hasMirror)
            {
                // Keep the mirror under the same pivot and in the panel's local X so it swings with the panel.
                var mirrorX = localDoorX + direction * doorWidth * doors.MirrorOffsetRatio;
                CreatePart(pivot, doorName + " mirror", new Vector3(mirrorX, 0f, doorThickness / 2f + 0.017f),
                    new Vector3(doorWidth * doors.MirrorWidthRatio, layout.DoorHeight * 0.82f, 0.012f),
                    mirrorMaterial);
            }

            var handleX = direction < 0 ? doorWidth - 0.055f : -doorWidth + 0.055f;
            CreateSphere(pivot, doorName + " handle", new Vector3(handleX, 0f, doorThickness / 2f + 0.025f), 0.018f,
                handleMaterial);
            var openAngle = doors.HingedOpenDegrees * direction;
            _doorMotions.Add(DoorMotion.ForRotation(pivot, Quaternion.Euler(0f, openAngle, 0f), doors.OpenDamping,
                startOpen));
        }

        private void CreateSlidingDoor(string doorName, int direction, WardrobeLayout layout, bool hasMirror,
            bool startOpen, Material frontMaterial, Material mirrorMaterial, Material handleMaterial)
        {
            const float sideOverlap = 0.02f;
            var doors = _specification.Geometry.Doors;
            var doorWidth = layout.SlidingDoorWidth;
            var doorThickness = layout.DoorThickness;
            var closedX = direction * doorWidth * doors.SlidingClosedRatio;
            var panelWidth = doorWidth * 1.08f;
            var openDistance = Mathf.Min(
                doorWidth * doors.SlidingOpenRatio,
                doorWidth + layout.Thickness + panelWidth / 2f - sideOverlap);
            var openedX = direction * openDistance;
            // The two panels run on separate depth planes (tracks) so they can pass each other.
            var zOffset = direction < 0 ? 0f : doorThickness;
            var door = new GameObject(doorName).transform;
            door.SetParent(_root, false);
            door.localPosition = new Vector3(closedX, layout.DoorHeight / 2f + layout.Thickness,
                layout.Depth / 2f + doorThickness / 2f + zOffset);
            CreatePart(door, doorName + " panel", Vector3.zero,
                new Vector3(panelWidth, layout.DoorHeight, doorThickness), frontMaterial);
            if (hasMirror)
            {
                CreatePart(door, doorName + " mirror",
                    new Vector3(direction * doorWidth * (0.08f + doors.MirrorOffsetRatio), 0f,
                        doorThickness / 2f + 0.017f),
                    new Vector3(panelWidth * doors.MirrorWidthRatio, layout.DoorHeight * 0.82f, 0.012f),
                    mirrorMaterial);
            }

            CreatePart(door, doorName + " handle",
                new Vector3(direction * doorWidth * 0.505f, 0f, doorThickness / 2f + 0.025f),
                new Vector3(0.014f, 0.09f, 0.018f), handleMaterial);
            _doorMotions.Add(DoorMotion.ForPosition(door,
                new Vector3(openedX, door.localPosition.y, door.localPosition.z), doors.OpenDamping, startOpen));
        }

        private void CreateRail(Vector3 position, float length, float radius, Material material)
        {
            // Unity's cylinder primitive is 2 units tall along Y, so it is rotated onto X and scaled by length / 2.
            var rail = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            rail.name = "Hanging rail";
            rail.transform.SetParent(_root, false);
            rail.transform.localPosition = position;
            rail.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            rail.transform.localScale = new Vector3(radius * 2f, length / 2f, radius * 2f);
            rail.GetComponent<Renderer>().sharedMaterial = material;
        }

        private static void CreatePart(Transform parent, string name, Vector3 localPosition, Vector3 size,
            Material material)
        {
            // The cube primitive is 1 unit on each side, so its local scale is the part size in meters.
            var part = GameObject.CreatePrimitive(PrimitiveType.Cube);
            part.name = name;
            part.transform.SetParent(parent, false);
            part.transform.localPosition = localPosition;
            part.transform.localScale = size;
            part.GetComponent<Renderer>().sharedMaterial = material;
        }

        private static void CreateSphere(Transform parent, string name, Vector3 localPosition, float radius,
            Material material)
        {
            var sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            sphere.name = name;
            sphere.transform.SetParent(parent, false);
            sphere.transform.localPosition = localPosition;
            sphere.transform.localScale = Vector3.one * (radius * 2f);
            sphere.GetComponent<Renderer>().sharedMaterial = material;
        }
    }
}
