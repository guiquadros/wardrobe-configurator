using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.Rendering;
using WardrobeConfigurator.DTO;
using WardrobeConfigurator.Wardrobe;

namespace WardrobeConfigurator.Components
{
    public sealed class WardrobeDemoBootstrap : MonoBehaviour
    {
        [SerializeField]
        private bool showRuntimeControls = true;

        [SerializeField]
        private string configurationsApiUrl = "http://localhost:3000/api/configurations";

        private static readonly int LightWood = Shader.PropertyToID("_LightWood");
        private static readonly int DarkWood = Shader.PropertyToID("_DarkWood");
        private static readonly int GrainScale = Shader.PropertyToID("_GrainScale");
        private static readonly int Metallic = Shader.PropertyToID("_Metallic");
        private static readonly int Glossiness = Shader.PropertyToID("_Glossiness");

        private readonly List<DoorMotion> _doorMotions = new();
        private readonly List<Material> _generatedMaterials = new();
        private string _apiStatus = "Saved web designs: not loaded";
        private WardrobeConfiguration _configuration;
        private Vector2 _configuratorScroll;
        private GUISkin _configuratorSkin;
        private GUIStyle _configuratorTitleStyle;
        private bool _doorsOpen;
        private Material _backdropMaterial;
        private Material _floorMaterial;
        private WardrobeOrbitCamera _orbitCamera;
        private SavedConfiguration[] _savedConfigurations = Array.Empty<SavedConfiguration>();
        private WardrobeSpecification _specification;
        private Transform _wardrobeRoot;

        private void Start()
        {
            _specification = LoadSpecification();
            if (_specification == null)
            {
                enabled = false;
                return;
            }

            _configuration = new WardrobeConfiguration(_specification.Defaults);
            BuildEnvironment();
            RebuildWardrobe();
            StartCoroutine(LoadSavedConfigurations());
        }

        private void Update()
        {
            foreach (var t in _doorMotions)
            {
                t.Tick(_doorsOpen, Time.deltaTime);
            }

            if (Input.GetKeyDown(KeyCode.Space))
            {
                _doorsOpen = !_doorsOpen;
            }

            if (Input.GetKeyDown(KeyCode.R) && _orbitCamera != null)
            {
                _orbitCamera.ResetView();
            }
        }

        private void OnDestroy()
        {
            if (_configuratorSkin != null)
            {
                Destroy(_configuratorSkin);
            }

            if (_backdropMaterial != null)
            {
                Destroy(_backdropMaterial);
            }

            if (_floorMaterial != null)
            {
                Destroy(_floorMaterial);
            }
        }

