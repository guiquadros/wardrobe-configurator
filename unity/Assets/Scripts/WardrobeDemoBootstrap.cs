using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Networking;

public sealed class WardrobeDemoBootstrap : MonoBehaviour
{
    [SerializeField] private bool showRuntimeControls = true;
    [SerializeField] private string configurationsApiUrl = "http://localhost:3000/api/configurations";

    private readonly List<DoorMotion> doorMotions = new List<DoorMotion>();
    private readonly List<Material> generatedMaterials = new List<Material>();

    private WardrobeSpecification specification;
    private WardrobeConfiguration configuration;
    private Transform wardrobeRoot;
    private WardrobeOrbitCamera orbitCamera;
    private Material floorMaterial;
    private bool doorsOpen;
    private SavedConfiguration[] savedConfigurations = Array.Empty<SavedConfiguration>();
    private string apiStatus = "Saved web designs: not loaded";
    private Vector2 savedDesignScroll;
    private Vector2 configuratorScroll;
    private GUISkin configuratorSkin;

    private void Start()
    {
        specification = LoadSpecification();
        if (specification == null)
        {
            enabled = false;
            return;
        }

        configuration = new WardrobeConfiguration(specification.defaults);
        BuildEnvironment();
        RebuildWardrobe();
        StartCoroutine(LoadSavedConfigurations());
    }

    private void Update()
    {
        for (var i = 0; i < doorMotions.Count; i++)
        {
            doorMotions[i].Tick(doorsOpen, Time.deltaTime);
        }

        if (Input.GetKeyDown(KeyCode.Space))
        {
            doorsOpen = !doorsOpen;
        }

        if (Input.GetKeyDown(KeyCode.R) && orbitCamera != null)
        {
            orbitCamera.ResetView();
        }
    }

