using System;
using System.Collections;
using System.Globalization;
using UnityEngine;
using UnityEngine.Rendering;
using WardrobeConfigurator.Api;
using WardrobeConfigurator.DTO;
using WardrobeConfigurator.Wardrobe;

namespace WardrobeConfigurator.Components
{
    /// <summary>
    /// Composition root of the demo scene: loads the shared recipe, creates the studio (camera, lights, floor),
    /// rebuilds the wardrobe when the configuration changes, and draws the runtime configurator panel.
    /// Mesh construction lives in <see cref="WardrobeBuilder"/> and HTTP calls in
    /// <see cref="ConfigurationsApiClient"/>.
    /// </summary>
    public sealed class WardrobeDemoBootstrap : MonoBehaviour
    {
        [SerializeField]
        private bool showRuntimeControls = true;

        [SerializeField]
        private string configurationsApiUrl = "http://localhost:3000/api/configurations";

        private string _activeSavedId;
        private ConfigurationsApiClient _apiClient;
        private bool _apiRequestInProgress;
        private string _apiStatus = "Saved web designs: not loaded";
        private Material _backdropMaterial;
        private WardrobeBuilder _builder;
        private WardrobeConfiguration _configuration;
        private Vector2 _configuratorScroll;
        private GUISkin _configuratorSkin;
        private GUIStyle _configuratorTitleStyle;
        private bool _doorsOpen;
        private Material _floorMaterial;
        private WardrobeOrbitCamera _orbitCamera;
        private SavedConfiguration[] _savedConfigurations = Array.Empty<SavedConfiguration>();
        private WardrobeSpecification _specification;

        private void Start()
        {
            _specification = SpecificationLoader.LoadFromResources();
            if (_specification == null)
            {
                enabled = false;
                return;
            }

            _configuration = new WardrobeConfiguration(_specification.Defaults);
            _builder = new WardrobeBuilder(_specification);
            _apiClient = new ConfigurationsApiClient(configurationsApiUrl);
            BuildEnvironment();
            RebuildWardrobe();
            StartCoroutine(RefreshSavedConfigurations());
        }

        private void Update()
        {
            foreach (var doorMotion in _builder.DoorMotions)
            {
                doorMotion.Tick(_doorsOpen, Time.deltaTime);
            }

            // Ignore hotkeys while an IMGUI text field has focus (for example, typing a design name with spaces).
            if (GUIUtility.keyboardControl != 0)
            {
                return;
            }

            if (Input.GetKeyDown(KeyCode.Space))
            {
                _doorsOpen = !_doorsOpen;
            }

            if (Input.GetKeyDown(KeyCode.R) && _orbitCamera)
            {
                _orbitCamera.ResetView();
            }
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            // Designs can also be saved or deleted from the web app, so refresh when Unity regains focus.
            if (hasFocus && _apiClient != null && !_apiRequestInProgress)
            {
                StartCoroutine(RefreshSavedConfigurations());
            }
        }

        private void OnDestroy()
        {
            _builder?.Clear();

            if (_configuratorSkin)
            {
                Destroy(_configuratorSkin);
            }

            if (_backdropMaterial)
            {
                Destroy(_backdropMaterial);
            }

            if (_floorMaterial)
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

            if (!_configuratorSkin)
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
            if (_orbitCamera)
            {
                _orbitCamera.SetViewportHorizontalOffsetRatio(GetConfiguratorHorizontalOffsetRatio());
            }

            var panelHeight = Screen.height - 32f;
            var panelRect = new Rect(16f, 16f, panelWidth, panelHeight);
            GUI.Box(panelRect, GUIContent.none, GUI.skin.box);
            GUI.Label(new Rect(panelRect.x + 10f, panelRect.y + 4f, panelRect.width - 20f, 34f),
                "Wardrobe configurator", _configuratorTitleStyle);
            GUILayout.BeginArea(new Rect(panelRect.x + 12f, panelRect.y + 42f, panelRect.width - 24f,
                panelRect.height - 54f));
            // No horizontal scrollbar: the panel is sized for its rows, and long design names clip instead.
            _configuratorScroll = GUILayout.BeginScrollView(
                _configuratorScroll,
                false,
                true,
                GUIStyle.none,
                GUI.skin.verticalScrollbar,
                GUILayout.Width(panelWidth - 24f),
                GUILayout.Height(panelHeight - 54f));
            GUILayout.Label("Shared recipe v" + _specification.SchemaVersion + " · " + _specification.Unit);
            GUILayout.Space(6f);

            DrawProductControls();
            GUILayout.Space(16f);
            DrawSavedDesignControls();

            GUILayout.Space(16f);
            GUILayout.EndScrollView();
            GUILayout.EndArea();
            GUI.skin = originalSkin;
        }