        private void OnGUI()
        {
            if (!showRuntimeControls || _specification == null || _configuration == null)
            {
                return;
            }

            if (_configuratorSkin == null)
            {
                _configuratorSkin = CreateConfiguratorSkin(GUI.skin);
                _configuratorTitleStyle = new GUIStyle(_configuratorSkin.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontSize = 24,
                    fontStyle = FontStyle.Bold
                };
                var titleColor = new Color(0.18f, 0.15f, 0.12f);
                _configuratorTitleStyle.normal.textColor = titleColor;
                _configuratorTitleStyle.hover.textColor = titleColor;
                _configuratorTitleStyle.active.textColor = titleColor;
                _configuratorTitleStyle.focused.textColor = titleColor;
            }

            var originalSkin = GUI.skin;
            GUI.skin = _configuratorSkin;

            var panelWidth = GetConfiguratorPanelWidth();
            _orbitCamera?.SetViewportHorizontalOffsetRatio(GetConfiguratorHorizontalOffsetRatio());
            var panelHeight = Screen.height - 32f;
            var panelRect = new Rect(16f, 16f, panelWidth, panelHeight);
            GUI.Box(panelRect, GUIContent.none, GUI.skin.box);
            GUI.Label(new Rect(panelRect.x + 10f, panelRect.y + 4f, panelRect.width - 20f, 34f),
                "Wardrobe configurator", _configuratorTitleStyle);
            GUILayout.BeginArea(new Rect(panelRect.x + 12f, panelRect.y + 42f, panelRect.width - 24f,
                panelRect.height - 54f));
            _configuratorScroll = GUILayout.BeginScrollView(
                _configuratorScroll,
                false,
                true,
                GUILayout.Width(panelWidth - 24f),
                GUILayout.Height(panelHeight - 54f));
            GUILayout.Label("Shared recipe v" + _specification.SchemaVersion + " · " + _specification.Unit);
            GUILayout.Space(6f);

            var newWidth = DrawDimension("Width", _configuration.Width, _specification.Dimensions.Width);
            var newHeight = DrawDimension("Height", _configuration.Height, _specification.Dimensions.Height);
            var newDepth = DrawDimension("Depth", _configuration.Depth, _specification.Dimensions.Depth);
            if (!Mathf.Approximately(newWidth, _configuration.Width) ||
                !Mathf.Approximately(newHeight, _configuration.Height) ||
                !Mathf.Approximately(newDepth, _configuration.Depth))
            {
                _configuration.Width = newWidth;
                _configuration.Height = newHeight;
                _configuration.Depth = newDepth;
                RebuildWardrobe();
            }

            GUILayout.Space(8f);
            GUILayout.Label("Finish");
            GUILayout.BeginHorizontal();
            foreach (var finish in _specification.Finishes)
            {
                if (finish.Id == "painted")
                {
                    continue;
                }

                if (GUILayout.Toggle(_configuration.Finish == finish.Id, finish.Label, GUI.skin.button))
                {
                    SetFinish(finish.Id);
                }
            }

            GUILayout.EndHorizontal();

            GUILayout.Space(8f);
            GUILayout.Label("Door Color");
            GUILayout.Label("Color");
            GUILayout.BeginHorizontal();
            foreach (var color in _specification.AccentColors)
            {
                var previousBackgroundColor = GUI.backgroundColor;
                GUI.backgroundColor = ParseColor(color.Value);
                if (GUILayout.Toggle(_configuration.AccentColor == color.Value, color.Name, GUI.skin.button,
                        GUILayout.MinWidth(72f), GUILayout.Height(38f)))
                {
                    SetAccentColor(color.Value);
                }

                GUI.backgroundColor = previousBackgroundColor;
            }

            GUILayout.EndHorizontal();

            GUILayout.Space(8f);
            GUILayout.Label("Doors");
            GUILayout.BeginHorizontal();
            if (GUILayout.Toggle(_configuration.DoorStyle == "hinged", "Hinged", GUI.skin.button))
            {
                SetDoorStyle("hinged");
            }

            if (GUILayout.Toggle(_configuration.DoorStyle == "sliding", "Sliding", GUI.skin.button))
            {
                SetDoorStyle("sliding");
            }

            GUILayout.EndHorizontal();
            if (GUILayout.Button(_doorsOpen ? "Close doors" : "Open doors fully"))
            {
                _doorsOpen = !_doorsOpen;
            }

            GUILayout.Space(8f);
            GUILayout.Label("Interior");
            GUILayout.BeginHorizontal();
            if (GUILayout.Toggle(_configuration.InteriorLayout == "hanging", "Hanging", GUI.skin.button))
            {
                SetInteriorLayout("hanging");
            }

            if (GUILayout.Toggle(_configuration.InteriorLayout == "mixed", "Mixed", GUI.skin.button))
            {
                SetInteriorLayout("mixed");
            }

            if (GUILayout.Toggle(_configuration.InteriorLayout == "shelves", "Shelves", GUI.skin.button))
            {
                SetInteriorLayout("shelves");
            }

            GUILayout.EndHorizontal();

            GUILayout.Label("Drawers: " + _configuration.DrawerCount);
            var newDrawerCount = Mathf.RoundToInt(GUILayout.HorizontalSlider(_configuration.DrawerCount, 0f, 4f));
            if (newDrawerCount != _configuration.DrawerCount)
            {
                _configuration.DrawerCount = newDrawerCount;
                _doorsOpen = true;
                RebuildWardrobe(true);
            }

            GUILayout.Label("Drawer position");
            var wasGuiEnabled = GUI.enabled;
            GUI.enabled = wasGuiEnabled && _configuration.DrawerCount > 0;
            GUILayout.BeginHorizontal();
            if (GUILayout.Button(
                    _configuration.DrawerPosition == "bottom" ? "Bottom (selected)" : "Bottom",
                    GUI.skin.button))
            {
                SetDrawerPosition("bottom");
            }

            if (GUILayout.Button(
                    _configuration.DrawerPosition == "middle" ? "Middle (selected)" : "Middle",
                    GUI.skin.button))
            {
                SetDrawerPosition("middle");
            }

            GUILayout.EndHorizontal();
            GUI.enabled = wasGuiEnabled;

            GUILayout.Space(8f);
            GUILayout.Label("Mirror");
            GUILayout.Label("Mirror placement");
            GUILayout.BeginHorizontal();
            DrawMirrorButton("none", "None");
            DrawMirrorButton("full", "Both doors");
            DrawMirrorButton("left", "Left door");
            DrawMirrorButton("right", "Right door");
            GUILayout.EndHorizontal();

            if (GUILayout.Button("Reset camera (R)"))
            {
                _orbitCamera?.ResetView();
            }

            GUILayout.Label("Right-drag to orbit · scroll to zoom · Space toggles doors");
            
            GUILayout.Space(16f);
            
            GUILayout.BeginVertical("box");
            {
                GUILayout.Label("<b>Your design</b>");

                GUILayout.Space(25f);
                
                GUILayout.BeginVertical("box");
                {
                    GUILayout.Label("<b>Load</b>");
                    if (GUILayout.Button("Load Saved Designs"))
                    {
                        StartCoroutine(LoadSavedConfigurations());
                    }

                    GUILayout.Space(16f);
                    
                    GUILayout.Label(_apiStatus);

                    if (_savedConfigurations.Length > 0)
                    {
                        foreach (var saved in _savedConfigurations)
                        {
                            if (GUILayout.Button(saved.Name + " · " + saved.Width + " × " + saved.Height + " × " +
                                                 saved.Depth + " cm · " + saved.DrawerCount + " drawers"))
                            {
                                ApplySavedConfiguration(saved);
                            }
                        }
                    }
                }
                GUILayout.EndVertical();

                GUILayout.Space(25f);

                GUILayout.BeginVertical("box");
                {
                    GUILayout.Label("<b>Save</b>");
                    GUILayout.BeginHorizontal();
                    GUILayout.Label("Design name", GUILayout.Width(110f));
                    _configuration.Name = GUILayout.TextField(_configuration.Name, 48);
                    GUILayout.EndHorizontal();
                    if (GUILayout.Button("Save Current Design"))
                    {
                        StartCoroutine(SaveConfiguration());
                    }
                }
                GUILayout.EndVertical();
            }
            GUILayout.EndVertical();
            
            GUILayout.Space(16f);
            GUILayout.EndScrollView();
            GUILayout.EndArea();
            GUI.skin = originalSkin;
        }