    private void OnGUI()
    {
        if (!showRuntimeControls || specification == null || configuration == null)
        {
            return;
        }

        if (configuratorSkin == null)
        {
            configuratorSkin = CreateConfiguratorSkin(GUI.skin);
        }

        var originalSkin = GUI.skin;
        GUI.skin = configuratorSkin;

        var panelWidth = Mathf.Min(Screen.width - 32f, Mathf.Min(560f, Mathf.Max(430f, Screen.width * 0.34f)));
        var panelHeight = Screen.height - 32f;
        GUILayout.BeginArea(new Rect(16f, 16f, panelWidth, panelHeight), "Wardrobe configurator", GUI.skin.window);
        configuratorScroll = GUILayout.BeginScrollView(
            configuratorScroll,
            false,
            true,
            GUILayout.Width(panelWidth - 26f),
            GUILayout.Height(panelHeight - 52f));
        GUILayout.Label("Shared recipe v" + specification.schemaVersion + " · " + specification.unit);
        GUILayout.Space(6f);

        var newWidth = DrawDimension("Width", configuration.width, specification.dimensions.width);
        var newHeight = DrawDimension("Height", configuration.height, specification.dimensions.height);
        var newDepth = DrawDimension("Depth", configuration.depth, specification.dimensions.depth);
        if (!Mathf.Approximately(newWidth, configuration.width) ||
            !Mathf.Approximately(newHeight, configuration.height) ||
            !Mathf.Approximately(newDepth, configuration.depth))
        {
            configuration.width = newWidth;
            configuration.height = newHeight;
            configuration.depth = newDepth;
            RebuildWardrobe();
        }

        GUILayout.Space(8f);
        GUILayout.Label("Finish");
        GUILayout.BeginHorizontal();
        foreach (var finish in specification.finishes)
        {
            if (GUILayout.Toggle(configuration.finish == finish.id, finish.label, GUI.skin.button))
            {
                SetFinish(finish.id);
            }
        }
        GUILayout.EndHorizontal();

        GUILayout.Space(8f);
        GUILayout.Label("Doors");
        GUILayout.BeginHorizontal();
        if (GUILayout.Toggle(configuration.doorStyle == "hinged", "Hinged", GUI.skin.button))
        {
            SetDoorStyle("hinged");
        }
        if (GUILayout.Toggle(configuration.doorStyle == "sliding", "Sliding", GUI.skin.button))
        {
            SetDoorStyle("sliding");
        }
        GUILayout.EndHorizontal();
        if (GUILayout.Button(doorsOpen ? "Close doors" : "Open doors fully"))
        {
            doorsOpen = !doorsOpen;
        }

        GUILayout.Space(8f);
        GUILayout.Label("Interior");
        GUILayout.BeginHorizontal();
        if (GUILayout.Toggle(configuration.interiorLayout == "hanging", "Hanging", GUI.skin.button))
        {
            SetInteriorLayout("hanging");
        }
        if (GUILayout.Toggle(configuration.interiorLayout == "mixed", "Mixed", GUI.skin.button))
        {
            SetInteriorLayout("mixed");
        }
        if (GUILayout.Toggle(configuration.interiorLayout == "shelves", "Shelves", GUI.skin.button))
        {
            SetInteriorLayout("shelves");
        }
        GUILayout.EndHorizontal();

        GUILayout.Label("Drawers: " + configuration.drawerCount);
        var newDrawerCount = Mathf.RoundToInt(GUILayout.HorizontalSlider(configuration.drawerCount, 0f, 4f));
        if (newDrawerCount != configuration.drawerCount)
        {
            var doorsWereOpen = doorsOpen;
            configuration.drawerCount = newDrawerCount;
            doorsOpen = true;
            RebuildWardrobe(doorsWereOpen);
        }

        GUILayout.Space(8f);
        GUILayout.Label("Shared web configurations");
        if (GUILayout.Button("Load saved designs from web"))
        {
            StartCoroutine(LoadSavedConfigurations());
        }
        GUILayout.Label(apiStatus);
        GUILayout.BeginHorizontal();
        GUILayout.Label("Design name", GUILayout.Width(110f));
        configuration.name = GUILayout.TextField(configuration.name, 48);
        GUILayout.EndHorizontal();
        if (GUILayout.Button("Save current design to web"))
        {
            StartCoroutine(SaveConfiguration());
        }
        savedDesignScroll = GUILayout.BeginScrollView(savedDesignScroll, GUILayout.Height(132f));
        foreach (var saved in savedConfigurations)
        {
            if (GUILayout.Button(saved.name + " · " + saved.width + " × " + saved.height + " × " + saved.depth + " cm · " + saved.drawerCount + " drawers"))
            {
                ApplySavedConfiguration(saved);
            }
        }
        GUILayout.EndScrollView();

        GUILayout.BeginHorizontal();
        if (GUILayout.Toggle(configuration.drawerPosition == "bottom", "Bottom", GUI.skin.button))
        {
            SetDrawerPosition("bottom");
        }
        if (GUILayout.Toggle(configuration.drawerPosition == "middle", "Middle", GUI.skin.button))
        {
            SetDrawerPosition("middle");
        }
        if (GUILayout.Toggle(configuration.drawerPosition == "top", "Top", GUI.skin.button))
        {
            SetDrawerPosition("top");
        }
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
        if (GUILayout.Button("Reset camera (R)"))
        {
            orbitCamera?.ResetView();
        }
        GUILayout.Label("Right-drag to orbit · scroll to zoom · Space toggles doors");
        GUILayout.EndScrollView();
        GUILayout.EndArea();
        GUI.skin = originalSkin;
    }

    private void OnDestroy()
    {
        if (configuratorSkin != null)
        {
            Destroy(configuratorSkin);
        }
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
        if (parsed == null || parsed.schemaVersion < 1 || parsed.defaults == null || parsed.geometry == null)
        {
            Debug.LogError("The shared wardrobe specification is invalid.");
            return null;
        }

        return parsed;
    }