        private void DrawProductControls()
        {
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
                GUI.backgroundColor = MaterialFactory.ParseColor(color.Value);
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
            var newDrawerCount = Mathf.RoundToInt(
                GUILayout.HorizontalSlider(_configuration.DrawerCount, 0f, _specification.Limits.MaxDrawerCount));
            if (newDrawerCount != _configuration.DrawerCount)
            {
                _configuration.DrawerCount = newDrawerCount;
                // Drawer edits are an interior-inspection action, so show the interior.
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

            if (GUILayout.Button("Reset camera (R)") && _orbitCamera)
            {
                _orbitCamera.ResetView();
            }

            GUILayout.Label("Right-drag to orbit · scroll to zoom · Space toggles doors");
        }

        private void DrawSavedDesignControls()
        {
            var activeDesign = FindSavedConfiguration(_activeSavedId);
            var wasGuiEnabled = GUI.enabled;

            GUILayout.BeginVertical("box");
            {
                GUILayout.Label("<b>Your design</b>");

                GUILayout.Space(25f);

                GUILayout.BeginVertical("box");
                {
                    GUILayout.Label("<b>Load</b>");
                    GUI.enabled = wasGuiEnabled && !_apiRequestInProgress;
                    if (GUILayout.Button("Load Saved Designs"))
                    {
                        StartCoroutine(RefreshSavedConfigurations());
                    }

                    GUILayout.Space(16f);

                    GUILayout.Label(_apiStatus);

                    foreach (var saved in _savedConfigurations)
                    {
                        GUILayout.BeginHorizontal();
                        var marker = saved.Id == _activeSavedId ? "● " : string.Empty;
                        // MinWidth(0) lets a long label shrink (and clip) so the Delete button always fits.
                        if (GUILayout.Button(marker + saved.Name + " · " + saved.Width + " × " + saved.Height +
                                             " × " + saved.Depth + " cm · " + saved.DrawerCount + " drawers",
                                GUILayout.MinWidth(0f)))
                        {
                            StartCoroutine(LoadSavedConfiguration(saved));
                        }

                        if (GUILayout.Button("Delete", GUILayout.Width(110f)))
                        {
                            StartCoroutine(DeleteSavedConfiguration(saved));
                        }

                        GUILayout.EndHorizontal();
                    }

                    GUI.enabled = wasGuiEnabled;
                }
                GUILayout.EndVertical();

                GUILayout.Space(25f);

                GUILayout.BeginVertical("box");
                {
                    GUILayout.Label("<b>Save</b>");
                    GUILayout.BeginHorizontal();
                    GUILayout.Label("Design name", GUILayout.Width(110f));
                    _configuration.Name = GUILayout.TextField(_configuration.Name,
                        _specification.Limits.NameMaxLength);
                    GUILayout.EndHorizontal();
                    GUI.enabled = wasGuiEnabled && !_apiRequestInProgress;
                    if (GUILayout.Button(activeDesign != null ? "Save as New Design" : "Save Current Design"))
                    {
                        StartCoroutine(SaveConfiguration(null));
                    }

                    if (activeDesign != null && GUILayout.Button("Update “" + activeDesign.Name + "”"))
                    {
                        StartCoroutine(SaveConfiguration(activeDesign.Id));
                    }

                    GUI.enabled = wasGuiEnabled;
                }
                GUILayout.EndVertical();
            }
            GUILayout.EndVertical();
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
            // Wide enough for the four mirror buttons and a saved-design row with its Delete button.
            return Mathf.Min(Screen.width - 32f, Mathf.Clamp(Screen.width * 0.36f, 560f, 680f));
        }

        private float GetConfiguratorHorizontalOffsetRatio()
        {
            return Screen.width > 0f && showRuntimeControls
                ? GetConfiguratorPanelWidth() / (2f * Screen.width)
                : 0f;
        }

        private void BuildEnvironment()
        {
            var backgroundColor = MaterialFactory.ParseColor("#e9e5dd");
            ConfigureStudioAmbientLight();
            CreateDirectionalLight(
                "Warm key light",
                MaterialFactory.ParseColor("#fff8f0"),
                0.72f,
                Quaternion.LookRotation(new Vector3(-3f, -6f, -5f)),
                LightShadows.Soft,
                0.36f);
            CreateDirectionalLight(
                "Cool fill light",
                MaterialFactory.ParseColor("#dbe4ed"),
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
            // A darker floor than the web preview: the Built-in pipeline's lighting washes out the lighter tone.
            _floorMaterial = MaterialFactory.CreateStandard(new MaterialSpecification
            {
                Color = "#c8c6c5",
                Metalness = 0f,
                Roughness = 0.95f
            });
            floor.GetComponent<Renderer>().sharedMaterial = _floorMaterial;
        }

        private static void ConfigureStudioAmbientLight()
        {
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = MaterialFactory.ParseColor("#aaa39a");
            RenderSettings.ambientEquatorColor = MaterialFactory.ParseColor("#827c73");
            RenderSettings.ambientGroundColor = MaterialFactory.ParseColor("#5b554e");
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
            _builder.Build(_configuration, doorsInitiallyOpen ?? _doorsOpen);
            if (_orbitCamera)
            {
                _orbitCamera.SetTarget(new Vector3(0f, WardrobeLayout.Centimeters(_configuration.Height) * 0.5f, 0f));
            }
        }

        private IEnumerator RefreshSavedConfigurations()
        {
            _apiRequestInProgress = true;
            _apiStatus = "<b>Loading saved designs…</b>";
            yield return _apiClient.List(
                configurations =>
                {
                    _savedConfigurations = configurations;
                    _apiStatus = _savedConfigurations.Length == 0
                        ? "<color=green><b>Web API connected · no saved designs yet</b></color>"
                        : "<color=green><b>Web API connected · " + _savedConfigurations.Length +
                          " saved design(s):</b></color>";
                },
                error => _apiStatus = "<color=red><b>Could not reach web API: " + error + "</b></color>");
            _apiRequestInProgress = false;
        }

        /// <summary>Creates a new saved design when <paramref name="id"/> is null, otherwise updates that design.</summary>
        private IEnumerator SaveConfiguration(string id)
        {
            if (string.IsNullOrWhiteSpace(_configuration.Name))
            {
                _apiStatus = "<b>Enter a name before saving</b>";
                yield break;
            }

            var payload = _configuration.ToRequest(_specification.SchemaVersion);
            var succeeded = false;
            _apiRequestInProgress = true;
            _apiStatus = "<b>Saving design…</b>";
            Action<SavedConfiguration> onSaved = saved =>
            {
                succeeded = true;
                _activeSavedId = saved.Id;
            };
            Action<string> onError = error => _apiStatus = "<color=red><b>Could not save design: " + error +
                                                           "</b></color>";
            yield return id == null
                ? _apiClient.Create(payload, onSaved, onError)
                : _apiClient.Update(id, payload, onSaved, onError);
            _apiRequestInProgress = false;

            if (!succeeded)
            {
                yield return RefreshAfterFailure();
                yield break;
            }

            yield return RefreshSavedConfigurations();
            _apiStatus = id == null
                ? "<color=green><b>Design saved to web configurations</b></color>"
                : "<color=green><b>Saved design updated</b></color>";
        }

        private IEnumerator DeleteSavedConfiguration(SavedConfiguration saved)
        {
            var succeeded = false;
            _apiRequestInProgress = true;
            yield return _apiClient.Delete(
                saved.Id,
                () => succeeded = true,
                error => _apiStatus = "<color=red><b>Could not delete design: " + error + "</b></color>");
            _apiRequestInProgress = false;

            if (!succeeded)
            {
                yield return RefreshAfterFailure();
                yield break;
            }

            if (_activeSavedId == saved.Id)
            {
                _activeSavedId = null;
            }

            yield return RefreshSavedConfigurations();
        }

        /// <summary>
        /// Fetches the latest version of a saved design before applying it, so changes made in the web app are
        /// picked up. If it was deleted there, the list is reloaded.
        /// </summary>
        private IEnumerator LoadSavedConfiguration(SavedConfiguration saved)
        {
            SavedConfiguration latest = null;
            _apiRequestInProgress = true;
            yield return _apiClient.Get(
                saved.Id,
                configuration => latest = configuration,
                error => _apiStatus = "<color=red><b>Could not load “" + saved.Name + "”: " + error + "</b></color>");
            _apiRequestInProgress = false;

            if (latest == null)
            {
                yield return RefreshAfterFailure();
                yield break;
            }

            _configuration.Apply(latest);
            _activeSavedId = latest.Id;
            RebuildWardrobe();
        }

        /// <summary>
        /// A failed load, update, or delete usually means the design changed in the web app, so reload the list
        /// and keep the error message visible.
        /// </summary>
        private IEnumerator RefreshAfterFailure()
        {
            var failureStatus = _apiStatus;
            yield return RefreshSavedConfigurations();
            _apiStatus = failureStatus;
        }

        private SavedConfiguration FindSavedConfiguration(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return null;
            }

            foreach (var saved in _savedConfigurations)
            {
                if (saved.Id == id)
                {
                    return saved;
                }
            }

            return null;
        }

        private static float DrawDimension(string label, float value, DimensionSpecification limit)
        {
            GUILayout.Label(label + ": " + value.ToString("0", CultureInfo.InvariantCulture) + " cm");
            var raw = GUILayout.HorizontalSlider(value, limit.Min, limit.Max);
            var stepped = Mathf.Round(raw / limit.Step) * limit.Step;
            return Mathf.Clamp(stepped, limit.Min, limit.Max);
        }

        private void DrawMirrorButton(string value, string label)
        {
            if (GUILayout.Toggle(_configuration.Mirror == value, label, GUI.skin.button, GUILayout.MinWidth(0f)))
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
    }
}