        private static GUISkin CreateConfiguratorSkin(GUISkin source)
        {
            var skin = Instantiate(source);
            skin.label.fontSize = 21;
            skin.button.fontSize = 20;
            skin.button.fixedHeight = 46f;
            skin.button.padding = new RectOffset(12, 12, 10, 10);
            skin.textField.fontSize = 20;
            skin.textField.fixedHeight = 44f;
            skin.window.fontSize = 24;
            skin.horizontalSlider.fixedHeight = 30f;
            skin.horizontalSliderThumb.fixedWidth = 22f;
            skin.horizontalSliderThumb.fixedHeight = 34f;
            skin.verticalScrollbar.fixedWidth = 16f;
            skin.verticalScrollbarThumb.fixedHeight = 0f;
            return skin;
        }

        private static float GetConfiguratorPanelWidth()
        {
            return Mathf.Min(Screen.width - 32f, Mathf.Min(560f, Mathf.Max(430f, Screen.width * 0.34f)));
        }

        private float GetConfiguratorHorizontalOffsetRatio()
        {
            return Screen.width > 0f && showRuntimeControls
                ? GetConfiguratorPanelWidth() / (2f * Screen.width)
                : 0f;
        }

        private WardrobeSpecification LoadSpecification()
        {
            var asset = Resources.Load<TextAsset>("Formify/wardrobe-spec");
            if (asset == null)
            {
                Debug.LogError("The shared wardrobe specification could not be loaded from Resources/Formify.");
                return null;
            }

            var parsed = JsonUtility.FromJson<WardrobeSpecification>(asset.text);
            if (parsed == null || parsed.SchemaVersion < 1 || parsed.Defaults == null || parsed.Geometry == null)
            {
                Debug.LogError("The shared wardrobe specification is invalid.");
                return null;
            }

            return parsed;
        }