    private void BuildEnvironment()
    {
        var floorColor = ParseColor(specification.materials.floor.color);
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
        orbitCamera = cameraObject.AddComponent<WardrobeOrbitCamera>();

        var floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
        floor.name = "Neutral display floor";
        floor.transform.position = new Vector3(0f, -0.01f, 0f);
        floor.transform.localScale = new Vector3(3f, 1f, 3f);
        floorMaterial = CreateStandardMaterial(specification.materials.floor);
        generatedMaterials.Remove(floorMaterial);
        floor.GetComponent<Renderer>().sharedMaterial = floorMaterial;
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

    private static void CreateDirectionalLight(string name, Color color, float intensity, Quaternion rotation, LightShadows shadows, float shadowStrength)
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
        var startOpen = doorsInitiallyOpen ?? doorsOpen;
        if (wardrobeRoot != null)
        {
            Destroy(wardrobeRoot.gameObject);
        }

        foreach (var material in generatedMaterials)
        {
            Destroy(material);
        }
        generatedMaterials.Clear();
        doorMotions.Clear();

        wardrobeRoot = new GameObject("Procedural wardrobe").transform;
        var bodyMaterial = CreateBodyMaterial();
        var frontMaterial = CreateStandardMaterial(new MaterialSpecification
        {
            color = configuration.accentColor,
            roughness = 0.5f,
        });
        var metalMaterial = CreateStandardMaterial(specification.materials.metal);
        var mirrorMaterial = CreateStandardMaterial(specification.materials.mirror);

        var width = Centimeters(configuration.width);
        var height = Centimeters(configuration.height);
        var depth = Centimeters(configuration.depth);
        var geometry = specification.geometry;
        var thickness = Centimeters(geometry.panelThicknessCm);
        var shelfThickness = Centimeters(geometry.shelfThicknessCm);
        var doorThickness = Centimeters(geometry.doorThicknessCm);
        var innerWidth = width - thickness * 2f;
        var bodyHeight = height - thickness;
        var shelfDepth = depth - thickness * 2f - 0.025f;
        var doorWidth = innerWidth / 2f;
        var doorHeight = height - thickness * 2f;
        var variables = BuildVariables(width, height, depth, thickness, shelfThickness, innerWidth, bodyHeight, shelfDepth);

        foreach (var part in specification.boxParts)
        {
            if (!PartSupportsLayout(part, configuration.interiorLayout))
            {
                continue;
            }

            CreatePart(
                wardrobeRoot,
                part.label,
                EvaluateVector(part.position, variables),
                EvaluateVector(part.size, variables),
                bodyMaterial);
        }

        if (configuration.interiorLayout != "shelves")
        {
            var railRatio = configuration.interiorLayout == "mixed"
                ? geometry.mixedRailRatio
                : geometry.hangingRailRatio;
            CreateRail(new Vector3(0f, bodyHeight * railRatio, 0f), innerWidth * 0.88f, Centimeters(geometry.railRadiusCm), metalMaterial);
        }

        BuildDrawers(bodyMaterial, frontMaterial, metalMaterial, bodyHeight, innerWidth, depth, thickness);

        var leftMirror = configuration.mirror == "full" || configuration.mirror == "left";
        var rightMirror = configuration.mirror == "full" || configuration.mirror == "right";
        if (configuration.doorStyle == "hinged")
        {
            CreateHingedDoor("Left door", -1, new Vector3(-width / 2f + thickness, height / 2f, depth / 2f + doorThickness / 2f), doorWidth, doorHeight, doorThickness, leftMirror, startOpen, frontMaterial, mirrorMaterial, metalMaterial);
            CreateHingedDoor("Right door", 1, new Vector3(width / 2f - thickness, height / 2f, depth / 2f + doorThickness / 2f), doorWidth, doorHeight, doorThickness, rightMirror, startOpen, frontMaterial, mirrorMaterial, metalMaterial);
        }
        else
        {
            CreateSlidingDoor("Left sliding door", -1, depth, doorWidth, doorHeight, doorThickness, leftMirror, startOpen, frontMaterial, mirrorMaterial, metalMaterial);
            CreateSlidingDoor("Right sliding door", 1, depth, doorWidth, doorHeight, doorThickness, rightMirror, startOpen, frontMaterial, mirrorMaterial, metalMaterial);
        }

        orbitCamera?.SetTarget(new Vector3(0f, height * 0.5f, 0f));
    }

    private System.Collections.IEnumerator LoadSavedConfigurations()
    {
        apiStatus = "Loading saved designs…";
        using (var request = UnityWebRequest.Get(configurationsApiUrl))
        {
            request.timeout = 10;
            yield return request.SendWebRequest();
            if (request.result != UnityWebRequest.Result.Success)
            {
                apiStatus = "Could not reach web API: " + request.error;
                yield break;
            }

            var response = JsonUtility.FromJson<SavedConfigurationList>(request.downloadHandler.text);
            savedConfigurations = response != null && response.configurations != null
                ? response.configurations
                : Array.Empty<SavedConfiguration>();
            apiStatus = savedConfigurations.Length == 0
                ? "Web API connected · no saved designs yet"
                : "Web API connected · " + savedConfigurations.Length + " saved design(s)";
        }
    }

