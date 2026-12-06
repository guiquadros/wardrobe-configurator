using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.Rendering;

public sealed class WardrobeDemoBootstrap : MonoBehaviour
{
    private static readonly int LightWood = Shader.PropertyToID("_LightWood");
    private static readonly int DarkWood = Shader.PropertyToID("_DarkWood");
    private static readonly int GrainScale = Shader.PropertyToID("_GrainScale");
    private static readonly int Metallic = Shader.PropertyToID("_Metallic");
    private static readonly int Glossiness = Shader.PropertyToID("_Glossiness");
    [SerializeField] private bool showRuntimeControls = true;

    [SerializeField] private string configurationsApiUrl = "http://localhost:3000/api/configurations";

    private readonly List<DoorMotion> _doorMotions = new();
    private readonly List<Material> _generatedMaterials = new();
    private string _apiStatus = "Saved web designs: not loaded";
    private WardrobeConfiguration _configuration;
    private Vector2 _configuratorScroll;
    private GUISkin _configuratorSkin;
    private bool _doorsOpen;
    private Material _floorMaterial;
    private WardrobeOrbitCamera _orbitCamera;
    private SavedConfiguration[] _savedConfigurations = Array.Empty<SavedConfiguration>();
    private Vector2 _savedDesignScroll;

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
        for (var i = 0; i < _doorMotions.Count; i++) _doorMotions[i].Tick(_doorsOpen, Time.deltaTime);

        if (Input.GetKeyDown(KeyCode.Space)) _doorsOpen = !_doorsOpen;