        private void BuildEnvironment()
        {
            var backgroundColor = ParseColor("#e9e5dd");
            ConfigureStudioAmbientLight();
            CreateDirectionalLight(
                "Warm key light",
                ParseColor("#fff8f0"),
                0.72f,
                Quaternion.LookRotation(new Vector3(-3f, -6f, -5f)),
                LightShadows.Soft,
                0.36f);
            CreateDirectionalLight(
                "Cool fill light",
                ParseColor("#dbe4ed"),
                0.28f,
                Quaternion.LookRotation(new Vector3(-4f, -3f, 4f)),
                LightShadows.None,
                0f);

            var cameraObject = new GameObject("Demo Camera");
            var camera = cameraObject.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = backgroundColor;
            camera.fieldOfView = 34f;
            camera.allowHDR = true;
            cameraObject.tag = "MainCamera";
            cameraObject.AddComponent<AudioListener>();
            _orbitCamera = cameraObject.AddComponent<WardrobeOrbitCamera>();

            var backdrop = GameObject.CreatePrimitive(PrimitiveType.Plane);
            backdrop.name = "Paper studio backdrop";
            backdrop.transform.position = new Vector3(0f, 10f, -10f);
            backdrop.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            backdrop.transform.localScale = new Vector3(40f, 1f, 2f);
            var backdropRenderer = backdrop.GetComponent<Renderer>();
            backdropRenderer.shadowCastingMode = ShadowCastingMode.Off;
            backdropRenderer.receiveShadows = false;
            _backdropMaterial = new Material(Shader.Find("Unlit/Color"))
            {
                color = backgroundColor
            };
            backdropRenderer.sharedMaterial = _backdropMaterial;

            var floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
            floor.name = "Grey studio floor";
            floor.transform.position = new Vector3(0f, -0.01f, 0f);
            floor.transform.localScale = new Vector3(20f, 1f, 20f);
            _floorMaterial = CreateStandardMaterial(new MaterialSpecification
            {
                Color = "#c8c6c5",
                Metalness = 0f,
                Roughness = 0.95f
            });
            _generatedMaterials.Remove(_floorMaterial);
            floor.GetComponent<Renderer>().sharedMaterial = _floorMaterial;
        }

        private static void ConfigureStudioAmbientLight()
        {
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = ParseColor("#aaa39a");
            RenderSettings.ambientEquatorColor = ParseColor("#827c73");
            RenderSettings.ambientGroundColor = ParseColor("#5b554e");
            RenderSettings.ambientIntensity = 0.8f;
            RenderSettings.reflectionIntensity = 0.55f;
        }

        private static void CreateDirectionalLight(string name, Color color, float intensity, Quaternion rotation,
            LightShadows shadows, float shadowStrength)
        {
            var lightObject = new GameObject(name);
            var light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = color;
            light.intensity = intensity;
            light.shadows = shadows;
            light.shadowStrength = shadowStrength;
            light.shadowBias = 0.03f;
            light.shadowNormalBias = 0.35f;
            lightObject.transform.rotation = rotation;
        }