    private System.Collections.IEnumerator SaveConfiguration()
    {
        if (string.IsNullOrWhiteSpace(configuration.name))
        {
            apiStatus = "Enter a name before saving";
            yield break;
        }

        var payload = new ConfigurationRequest
        {
            version = specification.schemaVersion,
            name = configuration.name.Trim(),
            width = configuration.width,
            height = configuration.height,
            depth = configuration.depth,
            finish = configuration.finish,
            accentColor = configuration.accentColor,
            doorStyle = configuration.doorStyle,
            mirror = configuration.mirror,
            interiorLayout = configuration.interiorLayout,
            drawerCount = configuration.drawerCount,
            drawerPosition = configuration.drawerPosition,
        };
        var json = JsonUtility.ToJson(payload);
        using (var request = new UnityWebRequest(configurationsApiUrl, UnityWebRequest.kHttpVerbPOST))
        {
            request.uploadHandler = new UploadHandlerRaw(System.Text.Encoding.UTF8.GetBytes(json));
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            request.timeout = 10;
            apiStatus = "Saving design…";
            yield return request.SendWebRequest();
            if (request.result != UnityWebRequest.Result.Success)
            {
                apiStatus = "Could not save design: " + request.error;
                yield break;
            }

            apiStatus = "Design saved to web configurations";
        }

        yield return LoadSavedConfigurations();
    }

    private void ApplySavedConfiguration(SavedConfiguration saved)
    {
        configuration.width = saved.width;
        configuration.height = saved.height;
        configuration.depth = saved.depth;
        configuration.finish = saved.finish;
        configuration.accentColor = saved.accentColor;
        configuration.doorStyle = saved.doorStyle;
        configuration.mirror = saved.mirror;
        configuration.interiorLayout = saved.interiorLayout;
        configuration.drawerCount = saved.drawerCount;
        configuration.drawerPosition = saved.drawerPosition;
        configuration.name = saved.name;
        RebuildWardrobe();
    }