        if (Input.GetKeyDown(KeyCode.R) && _orbitCamera != null) _orbitCamera.ResetView();
    }

    private void OnDestroy()
    {
        if (_configuratorSkin != null) Destroy(_configuratorSkin);
    }

    private void OnGUI()
    {
        if (!showRuntimeControls || _specification == null || _configuration == null) return;

        if (_configuratorSkin == null) _configuratorSkin = CreateConfiguratorSkin(GUI.skin);

        var originalSkin = GUI.skin;
        GUI.skin = _configuratorSkin;

        var panelWidth = Mathf.Min(Screen.width - 32f, Mathf.Min(560f, Mathf.Max(430f, Screen.width * 0.34f)));
        var panelHeight = Screen.height - 32f;
        GUILayout.BeginArea(new Rect(16f, 16f, panelWidth, panelHeight), "Wardrobe configurator", GUI.skin.window);
        GUILayout.Space(20f);
        _configuratorScroll = GUILayout.BeginScrollView(
            _configuratorScroll,
            false,
            true,
            GUILayout.Width(panelWidth - 26f),
            GUILayout.Height(panelHeight - 52f));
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
            if (GUILayout.Toggle(_configuration.Finish == finish.Id, finish.Label, GUI.skin.button))
                SetFinish(finish.Id);

        GUILayout.EndHorizontal();

        GUILayout.Space(8f);
        GUILayout.Label("Doors");
        GUILayout.BeginHorizontal();
        if (GUILayout.Toggle(_configuration.DoorStyle == "hinged", "Hinged", GUI.skin.button)) SetDoorStyle("hinged");
        if (GUILayout.Toggle(_configuration.DoorStyle == "sliding", "Sliding", GUI.skin.button))
            SetDoorStyle("sliding");
        GUILayout.EndHorizontal();
        if (GUILayout.Button(_doorsOpen ? "Close doors" : "Open doors fully")) _doorsOpen = !_doorsOpen;

        GUILayout.Space(8f);
        GUILayout.Label("Interior");
        GUILayout.BeginHorizontal();
        if (GUILayout.Toggle(_configuration.InteriorLayout == "hanging", "Hanging", GUI.skin.button))
            SetInteriorLayout("hanging");
        if (GUILayout.Toggle(_configuration.InteriorLayout == "mixed", "Mixed", GUI.skin.button))
            SetInteriorLayout("mixed");
        if (GUILayout.Toggle(_configuration.InteriorLayout == "shelves", "Shelves", GUI.skin.button))
            SetInteriorLayout("shelves");
        GUILayout.EndHorizontal();

        GUILayout.Label("Drawers: " + _configuration.DrawerCount);
        var newDrawerCount = Mathf.RoundToInt(GUILayout.HorizontalSlider(_configuration.DrawerCount, 0f, 4f));
        if (newDrawerCount != _configuration.DrawerCount)
        {
            var doorsWereOpen = _doorsOpen;
            _configuration.DrawerCount = newDrawerCount;
            _doorsOpen = true;
            RebuildWardrobe(doorsWereOpen);
        }

        GUILayout.Space(8f);
        GUILayout.Label("Shared web configurations");
        if (GUILayout.Button("Load saved designs from web")) StartCoroutine(LoadSavedConfigurations());
        GUILayout.Label(_apiStatus);
        GUILayout.BeginHorizontal();
        GUILayout.Label("Design name", GUILayout.Width(110f));
        _configuration.Name = GUILayout.TextField(_configuration.Name, 48);
        GUILayout.EndHorizontal();
        if (GUILayout.Button("Save current design to web")) StartCoroutine(SaveConfiguration());
        _savedDesignScroll = GUILayout.BeginScrollView(_savedDesignScroll, GUILayout.Height(132f));
        foreach (var saved in _savedConfigurations)
            if (GUILayout.Button(saved.Name + " · " + saved.Width + " × " + saved.Height + " × " + saved.Depth +
                                 " cm · " + saved.DrawerCount + " drawers"))
                ApplySavedConfiguration(saved);

        GUILayout.EndScrollView();

        GUILayout.BeginHorizontal();
        if (GUILayout.Toggle(_configuration.DrawerPosition == "bottom", "Bottom", GUI.skin.button))
            SetDrawerPosition("bottom");
        if (GUILayout.Toggle(_configuration.DrawerPosition == "middle", "Middle", GUI.skin.button))
            SetDrawerPosition("middle");
        if (GUILayout.Toggle(_configuration.DrawerPosition == "top", "Top", GUI.skin.button)) SetDrawerPosition("top");
        GUILayout.EndHorizontal();

        GUILayout.Space(8f);
        GUILayout.Label("Mirror");
        GUILayout.BeginHorizontal();
        DrawMirrorButton("none", "None");
        DrawMirrorButton("left", "Left");
        DrawMirrorButton("right", "Right");
        DrawMirrorButton("full", "Both");
        GUILayout.EndHorizontal();

        GUILayout.FlexibleSpace();
        if (GUILayout.Button("Reset camera (R)")) _orbitCamera?.ResetView();
        GUILayout.Label("Right-drag to orbit · scroll to zoom · Space toggles doors");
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
        skin.verticalScrollbar.fixedWidth = 22f;
        skin.verticalScrollbarThumb.fixedHeight = 42f;
        return skin;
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
        var floorColor = ParseColor(_specification.Materials.Floor.Color);
        ConfigureStudioAmbientLight();
        CreateDirectionalLight(
            "Warm key light",
            ParseColor("#fff1dc"),
            0.72f,
            Quaternion.LookRotation(new Vector3(3f, -6f, -5f)),
            LightShadows.Soft,
            0.42f);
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
        camera.backgroundColor = floorColor;
        camera.fieldOfView = 34f;
        camera.allowHDR = true;
        cameraObject.tag = "MainCamera";
        cameraObject.AddComponent<AudioListener>();
        _orbitCamera = cameraObject.AddComponent<WardrobeOrbitCamera>();

        var floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
        floor.name = "Neutral display floor";
        floor.transform.position = new Vector3(0f, -0.01f, 0f);
        floor.transform.localScale = new Vector3(3f, 1f, 3f);
        _floorMaterial = CreateStandardMaterial(_specification.Materials.Floor);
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
        if (_wardrobeRoot != null) Destroy(_wardrobeRoot.gameObject);

        foreach (var material in _generatedMaterials) Destroy(material);
        _generatedMaterials.Clear();
        _doorMotions.Clear();

        _wardrobeRoot = new GameObject("Procedural wardrobe").transform;
        var bodyMaterial = CreateBodyMaterial();
        var frontMaterial = CreateStandardMaterial(new MaterialSpecification
        {
            Color = _configuration.AccentColor,
            Roughness = 0.5f
        });
        var metalMaterial = CreateStandardMaterial(_specification.Materials.Metal);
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
        var doorHeight = height - thickness * 2f;
        var variables = BuildVariables(width, height, depth, thickness, shelfThickness, innerWidth, bodyHeight,
            shelfDepth);

        foreach (var part in _specification.BoxParts)
        {
            if (!PartSupportsLayout(part, _configuration.InteriorLayout)) continue;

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

        BuildDrawers(bodyMaterial, frontMaterial, metalMaterial, bodyHeight, innerWidth, depth, thickness);

        var leftMirror = _configuration.Mirror == "full" || _configuration.Mirror == "left";
        var rightMirror = _configuration.Mirror == "full" || _configuration.Mirror == "right";
        if (_configuration.DoorStyle == "hinged")
        {
            CreateHingedDoor("Left door", -1,
                new Vector3(-width / 2f + thickness, height / 2f, depth / 2f + doorThickness / 2f), doorWidth,
                doorHeight, doorThickness, leftMirror, startOpen, frontMaterial, mirrorMaterial, metalMaterial);
            CreateHingedDoor("Right door", 1,
                new Vector3(width / 2f - thickness, height / 2f, depth / 2f + doorThickness / 2f), doorWidth,
                doorHeight, doorThickness, rightMirror, startOpen, frontMaterial, mirrorMaterial, metalMaterial);
        }
        else
        {
            CreateSlidingDoor("Left sliding door", -1, depth, doorWidth, doorHeight, doorThickness, leftMirror,
                startOpen, frontMaterial, mirrorMaterial, metalMaterial);
            CreateSlidingDoor("Right sliding door", 1, depth, doorWidth, doorHeight, doorThickness, rightMirror,
                startOpen, frontMaterial, mirrorMaterial, metalMaterial);
        }

        _orbitCamera?.SetTarget(new Vector3(0f, height * 0.5f, 0f));
    }

    private IEnumerator LoadSavedConfigurations()
    {
        _apiStatus = "Loading saved designs…";
        using (var request = UnityWebRequest.Get(configurationsApiUrl))
        {
            request.timeout = 10;
            yield return request.SendWebRequest();
            if (request.result != UnityWebRequest.Result.Success)
            {
                _apiStatus = $"<color=red><b>Could not reach web API: {request.error}</b></color>";
                yield break;
            }

            var response = JsonUtility.FromJson<SavedConfigurationList>(request.downloadHandler.text);
            _savedConfigurations = response != null && response.Configurations != null
                ? response.Configurations
                : Array.Empty<SavedConfiguration>();
            _apiStatus = _savedConfigurations.Length == 0
                ? "Web API connected · no saved designs yet"
                : "Web API connected · " + _savedConfigurations.Length + " saved design(s)";
        }
    }

    private IEnumerator SaveConfiguration()
    {
        if (string.IsNullOrWhiteSpace(_configuration.Name))
        {
            _apiStatus = "Enter a name before saving";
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
                _apiStatus = "Could not save design: " + request.error;
                yield break;
            }

            _apiStatus = "Design saved to web configurations";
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
        _configuration.DrawerPosition = saved.DrawerPosition;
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

    private void BuildDrawers(Material bodyMaterial, Material frontMaterial, Material metalMaterial, float bodyHeight,
        float innerWidth, float depth, float thickness)
    {
        if (_configuration.DrawerCount == 0) return;

        var drawer = _specification.Geometry.Drawer;
        var startRatio = _configuration.DrawerPosition == "middle"
            ? drawer.MiddleRatio
            : _configuration.DrawerPosition == "top"
                ? drawer.TopRatio
                : drawer.BottomRatio;
        var drawerHeight = Mathf.Min(Centimeters(drawer.MaxHeightCm), bodyHeight * drawer.HeightRatio);
        var drawerDepth = Mathf.Max(Centimeters(drawer.MinimumDepthCm), depth - thickness * 2f - 0.12f);
        var drawerWidth = innerWidth * 0.94f;
        var frontZ = depth / 2f - thickness - Centimeters(drawer.FrontInsetCm);

        for (var index = 0; index < _configuration.DrawerCount; index++)
        {
            var y = Mathf.Min(bodyHeight * startRatio + drawerHeight * index, bodyHeight - drawerHeight * 1.2f);
            var drawerRoot = new GameObject("Drawer " + (index + 1)).transform;
            drawerRoot.SetParent(_wardrobeRoot, false);
            drawerRoot.localPosition = new Vector3(0f, y, 0f);
            CreatePart(drawerRoot, "Drawer box", new Vector3(0f, drawerHeight / 2f, 0f),
                new Vector3(drawerWidth * 0.96f, drawerHeight, drawerDepth), bodyMaterial);
            CreatePart(drawerRoot, "Drawer front", new Vector3(0f, drawerHeight / 2f, frontZ),
                new Vector3(drawerWidth, drawerHeight * 0.94f, Centimeters(drawer.FrontThicknessCm)), frontMaterial);
            CreateSphere(drawerRoot, "Drawer handle", new Vector3(0f, drawerHeight / 2f, frontZ + 0.018f),
                Centimeters(drawer.HandleRadiusCm), metalMaterial);
        }
    }

    private void CreateHingedDoor(string doorName, int direction, Vector3 hingePosition, float doorWidth, float doorHeight,
        float doorThickness, bool hasMirror, bool startOpen, Material frontMaterial, Material mirrorMaterial,
        Material metalMaterial)
    {
        var pivot = new GameObject(doorName + " hinge").transform;
        pivot.SetParent(_wardrobeRoot, false);
        pivot.localPosition = hingePosition;
        var localDoorX = direction < 0 ? doorWidth / 2f : -doorWidth / 2f;
        CreatePart(pivot, doorName, new Vector3(localDoorX, 0f, 0f), new Vector3(doorWidth, doorHeight, doorThickness),
            frontMaterial);
        if (hasMirror)
            // The hinge is the pivot, not the door centre. Keep the mirror in the
            // same local X position as its panel so it swings with that panel.
            CreatePart(pivot, doorName + " mirror", new Vector3(localDoorX, 0f, doorThickness / 2f + 0.017f),
                new Vector3(doorWidth * 0.86f, doorHeight * 0.82f, 0.012f), mirrorMaterial);

        var handleX = direction < 0 ? doorWidth - 0.055f : -doorWidth + 0.055f;
        CreateSphere(pivot, doorName + " handle", new Vector3(handleX, 0f, doorThickness / 2f + 0.025f), 0.018f,
            metalMaterial);
        var openAngle = _specification.Geometry.Doors.HingedOpenDegrees * direction;
        _doorMotions.Add(DoorMotion.ForRotation(pivot, Quaternion.Euler(0f, openAngle, 0f),
            _specification.Geometry.Doors.OpenDamping, startOpen));
    }

    private void CreateSlidingDoor(string doorName, int direction, float depth, float doorWidth, float doorHeight,
        float doorThickness, bool hasMirror, bool startOpen, Material frontMaterial, Material mirrorMaterial,
        Material metalMaterial)
    {
        var closedX = direction * doorWidth * _specification.Geometry.Doors.SlidingClosedRatio;
        var openedX = direction * doorWidth * _specification.Geometry.Doors.SlidingOpenRatio;
        var zOffset = direction < 0 ? 0f : 0.035f;
        var door = new GameObject(doorName).transform;
        door.SetParent(_wardrobeRoot, false);
        door.localPosition = new Vector3(closedX,
            doorHeight / 2f + Centimeters(_specification.Geometry.PanelThicknessCm),
            depth / 2f + doorThickness / 2f + zOffset);
        CreatePart(door, doorName + " panel", Vector3.zero, new Vector3(doorWidth * 1.08f, doorHeight, doorThickness),
            frontMaterial);
        if (hasMirror)
            CreatePart(door, doorName + " mirror", new Vector3(0f, 0f, doorThickness / 2f + 0.017f),
                new Vector3(doorWidth * 1.08f * 0.86f, doorHeight * 0.82f, 0.012f), mirrorMaterial);

        CreatePart(door, doorName + " handle", new Vector3(-direction * doorWidth * 0.43f, 0f, doorThickness / 2f + 0.025f),
            new Vector3(0.014f, 0.09f, 0.018f), metalMaterial);
        _doorMotions.Add(DoorMotion.ForPosition(door, new Vector3(openedX, door.localPosition.y, door.localPosition.z),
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
            return CreateStandardMaterial(new MaterialSpecification
            {
                Color = finish.BaseColor,
                Roughness = finish.Roughness
            });

        var shader = Shader.Find("Formify/Procedural Wood");
        if (shader == null) throw new InvalidOperationException("Shader 'Formify/Procedural Wood' was not found.");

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
            if (finish.Id == id)
                return finish;

        return _specification.Finishes[0];
    }

    private static bool PartSupportsLayout(BoxPartSpecification part, string layout)
    {
        if (part.Layouts == null || part.Layouts.Length == 0) return true;

        foreach (var supportedLayout in part.Layouts)
            if (supportedLayout == layout)
                return true;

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
            while (index < compact.Length && compact[index] != '+' && compact[index] != '-') index++;

            var token = compact.Substring(start, index - start);
            float value;
            if (!float.TryParse(token, NumberStyles.Float, CultureInfo.InvariantCulture, out value) &&
                !variables.TryGetValue(token, out value))
                throw new InvalidOperationException("Unknown wardrobe recipe value: " + token);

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
        if (GUILayout.Toggle(_configuration.Mirror == value, label, GUI.skin.button)) SetMirror(value);
    }

    private void SetFinish(string value)
    {
        if (_configuration.Finish == value) return;

        _configuration.Finish = value;
        RebuildWardrobe();
    }

    private void SetDoorStyle(string value)
    {
        if (_configuration.DoorStyle == value) return;

        _configuration.DoorStyle = value;
        RebuildWardrobe();
    }

    private void SetInteriorLayout(string value)
    {
        if (_configuration.InteriorLayout == value) return;

        _configuration.InteriorLayout = value;
        RebuildWardrobe();
    }

    private void SetDrawerPosition(string value)
    {
        if (_configuration.DrawerPosition == value) return;

        _configuration.DrawerPosition = value;
        RebuildWardrobe();
    }

    private void SetMirror(string value)
    {
        if (_configuration.Mirror == value) return;

        _configuration.Mirror = value;
        RebuildWardrobe();
    }

    private static float Centimeters(float value)
    {
        return value / 100f;
    }

    private static Color ParseColor(string htmlColor)
    {
        Color color;
        return ColorUtility.TryParseHtmlString(htmlColor, out color) ? color : Color.magenta;
    }

    private sealed class DoorMotion
    {
        private readonly bool _animateRotation;
        private readonly Vector3 _closedPosition;
        private readonly Quaternion _closedRotation;
        private readonly float _damping;
        private readonly Vector3 _openPosition;
        private readonly Quaternion _openRotation;
        private readonly Transform _target;

        private DoorMotion(Transform target, Quaternion openRotation, float damping, bool startOpen)
        {
            _target = target;
            _animateRotation = true;
            _closedRotation = target.localRotation;
            _openRotation = openRotation;
            _damping = damping;
            if (startOpen) target.localRotation = openRotation;
        }

        private DoorMotion(Transform target, Vector3 openPosition, float damping, bool startOpen)
        {
            _target = target;
            _animateRotation = false;
            _closedPosition = target.localPosition;
            _openPosition = openPosition;
            _damping = damping;
            if (startOpen) target.localPosition = openPosition;
        }

        public static DoorMotion ForRotation(Transform target, Quaternion openRotation, float damping, bool startOpen)
        {
            return new DoorMotion(target, openRotation, damping, startOpen);
        }

        public static DoorMotion ForPosition(Transform target, Vector3 openPosition, float damping, bool startOpen)
        {
            return new DoorMotion(target, openPosition, damping, startOpen);
        }

        public void Tick(bool open, float deltaTime)
        {
            var blend = 1f - Mathf.Exp(-_damping * deltaTime);
            if (_animateRotation)
                _target.localRotation =
                    Quaternion.Slerp(_target.localRotation, open ? _openRotation : _closedRotation, blend);
            else
                _target.localPosition =
                    Vector3.Lerp(_target.localPosition, open ? _openPosition : _closedPosition, blend);
        }
    }

    // JsonUtility uses field names as JSON keys; keep DTO fields aligned with the shared JSON contract.
    [Serializable]
    private sealed class WardrobeSpecification
    {
        [SerializeField] private int schemaVersion;

        [SerializeField] private string unit;

        [SerializeField] private DimensionSet dimensions;

        [SerializeField] private Defaults defaults;

        [SerializeField] private FinishSpecification[] finishes;

        [SerializeField] private MaterialSet materials;

        [SerializeField] private GeometrySpecification geometry;

        [SerializeField] private BoxPartSpecification[] boxParts;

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

    [Serializable]
    private sealed class DimensionSet
    {
        [SerializeField] private DimensionSpecification width;

        [SerializeField] private DimensionSpecification height;

        [SerializeField] private DimensionSpecification depth;

        public DimensionSpecification Width
        {
            get => width;
            set => width = value;
        }

        public DimensionSpecification Height
        {
            get => height;
            set => height = value;
        }

        public DimensionSpecification Depth
        {
            get => depth;
            set => depth = value;
        }
    }

    [Serializable]
    private sealed class DimensionSpecification
    {
        [SerializeField] private float min;

        [SerializeField] private float max;

        [SerializeField] private float step;

        public float Min
        {
            get => min;
            set => min = value;
        }

        public float Max
        {
            get => max;
            set => max = value;
        }

        public float Step
        {
            get => step;
            set => step = value;
        }
    }

    [Serializable]
    private sealed class Defaults
    {
        [SerializeField] private string name;

        [SerializeField] private float width;

        [SerializeField] private float height;

        [SerializeField] private float depth;

        [SerializeField] private string finish;

        [SerializeField] private string accentColor;

        [SerializeField] private string doorStyle;

        [SerializeField] private string mirror;

        [SerializeField] private string interiorLayout;

        [SerializeField] private int drawerCount;

        [SerializeField] private string drawerPosition;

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

    [Serializable]
    private sealed class FinishSpecification
    {
        [SerializeField] private string id;

        [SerializeField] private string label;

        [SerializeField] private string kind;

        [SerializeField] private string lightWood;

        [SerializeField] private string darkWood;

        [SerializeField] private float grainScale;

        [SerializeField] private string baseColor;

        [SerializeField] private float roughness;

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

        public string Kind
        {
            get => kind;
            set => kind = value;
        }

        public string LightWood
        {
            get => lightWood;
            set => lightWood = value;
        }

        public string DarkWood
        {
            get => darkWood;
            set => darkWood = value;
        }

        public float GrainScale
        {
            get => grainScale;
            set => grainScale = value;
        }

        public string BaseColor
        {
            get => baseColor;
            set => baseColor = value;
        }

        public float Roughness
        {
            get => roughness;
            set => roughness = value;
        }
    }

    [Serializable]
    private sealed class MaterialSet
    {
        [SerializeField] private MaterialSpecification metal;

        [SerializeField] private MaterialSpecification mirror;

        [SerializeField] private MaterialSpecification floor;

        public MaterialSpecification Metal
        {
            get => metal;
            set => metal = value;
        }

        public MaterialSpecification Mirror
        {
            get => mirror;
            set => mirror = value;
        }

        public MaterialSpecification Floor
        {
            get => floor;
            set => floor = value;
        }
    }

    [Serializable]
    private sealed class MaterialSpecification
    {
        [SerializeField] private string color;

        [SerializeField] private float metalness;

        [SerializeField] private float roughness;

        public string Color
        {
            get => color;
            set => color = value;
        }

        public float Metalness
        {
            get => metalness;
            set => metalness = value;
        }

        public float Roughness
        {
            get => roughness;
            set => roughness = value;
        }
    }

    [Serializable]
    private sealed class GeometrySpecification
    {
        [SerializeField] private float panelThicknessCm;

        [SerializeField] private float shelfThicknessCm;

        [SerializeField] private float doorThicknessCm;

        [SerializeField] private float shelfLowRatio;

        [SerializeField] private float shelfHighRatio;

        [SerializeField] private float shelfMiddleRatio;

        [SerializeField] private float mixedRailRatio;

        [SerializeField] private float hangingRailRatio;

        [SerializeField] private float railRadiusCm;

        [SerializeField] private DrawerSpecification drawer;

        [SerializeField] private DoorSpecification doors;

        public float PanelThicknessCm
        {
            get => panelThicknessCm;
            set => panelThicknessCm = value;
        }

        public float ShelfThicknessCm
        {
            get => shelfThicknessCm;
            set => shelfThicknessCm = value;
        }

        public float DoorThicknessCm
        {
            get => doorThicknessCm;
            set => doorThicknessCm = value;
        }

        public float ShelfLowRatio
        {
            get => shelfLowRatio;
            set => shelfLowRatio = value;
        }

        public float ShelfHighRatio
        {
            get => shelfHighRatio;
            set => shelfHighRatio = value;
        }

        public float ShelfMiddleRatio
        {
            get => shelfMiddleRatio;
            set => shelfMiddleRatio = value;
        }

        public float MixedRailRatio
        {
            get => mixedRailRatio;
            set => mixedRailRatio = value;
        }

        public float HangingRailRatio
        {
            get => hangingRailRatio;
            set => hangingRailRatio = value;
        }

        public float RailRadiusCm
        {
            get => railRadiusCm;
            set => railRadiusCm = value;
        }

        public DrawerSpecification Drawer
        {
            get => drawer;
            set => drawer = value;
        }

        public DoorSpecification Doors
        {
            get => doors;
            set => doors = value;
        }
    }

    [Serializable]
    private sealed class DrawerSpecification
    {
        [SerializeField] private float bottomRatio;

        [SerializeField] private float middleRatio;

        [SerializeField] private float topRatio;

        [SerializeField] private float heightRatio;

        [SerializeField] private float maxHeightCm;

        [SerializeField] private float minimumDepthCm;

        [SerializeField] private float frontInsetCm;

        [SerializeField] private float frontThicknessCm;

        [SerializeField] private float handleRadiusCm;

        public float BottomRatio
        {
            get => bottomRatio;
            set => bottomRatio = value;
        }

        public float MiddleRatio
        {
            get => middleRatio;
            set => middleRatio = value;
        }

        public float TopRatio
        {
            get => topRatio;
            set => topRatio = value;
        }

        public float HeightRatio
        {
            get => heightRatio;
            set => heightRatio = value;
        }

        public float MaxHeightCm
        {
            get => maxHeightCm;
            set => maxHeightCm = value;
        }

        public float MinimumDepthCm
        {
            get => minimumDepthCm;
            set => minimumDepthCm = value;
        }

        public float FrontInsetCm
        {
            get => frontInsetCm;
            set => frontInsetCm = value;
        }

        public float FrontThicknessCm
        {
            get => frontThicknessCm;
            set => frontThicknessCm = value;
        }

        public float HandleRadiusCm
        {
            get => handleRadiusCm;
            set => handleRadiusCm = value;
        }
    }

    [Serializable]
    private sealed class DoorSpecification
    {
        [SerializeField] private float hingedOpenDegrees;

        [SerializeField] private float slidingClosedRatio;

        [SerializeField] private float slidingOpenRatio;

        [SerializeField] private float openDamping;

        public float HingedOpenDegrees
        {
            get => hingedOpenDegrees;
            set => hingedOpenDegrees = value;
        }

        public float SlidingClosedRatio
        {
            get => slidingClosedRatio;
            set => slidingClosedRatio = value;
        }

        public float SlidingOpenRatio
        {
            get => slidingOpenRatio;
            set => slidingOpenRatio = value;
        }

        public float OpenDamping
        {
            get => openDamping;
            set => openDamping = value;
        }
    }

    [Serializable]
    private sealed class BoxPartSpecification
    {
        [SerializeField] private string id;

        [SerializeField] private string label;

        [SerializeField] private string material;

        [SerializeField] private string[] layouts;

        [SerializeField] private string[] position;

        [SerializeField] private string[] size;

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

    [Serializable]
    private sealed class SavedConfigurationList
    {
        [SerializeField] private SavedConfiguration[] configurations;

        public SavedConfiguration[] Configurations
        {
            get => configurations;
            set => configurations = value;
        }
    }

    [Serializable]
    private sealed class SavedConfiguration
    {
        [SerializeField] private string name;

        [SerializeField] private float width;

        [SerializeField] private float height;

        [SerializeField] private float depth;

        [SerializeField] private string finish;

        [SerializeField] private string accentColor;

        [SerializeField] private string doorStyle;

        [SerializeField] private string mirror;

        [SerializeField] private string interiorLayout;

        [SerializeField] private int drawerCount;

        [SerializeField] private string drawerPosition;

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

    [Serializable]
    private sealed class ConfigurationRequest
    {
        [SerializeField] private int version;

        [SerializeField] private string name;

        [SerializeField] private float width;

        [SerializeField] private float height;

        [SerializeField] private float depth;

        [SerializeField] private string finish;

        [SerializeField] private string accentColor;

        [SerializeField] private string doorStyle;

        [SerializeField] private string mirror;

        [SerializeField] private string interiorLayout;

        [SerializeField] private int drawerCount;

        [SerializeField] private string drawerPosition;

        public int Version
        {
            get => version;
            set => version = value;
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