        private void RebuildWardrobe(bool? doorsInitiallyOpen = null)
        {
            var startOpen = doorsInitiallyOpen ?? _doorsOpen;
            if (_wardrobeRoot != null)
            {
                Destroy(_wardrobeRoot.gameObject);
            }

            foreach (var material in _generatedMaterials)
            {
                Destroy(material);
            }

            _generatedMaterials.Clear();
            _doorMotions.Clear();

            _wardrobeRoot = new GameObject("Procedural wardrobe").transform;
            var bodyMaterial = CreateBodyMaterial();
            var doorFinish = _specification.Materials.Door;
            doorFinish.Color = _configuration.AccentColor;
            var frontMaterial = CreateStandardMaterial(doorFinish);
            var metalMaterial = CreateStandardMaterial(_specification.Materials.Metal);
            var hardwareMaterial = CreateStandardMaterial(_specification.Materials.Hardware);
            var mirrorMaterial = CreateStandardMaterial(_specification.Materials.Mirror);

            var width = Centimeters(_configuration.Width);
            var height = Centimeters(_configuration.Height);
            var depth = Centimeters(_configuration.Depth);
            var geometry = _specification.Geometry;
            var thickness = Centimeters(geometry.PanelThicknessCm);
            var shelfThickness = Centimeters(geometry.ShelfThicknessCm);
            var doorThickness = Centimeters(geometry.DoorThicknessCm);
            var innerWidth = width - thickness * 2f;
            var bodyHeight = height - thickness;
            var shelfDepth = depth - thickness * 2f - 0.025f;
            var doorWidth = innerWidth / 2f;
            var hingedDoorWidth = (innerWidth - Centimeters(geometry.Doors.HingedGapCm)) / 2f;
            var doorHeight = height - thickness * 2f;
            var variables = BuildVariables(width, height, depth, thickness, shelfThickness, innerWidth, bodyHeight,
                shelfDepth);

            foreach (var part in _specification.BoxParts)
            {
                if (!PartSupportsLayout(part, _configuration.InteriorLayout))
                {
                    continue;
                }

                CreatePart(
                    _wardrobeRoot,
                    part.Label,
                    EvaluateVector(part.Position, variables),
                    EvaluateVector(part.Size, variables),
                    bodyMaterial);
            }

            if (_configuration.InteriorLayout != "shelves")
            {
                var railRatio = _configuration.InteriorLayout == "mixed"
                    ? geometry.MixedRailRatio
                    : geometry.HangingRailRatio;
                CreateRail(new Vector3(0f, bodyHeight * railRatio, 0f), innerWidth * 0.88f,
                    Centimeters(geometry.RailRadiusCm), metalMaterial);
            }

            BuildDrawers(bodyMaterial, frontMaterial, hardwareMaterial, bodyHeight, innerWidth, depth, thickness);

            var leftMirror = _configuration.Mirror == "full" || _configuration.Mirror == "left";
            var rightMirror = _configuration.Mirror == "full" || _configuration.Mirror == "right";
            // The Unity front view mirrors the web renderer's horizontal axis.
            if (_configuration.DoorStyle == "hinged")
            {
                CreateHingedDoor("Left door", 1,
                    new Vector3(width / 2f - thickness, height / 2f, depth / 2f + doorThickness / 2f),
                    hingedDoorWidth, doorHeight, doorThickness, leftMirror, startOpen, frontMaterial, mirrorMaterial,
                    hardwareMaterial);
                CreateHingedDoor("Right door", -1,
                    new Vector3(-width / 2f + thickness, height / 2f, depth / 2f + doorThickness / 2f),
                    hingedDoorWidth, doorHeight, doorThickness, rightMirror, startOpen, frontMaterial, mirrorMaterial,
                    hardwareMaterial);
            }
            else
            {
                CreateSlidingDoor("Left sliding door", 1, depth, doorWidth, doorHeight, doorThickness, thickness,
                    leftMirror,
                    startOpen, frontMaterial, mirrorMaterial, hardwareMaterial);
                CreateSlidingDoor("Right sliding door", -1, depth, doorWidth, doorHeight, doorThickness, thickness,
                    rightMirror,
                    startOpen, frontMaterial, mirrorMaterial, hardwareMaterial);
            }

            _orbitCamera?.SetTarget(new Vector3(0f, height * 0.5f, 0f));
        }

        private IEnumerator LoadSavedConfigurations()
        {
            _apiStatus = "<b>Loading saved designs…</b>";
            using var request = UnityWebRequest.Get(configurationsApiUrl);
            request.timeout = 10;
            yield return request.SendWebRequest();
            if (request.result != UnityWebRequest.Result.Success)
            {
                _apiStatus = $"<color=red><b>Could not reach web API: {request.error}</b></color>";
                yield break;
            }

            var response = JsonUtility.FromJson<SavedConfigurationList>(request.downloadHandler.text);
            _savedConfigurations = response is { Configurations: not null }
                ? response.Configurations
                : Array.Empty<SavedConfiguration>();
            _apiStatus = _savedConfigurations.Length == 0
                ? "<color=green><b>Web API connected · no saved designs yet</b></color>"
                : "<color=green><b>Web API connected · " + _savedConfigurations.Length + " saved design(s):</b></color>";
        }

        private IEnumerator SaveConfiguration()
        {
            if (string.IsNullOrWhiteSpace(_configuration.Name))
            {
                _apiStatus = "<b>Enter a name before saving</b>";
                yield break;
            }

            var payload = new ConfigurationRequest
            {
                Version = _specification.SchemaVersion,
                Name = _configuration.Name.Trim(),
                Width = _configuration.Width,
                Height = _configuration.Height,
                Depth = _configuration.Depth,
                Finish = _configuration.Finish,
                AccentColor = _configuration.AccentColor,
                DoorStyle = _configuration.DoorStyle,
                Mirror = _configuration.Mirror,
                InteriorLayout = _configuration.InteriorLayout,
                DrawerCount = _configuration.DrawerCount,
                DrawerPosition = _configuration.DrawerPosition
            };
            var json = JsonUtility.ToJson(payload);
            using (var request = new UnityWebRequest(configurationsApiUrl, UnityWebRequest.kHttpVerbPOST))
            {
                request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(json));
                request.downloadHandler = new DownloadHandlerBuffer();
                request.SetRequestHeader("Content-Type", "application/json");
                request.timeout = 10;
                _apiStatus = "Saving design…";
                yield return request.SendWebRequest();
                if (request.result != UnityWebRequest.Result.Success)
                {
                    _apiStatus = "<b>Could not save design: " + request.error + "</b>";
                    yield break;
                }

                _apiStatus = "<b>Design saved to web configurations</b>";
            }