    private Dictionary<string, float> BuildVariables(float width, float height, float depth, float thickness, float shelfThickness, float innerWidth, float bodyHeight, float shelfDepth)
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
            { "shelfLowY", bodyHeight * specification.geometry.shelfLowRatio },
            { "shelfHighY", bodyHeight * specification.geometry.shelfHighRatio },
            { "shelfMiddleY", bodyHeight * specification.geometry.shelfMiddleRatio },
        };
    }

    private void BuildDrawers(Material bodyMaterial, Material frontMaterial, Material metalMaterial, float bodyHeight, float innerWidth, float depth, float thickness)
    {
        if (configuration.drawerCount == 0)
        {
            return;
        }

        var drawer = specification.geometry.drawer;
        var startRatio = configuration.drawerPosition == "middle"
            ? drawer.middleRatio
            : configuration.drawerPosition == "top"
                ? drawer.topRatio
                : drawer.bottomRatio;
        var drawerHeight = Mathf.Min(Centimeters(drawer.maxHeightCm), bodyHeight * drawer.heightRatio);
        var drawerDepth = Mathf.Max(Centimeters(drawer.minimumDepthCm), depth - thickness * 2f - 0.12f);
        var drawerWidth = innerWidth * 0.94f;
        var frontZ = depth / 2f - thickness - Centimeters(drawer.frontInsetCm);

        for (var index = 0; index < configuration.drawerCount; index++)
        {
            var y = Mathf.Min(bodyHeight * startRatio + drawerHeight * index, bodyHeight - drawerHeight * 1.2f);
            var drawerRoot = new GameObject("Drawer " + (index + 1)).transform;
            drawerRoot.SetParent(wardrobeRoot, false);
            drawerRoot.localPosition = new Vector3(0f, y, 0f);
            CreatePart(drawerRoot, "Drawer box", new Vector3(0f, drawerHeight / 2f, 0f), new Vector3(drawerWidth * 0.96f, drawerHeight, drawerDepth), bodyMaterial);
            CreatePart(drawerRoot, "Drawer front", new Vector3(0f, drawerHeight / 2f, frontZ), new Vector3(drawerWidth, drawerHeight * 0.94f, Centimeters(drawer.frontThicknessCm)), frontMaterial);
            CreateSphere(drawerRoot, "Drawer handle", new Vector3(0f, drawerHeight / 2f, frontZ + 0.018f), Centimeters(drawer.handleRadiusCm), metalMaterial);
        }
    }

    private void CreateHingedDoor(string name, int direction, Vector3 hingePosition, float doorWidth, float doorHeight, float doorThickness, bool hasMirror, bool startOpen, Material frontMaterial, Material mirrorMaterial, Material metalMaterial)
    {
        var pivot = new GameObject(name + " hinge").transform;
        pivot.SetParent(wardrobeRoot, false);
        pivot.localPosition = hingePosition;
        var localDoorX = direction < 0 ? doorWidth / 2f : -doorWidth / 2f;
        CreatePart(pivot, name, new Vector3(localDoorX, 0f, 0f), new Vector3(doorWidth, doorHeight, doorThickness), frontMaterial);
        if (hasMirror)
        {
            // The hinge is the pivot, not the door centre. Keep the mirror in the
            // same local X position as its panel so it swings with that panel.
            CreatePart(pivot, name + " mirror", new Vector3(localDoorX, 0f, doorThickness / 2f + 0.017f), new Vector3(doorWidth * 0.86f, doorHeight * 0.82f, 0.012f), mirrorMaterial);
        }

        var handleX = direction < 0 ? doorWidth - 0.055f : -doorWidth + 0.055f;
        CreateSphere(pivot, name + " handle", new Vector3(handleX, 0f, doorThickness / 2f + 0.025f), 0.018f, metalMaterial);
        var openAngle = specification.geometry.doors.hingedOpenDegrees * direction;
        doorMotions.Add(DoorMotion.ForRotation(pivot, Quaternion.Euler(0f, openAngle, 0f), specification.geometry.doors.openDamping, startOpen));
    }

    private void CreateSlidingDoor(string name, int direction, float depth, float doorWidth, float doorHeight, float doorThickness, bool hasMirror, bool startOpen, Material frontMaterial, Material mirrorMaterial, Material metalMaterial)
    {
        var closedX = direction * doorWidth * specification.geometry.doors.slidingClosedRatio;
        var openedX = direction * doorWidth * specification.geometry.doors.slidingOpenRatio;
        var zOffset = direction < 0 ? 0f : 0.035f;
        var door = new GameObject(name).transform;
        door.SetParent(wardrobeRoot, false);
        door.localPosition = new Vector3(closedX, doorHeight / 2f + Centimeters(specification.geometry.panelThicknessCm), depth / 2f + doorThickness / 2f + zOffset);
        CreatePart(door, name + " panel", Vector3.zero, new Vector3(doorWidth * 1.08f, doorHeight, doorThickness), frontMaterial);
        if (hasMirror)
        {
            CreatePart(door, name + " mirror", new Vector3(0f, 0f, doorThickness / 2f + 0.017f), new Vector3(doorWidth * 1.08f * 0.86f, doorHeight * 0.82f, 0.012f), mirrorMaterial);
        }

        CreatePart(door, name + " handle", new Vector3(-direction * doorWidth * 0.43f, 0f, doorThickness / 2f + 0.025f), new Vector3(0.014f, 0.09f, 0.018f), metalMaterial);
        doorMotions.Add(DoorMotion.ForPosition(door, new Vector3(openedX, door.localPosition.y, door.localPosition.z), specification.geometry.doors.openDamping, startOpen));
    }

    private void CreateRail(Vector3 position, float length, float radius, Material material)
    {
        var rail = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        rail.name = "Hanging rail";
        rail.transform.SetParent(wardrobeRoot, false);
        rail.transform.localPosition = position;
        rail.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
        rail.transform.localScale = new Vector3(radius * 2f, length / 2f, radius * 2f);
        rail.GetComponent<Renderer>().sharedMaterial = material;
    }

    private static GameObject CreatePart(Transform parent, string name, Vector3 localPosition, Vector3 size, Material material)
    {
        var part = GameObject.CreatePrimitive(PrimitiveType.Cube);
        part.name = name;
        part.transform.SetParent(parent, false);
        part.transform.localPosition = localPosition;
        part.transform.localScale = size;
        part.GetComponent<Renderer>().sharedMaterial = material;
        return part;
    }

    private static void CreateSphere(Transform parent, string name, Vector3 localPosition, float radius, Material material)
    {
        var sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        sphere.name = name;
        sphere.transform.SetParent(parent, false);
        sphere.transform.localPosition = localPosition;
        sphere.transform.localScale = Vector3.one * radius * 2f;
        sphere.GetComponent<Renderer>().sharedMaterial = material;
    }

    private Material CreateBodyMaterial()
    {
        var finish = FindFinish(configuration.finish);
        if (finish.kind == "paint")
        {
            return CreateStandardMaterial(new MaterialSpecification
            {
                color = finish.baseColor,
                roughness = finish.roughness,
            });
        }

        var shader = Shader.Find("Formify/Procedural Wood");
        if (shader == null)
        {
            throw new InvalidOperationException("Shader 'Formify/Procedural Wood' was not found.");
        }

        var material = new Material(shader)
        {
            name = finish.label + " procedural material",
        };
        material.SetColor("_LightWood", ParseColor(finish.lightWood));
        material.SetColor("_DarkWood", ParseColor(finish.darkWood));
        material.SetFloat("_GrainScale", finish.grainScale);
        generatedMaterials.Add(material);
        return material;
    }

    private Material CreateStandardMaterial(MaterialSpecification source)
    {
        var material = new Material(Shader.Find("Standard"))
        {
            color = ParseColor(source.color),
        };
        material.SetFloat("_Metallic", source.metalness);
        material.SetFloat("_Glossiness", 1f - source.roughness);
        generatedMaterials.Add(material);
        return material;
    }

    private FinishSpecification FindFinish(string id)
    {
        foreach (var finish in specification.finishes)
        {
            if (finish.id == id)
            {
                return finish;
            }
        }

        return specification.finishes[0];
    }

    private static bool PartSupportsLayout(BoxPartSpecification part, string layout)
    {
        if (part.layouts == null || part.layouts.Length == 0)
        {
            return true;
        }

        foreach (var supportedLayout in part.layouts)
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
            float value;
            if (!float.TryParse(token, NumberStyles.Float, CultureInfo.InvariantCulture, out value) && !variables.TryGetValue(token, out value))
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
        var raw = GUILayout.HorizontalSlider(value, limit.min, limit.max);
        var stepped = Mathf.Round(raw / limit.step) * limit.step;
        return Mathf.Clamp(stepped, limit.min, limit.max);
    }

    private void DrawMirrorButton(string value, string label)
    {
        if (GUILayout.Toggle(configuration.mirror == value, label, GUI.skin.button))
        {
            SetMirror(value);
        }
    }

    private void SetFinish(string value)
    {
        if (configuration.finish == value)
        {
            return;
        }

        configuration.finish = value;
        RebuildWardrobe();
    }

    private void SetDoorStyle(string value)
    {
        if (configuration.doorStyle == value)
        {
            return;
        }

        configuration.doorStyle = value;
        RebuildWardrobe();
    }

    private void SetInteriorLayout(string value)
    {
        if (configuration.interiorLayout == value)
        {
            return;
        }

        configuration.interiorLayout = value;
        RebuildWardrobe();
    }

    private void SetDrawerPosition(string value)
    {
        if (configuration.drawerPosition == value)
        {
            return;
        }

        configuration.drawerPosition = value;
        RebuildWardrobe();
    }

    private void SetMirror(string value)
    {
        if (configuration.mirror == value)
        {
            return;
        }

        configuration.mirror = value;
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
        private readonly Transform target;
        private readonly bool animateRotation;
        private readonly Quaternion closedRotation;
        private readonly Quaternion openRotation;
        private readonly Vector3 closedPosition;
        private readonly Vector3 openPosition;
        private readonly float damping;

        private DoorMotion(Transform target, Quaternion openRotation, float damping, bool startOpen)
        {
            this.target = target;
            animateRotation = true;
            closedRotation = target.localRotation;
            this.openRotation = openRotation;
            this.damping = damping;
            if (startOpen)
            {
                target.localRotation = openRotation;
            }
        }

        private DoorMotion(Transform target, Vector3 openPosition, float damping, bool startOpen)
        {
            this.target = target;
            animateRotation = false;
            closedPosition = target.localPosition;
            this.openPosition = openPosition;
            this.damping = damping;
            if (startOpen)
            {
                target.localPosition = openPosition;
            }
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
            var blend = 1f - Mathf.Exp(-damping * deltaTime);
            if (animateRotation)
            {
                target.localRotation = Quaternion.Slerp(target.localRotation, open ? openRotation : closedRotation, blend);
            }
            else
            {
                target.localPosition = Vector3.Lerp(target.localPosition, open ? openPosition : closedPosition, blend);
            }
        }
    }

    [Serializable]
    private sealed class WardrobeSpecification
    {
        public int schemaVersion;
        public string unit;
        public DimensionSet dimensions;
        public Defaults defaults;
        public FinishSpecification[] finishes;
        public MaterialSet materials;
        public GeometrySpecification geometry;
        public BoxPartSpecification[] boxParts;
    }

    [Serializable]
    private sealed class DimensionSet
    {
        public DimensionSpecification width;
        public DimensionSpecification height;
        public DimensionSpecification depth;
    }

    [Serializable]
    private sealed class DimensionSpecification
    {
        public float min;
        public float max;
        public float step;
    }

    [Serializable]
    private sealed class Defaults
    {
        public string name;
        public float width;
        public float height;
        public float depth;
        public string finish;
        public string accentColor;
        public string doorStyle;
        public string mirror;
        public string interiorLayout;
        public int drawerCount;
        public string drawerPosition;
    }

    [Serializable]
    private sealed class FinishSpecification
    {
        public string id;
        public string label;
        public string kind;
        public string lightWood;
        public string darkWood;
        public float grainScale;
        public string baseColor;
        public float roughness;
    }

    [Serializable]
    private sealed class MaterialSet
    {
        public MaterialSpecification metal;
        public MaterialSpecification mirror;
        public MaterialSpecification floor;
    }

    [Serializable]
    private sealed class MaterialSpecification
    {
        public string color;
        public float metalness;
        public float roughness;
    }

    [Serializable]
    private sealed class GeometrySpecification
    {
        public float panelThicknessCm;
        public float shelfThicknessCm;
        public float doorThicknessCm;
        public float shelfLowRatio;
        public float shelfHighRatio;
        public float shelfMiddleRatio;
        public float mixedRailRatio;
        public float hangingRailRatio;
        public float railRadiusCm;
        public DrawerSpecification drawer;
        public DoorSpecification doors;
    }

    [Serializable]
    private sealed class DrawerSpecification
    {
        public float bottomRatio;
        public float middleRatio;
        public float topRatio;
        public float heightRatio;
        public float maxHeightCm;
        public float minimumDepthCm;
        public float frontInsetCm;
        public float frontThicknessCm;
        public float handleRadiusCm;
    }

    [Serializable]
    private sealed class DoorSpecification
    {
        public float hingedOpenDegrees;
        public float slidingClosedRatio;
        public float slidingOpenRatio;
        public float openDamping;
    }

    [Serializable]
    private sealed class BoxPartSpecification
    {
        public string id;
        public string label;
        public string material;
        public string[] layouts;
        public string[] position;
        public string[] size;
    }

    private sealed class WardrobeConfiguration
    {
        public string name;
        public float width;
        public float height;
        public float depth;
        public string finish;
        public string accentColor;
        public string doorStyle;
        public string mirror;
        public string interiorLayout;
        public int drawerCount;
        public string drawerPosition;

        public WardrobeConfiguration(Defaults defaults)
        {
            name = defaults.name;
            width = defaults.width;
            height = defaults.height;
            depth = defaults.depth;
            finish = defaults.finish;
            accentColor = defaults.accentColor;
            doorStyle = defaults.doorStyle;
            mirror = defaults.mirror;
            interiorLayout = defaults.interiorLayout;
            drawerCount = defaults.drawerCount;
            drawerPosition = defaults.drawerPosition;
        }
    }

    [Serializable]
    private sealed class SavedConfigurationList
    {
        public SavedConfiguration[] configurations;
    }

    [Serializable]
    private sealed class SavedConfiguration
    {
        public string name;
        public float width;
        public float height;
        public float depth;
        public string finish;
        public string accentColor;
        public string doorStyle;
        public string mirror;
        public string interiorLayout;
        public int drawerCount;
        public string drawerPosition;
    }

    [Serializable]
    private sealed class ConfigurationRequest
    {
        public int version;
        public string name;
        public float width;
        public float height;
        public float depth;
        public string finish;
        public string accentColor;
        public string doorStyle;
        public string mirror;
        public string interiorLayout;
        public int drawerCount;
        public string drawerPosition;
    }
}
