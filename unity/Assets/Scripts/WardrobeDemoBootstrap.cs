using UnityEngine;

public sealed class WardrobeDemoBootstrap : MonoBehaviour
{
    private const float Width = 1.8f;
    private const float Height = 2.2f;
    private const float Depth = 0.6f;
    private const float Thickness = 0.035f;

    private void Start()
    {
        BuildLightingAndCamera();
        BuildWardrobe();
    }

    private static void BuildLightingAndCamera()
    {
        var lightObject = new GameObject("Demo Directional Light");
        var light = lightObject.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.7f;
        lightObject.transform.rotation = Quaternion.Euler(38f, -32f, 0f);

        var cameraObject = new GameObject("Demo Camera");
        var camera = cameraObject.AddComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.91f, 0.89f, 0.85f);
        camera.fieldOfView = 35f;
        cameraObject.tag = "MainCamera";
        cameraObject.transform.position = new Vector3(3.2f, 2.35f, 4.4f);
        cameraObject.transform.LookAt(new Vector3(0f, Height * 0.48f, 0f));
        cameraObject.AddComponent<AudioListener>();
    }

    private static void BuildWardrobe()
    {
        var shader = Shader.Find("Formify/Procedural Wood");
        if (shader == null)
        {
            Debug.LogError("Shader 'Formify/Procedural Wood' was not found.");
            return;
        }

        var wood = new Material(shader)
        {
            name = "Procedural Oak",
            color = new Color(0.76f, 0.57f, 0.37f)
        };
        wood.SetColor("_LightWood", new Color(0.78f, 0.59f, 0.39f));
        wood.SetColor("_DarkWood", new Color(0.36f, 0.24f, 0.15f));
        wood.SetFloat("_GrainScale", 8f);

        var trim = new Material(shader)
        {
            name = "Deeper Oak",
            color = new Color(0.65f, 0.47f, 0.29f)
        };
        trim.SetColor("_LightWood", new Color(0.68f, 0.48f, 0.29f));
        trim.SetColor("_DarkWood", new Color(0.29f, 0.19f, 0.12f));
        trim.SetFloat("_GrainScale", 8f);

        CreatePart("Left side", new Vector3(-Width / 2f + Thickness / 2f, Height / 2f, 0f),
            new Vector3(Thickness, Height, Depth), wood);
        CreatePart("Right side", new Vector3(Width / 2f - Thickness / 2f, Height / 2f, 0f),
            new Vector3(Thickness, Height, Depth), wood);
        CreatePart("Top", new Vector3(0f, Height - Thickness / 2f, 0f),
            new Vector3(Width - Thickness * 2f, Thickness, Depth), wood);
        CreatePart("Base", new Vector3(0f, Thickness / 2f, 0f),
            new Vector3(Width - Thickness * 2f, Thickness, Depth), wood);
        CreatePart("Back", new Vector3(0f, Height / 2f, -Depth / 2f + Thickness / 2f),
            new Vector3(Width - Thickness * 2f, Height - Thickness, Thickness), wood);
        CreatePart("Shelf one", new Vector3(0f, Height * 0.38f, 0f),
            new Vector3(Width - Thickness * 2f, 0.025f, Depth - Thickness * 2f), trim);
        CreatePart("Shelf two", new Vector3(0f, Height * 0.68f, 0f),
            new Vector3(Width - Thickness * 2f, 0.025f, Depth - Thickness * 2f), trim);
        CreatePart("Left door", new Vector3(-Width * 0.25f, Height / 2f, Depth / 2f + Thickness / 2f),
            new Vector3(Width * 0.5f - Thickness, Height - Thickness * 2f, Thickness), trim);
        CreatePart("Right door", new Vector3(Width * 0.25f, Height / 2f, Depth / 2f + Thickness / 2f),
            new Vector3(Width * 0.5f - Thickness, Height - Thickness * 2f, Thickness), trim);

        var floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
        floor.name = "Neutral display floor";
        floor.transform.position = new Vector3(0f, -0.01f, 0f);
        floor.transform.localScale = new Vector3(3f, 1f, 3f);
        var floorMaterial = new Material(Shader.Find("Standard"))
        {
            color = new Color(0.84f, 0.82f, 0.77f)
        };
        floor.GetComponent<Renderer>().sharedMaterial = floorMaterial;
    }

    private static void CreatePart(string name, Vector3 position, Vector3 size, Material material)
    {
        var part = GameObject.CreatePrimitive(PrimitiveType.Cube);
        part.name = name;
        part.transform.position = position;
        part.transform.localScale = size;
        part.GetComponent<Renderer>().sharedMaterial = material;
    }
}