            yield return LoadSavedConfigurations();
        }

        private void ApplySavedConfiguration(SavedConfiguration saved)
        {
            _configuration.Width = saved.Width;
            _configuration.Height = saved.Height;
            _configuration.Depth = saved.Depth;
            _configuration.Finish = saved.Finish;
            _configuration.AccentColor = saved.AccentColor;
            _configuration.DoorStyle = saved.DoorStyle;
            _configuration.Mirror = saved.Mirror;
            _configuration.InteriorLayout = saved.InteriorLayout;
            _configuration.DrawerCount = saved.DrawerCount;
            _configuration.DrawerPosition =
                saved.DrawerPosition == "middle" || saved.DrawerPosition == "top" ? "middle" : "bottom";
            _configuration.Name = saved.Name;
            RebuildWardrobe();
        }

        private Dictionary<string, float> BuildVariables(float width, float height, float depth, float thickness,
            float shelfThickness, float innerWidth, float bodyHeight, float shelfDepth)
        {
            return new Dictionary<string, float>
            {
                { "zero", 0f },
                { "width", width },
                { "height", height },
                { "depth", depth },
                { "thickness", thickness },
                { "halfWidth", width / 2f },
                { "halfHeight", height / 2f },
                { "halfDepth", depth / 2f },
                { "halfThickness", thickness / 2f },
                { "innerWidth", innerWidth },
                { "bodyHeight", bodyHeight },
                { "shelfDepth", shelfDepth },
                { "shelfThickness", shelfThickness },
                { "shelfLowY", bodyHeight * _specification.Geometry.ShelfLowRatio },
                { "shelfHighY", bodyHeight * _specification.Geometry.ShelfHighRatio },
                { "shelfMiddleY", bodyHeight * _specification.Geometry.ShelfMiddleRatio }
            };
        }

        private void BuildDrawers(Material bodyMaterial, Material frontMaterial, Material handleMaterial,
            float bodyHeight, float innerWidth, float depth, float thickness)
        {
            if (_configuration.DrawerCount == 0)
            {
                return;
            }

            var drawer = _specification.Geometry.Drawer;
            var startRatio = _configuration.DrawerPosition == "middle"
                ? drawer.MiddleRatio
                : drawer.BottomRatio;
            var drawerHeight = Mathf.Min(Centimeters(drawer.MaxHeightCm), bodyHeight * drawer.HeightRatio);
            var drawerDepth = Mathf.Max(Centimeters(drawer.MinimumDepthCm), depth - thickness * 2f - 0.12f);
            var drawerWidth = innerWidth * 0.94f;
            var frontZ = depth / 2f - thickness - Centimeters(drawer.FrontInsetCm);

            for (var index = 0; index < _configuration.DrawerCount; index++)
            {
                var y = bodyHeight * startRatio + drawerHeight * index;
                var drawerRoot = new GameObject("Drawer " + (index + 1)).transform;
                drawerRoot.SetParent(_wardrobeRoot, false);
                drawerRoot.localPosition = new Vector3(0f, y, 0f);
                CreatePart(drawerRoot, "Drawer box", new Vector3(0f, drawerHeight / 2f, 0f),
                    new Vector3(drawerWidth * 0.96f, drawerHeight, drawerDepth), bodyMaterial);
                CreatePart(drawerRoot, "Drawer front", new Vector3(0f, drawerHeight / 2f, frontZ),
                    new Vector3(drawerWidth, drawerHeight * 0.94f, Centimeters(drawer.FrontThicknessCm)),
                    frontMaterial);
                CreateSphere(drawerRoot, "Drawer handle", new Vector3(0f, drawerHeight / 2f, frontZ + 0.018f),
                    Centimeters(drawer.HandleRadiusCm), handleMaterial);
            }
        }

        private void CreateHingedDoor(string doorName, int direction, Vector3 hingePosition, float doorWidth,
            float doorHeight,
            float doorThickness, bool hasMirror, bool startOpen, Material frontMaterial, Material mirrorMaterial,
            Material handleMaterial)
        {
            var pivot = new GameObject(doorName + " hinge").transform;
            pivot.SetParent(_wardrobeRoot, false);
            pivot.localPosition = hingePosition;
            var localDoorX = direction < 0 ? doorWidth / 2f : -doorWidth / 2f;
            CreatePart(pivot, doorName, new Vector3(localDoorX, 0f, 0f),
                new Vector3(doorWidth, doorHeight, doorThickness),
                frontMaterial);
            if (hasMirror)
            {
                // The hinge is the pivot, not the door centre. Keep the mirror in the
                // same local X position as its panel so it swings with that panel.
                var mirrorX = localDoorX +
                              direction * doorWidth * _specification.Geometry.Doors.MirrorOffsetRatio;
                CreatePart(pivot, doorName + " mirror", new Vector3(mirrorX, 0f, doorThickness / 2f + 0.017f),
                    new Vector3(doorWidth * _specification.Geometry.Doors.MirrorWidthRatio,
                        doorHeight * 0.82f, 0.012f), mirrorMaterial);
            }

            var handleX = direction < 0 ? doorWidth - 0.055f : -doorWidth + 0.055f;
            CreateSphere(pivot, doorName + " handle", new Vector3(handleX, 0f, doorThickness / 2f + 0.025f), 0.018f,
                handleMaterial);
            var openAngle = _specification.Geometry.Doors.HingedOpenDegrees * direction;
            _doorMotions.Add(DoorMotion.ForRotation(pivot, Quaternion.Euler(0f, openAngle, 0f),
                _specification.Geometry.Doors.OpenDamping, startOpen));
        }

        private void CreateSlidingDoor(
            string doorName,
            int direction,
            float depth,
            float doorWidth,
            float doorHeight,
            float doorThickness,
            float panelThickness,
            bool hasMirror,
            bool startOpen,
            Material frontMaterial,
            Material mirrorMaterial,
            Material handleMaterial)
        {
            var closedX = direction * doorWidth * _specification.Geometry.Doors.SlidingClosedRatio;
            var panelWidth = doorWidth * 1.08f;
            const float sideOverlap = 0.02f;
            var openDistance = Mathf.Min(
                doorWidth * _specification.Geometry.Doors.SlidingOpenRatio,
                doorWidth + panelThickness + panelWidth / 2f - sideOverlap);
            var openedX = direction * openDistance;
            var zOffset = direction < 0 ? 0f : doorThickness;
            var door = new GameObject(doorName).transform;
            door.SetParent(_wardrobeRoot, false);
            door.localPosition = new Vector3(closedX,
                doorHeight / 2f + Centimeters(_specification.Geometry.PanelThicknessCm),
                depth / 2f + doorThickness / 2f + zOffset);
            CreatePart(door, doorName + " panel", Vector3.zero,
                new Vector3(panelWidth, doorHeight, doorThickness),
                frontMaterial);
            if (hasMirror)
            {
                CreatePart(door, doorName + " mirror",
                    new Vector3(
                        direction * doorWidth * (0.08f + _specification.Geometry.Doors.MirrorOffsetRatio),
                        0f, doorThickness / 2f + 0.017f),
                    new Vector3(panelWidth * _specification.Geometry.Doors.MirrorWidthRatio,
                        doorHeight * 0.82f, 0.012f), mirrorMaterial);
            }

            CreatePart(door, doorName + " handle",
                new Vector3(direction * doorWidth * 0.505f, 0f, doorThickness / 2f + 0.025f),
                new Vector3(0.014f, 0.09f, 0.018f), handleMaterial);
            _doorMotions.Add(DoorMotion.ForPosition(door,
                new Vector3(openedX, door.localPosition.y, door.localPosition.z),
                _specification.Geometry.Doors.OpenDamping, startOpen));
        }

        private void CreateRail(Vector3 position, float length, float radius, Material material)
        {
            var rail = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            rail.name = "Hanging rail";
            rail.transform.SetParent(_wardrobeRoot, false);
            rail.transform.localPosition = position;
            rail.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            rail.transform.localScale = new Vector3(radius * 2f, length / 2f, radius * 2f);
            rail.GetComponent<Renderer>().sharedMaterial = material;
        }

        private static void CreatePart(Transform parent, string name, Vector3 localPosition, Vector3 size,
            Material material)
        {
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

        private Material CreateBodyMaterial()
        {
            var finish = FindFinish(_configuration.Finish);
            if (finish.Kind == "paint")
            {
                return CreateStandardMaterial(new MaterialSpecification
                {
                    Color = finish.BaseColor,
                    Roughness = finish.Roughness
                });
            }

            var shader = Shader.Find("Formify/Procedural Wood");
            if (!shader)
            {
                throw new InvalidOperationException("Shader 'Formify/Procedural Wood' was not found.");
            }

            var material = new Material(shader)
            {
                name = finish.Label + " procedural material"
            };
            material.SetColor(LightWood, ParseColor(finish.LightWood));
            material.SetColor(DarkWood, ParseColor(finish.DarkWood));
            material.SetFloat(GrainScale, finish.GrainScale);
            _generatedMaterials.Add(material);

            return material;
        }

        private Material CreateStandardMaterial(MaterialSpecification source)
        {
            var material = new Material(Shader.Find("Standard"))
            {
                color = ParseColor(source.Color)
            };
            material.SetFloat(Metallic, source.Metalness);
            material.SetFloat(Glossiness, 1f - source.Roughness);
            _generatedMaterials.Add(material);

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

        private static bool PartSupportsLayout(BoxPartSpecification part, string layout)
        {
            if (part.Layouts == null || part.Layouts.Length == 0)
            {
                return true;
            }

            foreach (var supportedLayout in part.Layouts)
            {
                if (supportedLayout == layout)
                {
                    return true;
                }
            }

            return false;
        }

        private static Vector3 EvaluateVector(string[] expressions, Dictionary<string, float> variables)
        {
            return new Vector3(
                EvaluateLinearExpression(expressions[0], variables),
                EvaluateLinearExpression(expressions[1], variables),
                EvaluateLinearExpression(expressions[2], variables));
        }

        private static float EvaluateLinearExpression(string expression, Dictionary<string, float> variables)
        {
            var compact = expression.Replace(" ", string.Empty);
            var total = 0f;
            var index = 0;
            while (index < compact.Length)
            {
                var sign = 1f;
                if (compact[index] == '+' || compact[index] == '-')
                {
                    sign = compact[index] == '-' ? -1f : 1f;
                    index++;
                }

                var start = index;
                while (index < compact.Length && compact[index] != '+' && compact[index] != '-')
                {
                    index++;
                }

                var token = compact.Substring(start, index - start);
                if (!float.TryParse(token, NumberStyles.Float, CultureInfo.InvariantCulture, out var value) &&
                    !variables.TryGetValue(token, out value))
                {
                    throw new InvalidOperationException("Unknown wardrobe recipe value: " + token);
                }

                total += sign * value;
            }

            return total;
        }

        private float DrawDimension(string label, float value, DimensionSpecification limit)
        {
            GUILayout.Label(label + ": " + value.ToString("0", CultureInfo.InvariantCulture) + " cm");
            var raw = GUILayout.HorizontalSlider(value, limit.Min, limit.Max);
            var stepped = Mathf.Round(raw / limit.Step) * limit.Step;
            return Mathf.Clamp(stepped, limit.Min, limit.Max);
        }

        private void DrawMirrorButton(string value, string label)
        {
            if (GUILayout.Toggle(_configuration.Mirror == value, label, GUI.skin.button))
            {
                SetMirror(value);
            }
        }

        private void SetAccentColor(string value)
        {
            if (_configuration.AccentColor == value)
            {
                return;
            }

            _configuration.AccentColor = value;
            RebuildWardrobe();
        }

        private void SetFinish(string value)
        {
            if (_configuration.Finish == value)
            {
                return;
            }

            _configuration.Finish = value;
            RebuildWardrobe();
        }

        private void SetDoorStyle(string value)
        {
            if (_configuration.DoorStyle == value)
            {
                return;
            }

            _configuration.DoorStyle = value;
            RebuildWardrobe();
        }

        private void SetInteriorLayout(string value)
        {
            if (_configuration.InteriorLayout == value)
            {
                return;
            }

            _configuration.InteriorLayout = value;
            RebuildWardrobe();
        }

        private void SetDrawerPosition(string value)
        {
            var positionChanged = _configuration.DrawerPosition != value;
            _configuration.DrawerPosition = value;
            _doorsOpen = true;
            if (positionChanged)
            {
                RebuildWardrobe(true);
            }
        }

        private void SetMirror(string value)
        {
            if (_configuration.Mirror == value)
            {
                return;
            }

            _configuration.Mirror = value;
            RebuildWardrobe();
        }

        private static float Centimeters(float value)
        {
            return value / 100f;
        }

        private static Color ParseColor(string htmlColor)
        {
            return ColorUtility.TryParseHtmlString(htmlColor, out var color) ? color : Color.magenta;
        }
    }
}