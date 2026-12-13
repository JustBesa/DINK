using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class YardPrototypeSetup
{
    private const string ScenePath = "Assets/Scenes/YardPrototype.unity";
    private const string MaterialFolder = "Assets/DINK/Materials";

    [MenuItem("DINK/Create Yard Prototype")]
    public static void Create()
    {
        if (File.Exists(ScenePath))
        {
            Debug.Log("DINK prototype already exists at " + ScenePath);
            return;
        }

        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
        Directory.CreateDirectory(MaterialFolder);
        AssetDatabase.Refresh();

        var grey = Material("Ground", new Color(0.23f, 0.26f, 0.3f));
        var orange = Material("Rover", new Color(1f, 0.62f, 0.12f));
        var blue = Material("Wall", new Color(0.16f, 0.36f, 0.55f));
        var green = Material("Sale", new Color(0.14f, 0.62f, 0.28f));
        var metal = Material("Scrap", new Color(0.67f, 0.39f, 0.23f));

        Box("Ground", new Vector3(0, -0.25f, 0), new Vector3(30, 0.5f, 32), grey);
        Wall("Container Left", new Vector3(-3.55f, 1, 3), new Vector3(5, 2, 5), blue);
        Wall("Container Right", new Vector3(3.55f, 1, 3), new Vector3(5, 2, 5), blue);
        Wall("West Fence", new Vector3(-15, 1, 0), new Vector3(0.5f, 2, 32), blue);
        Wall("East Fence", new Vector3(15, 1, 0), new Vector3(0.5f, 2, 32), blue);
        Wall("North Fence", new Vector3(0, 1, 16), new Vector3(30, 2, 0.5f), blue);
        Wall("South Fence", new Vector3(0, 1, -16), new Vector3(30, 2, 0.5f), blue);
        var ramp = Box("Test Ramp", new Vector3(9, 0.48f, -3), new Vector3(3, 0.35f, 5), grey);
        ramp.transform.rotation = Quaternion.Euler(-14, 0, 0);

        var sale = Box("Sale Pad", new Vector3(0, 0.02f, 10), new Vector3(5, 0.04f, 4), green);
        var saleCollider = sale.GetComponent<BoxCollider>();
        saleCollider.isTrigger = true;
        saleCollider.center = new Vector3(0, 20, 0);
        saleCollider.size = new Vector3(1, 40, 1);

        Scrap("Metal Box", new Vector3(-1.4f, 0.35f, -4), new Vector3(0.7f, 0.7f, 0.7f), metal, 10, 1);
        Scrap("Long Pipe", new Vector3(1.5f, 0.2f, -3), new Vector3(3.2f, 0.4f, 0.4f), metal, 20, 2);
        Scrap("Engine Block", new Vector3(3.5f, 0.35f, -5), new Vector3(1, 0.7f, 0.8f), metal, 30, 5);

        var rover = new GameObject("Player Rover");
        rover.transform.position = new Vector3(0, 0.05f, -8);
        var controller = rover.AddComponent<CharacterController>();
        controller.center = new Vector3(0, 0.5f, 0);
        controller.height = 1;
        controller.radius = 0.55f;
        var body = Box("Rover Body", new Vector3(0, 0.5f, 0), new Vector3(1.1f, 0.9f, 1.6f), orange);
        body.transform.SetParent(rover.transform, false);
        UnityEngine.Object.DestroyImmediate(body.GetComponent<Collider>());
        var anchor = new GameObject("Cargo Anchor").transform;
        anchor.SetParent(rover.transform, false);
        anchor.localPosition = new Vector3(0, 0.08f, -1.3f);

        var camera = new GameObject("Main Camera").AddComponent<Camera>();
        camera.tag = "MainCamera";
        camera.gameObject.AddComponent<AudioListener>();
        camera.transform.SetPositionAndRotation(new Vector3(0, 5, -14), Quaternion.Euler(28, 0, 0));
        var sun = new GameObject("Directional Light").AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.intensity = 1.5f;
        sun.transform.rotation = Quaternion.Euler(45, -30, 0);

        var game = rover.AddComponent<YardPrototype>();
        game.followCamera = camera;
        game.cargoAnchor = anchor;
        game.sellZone = saleCollider;
        game.obstacles = 1 << 3;

        if (!EditorSceneManager.SaveScene(scene, ScenePath))
            throw new InvalidOperationException("Could not save " + ScenePath);

        EditorBuildSettings.scenes = EditorBuildSettings.scenes
            .Append(new EditorBuildSettingsScene(ScenePath, true)).ToArray();
        AssetDatabase.SaveAssets();
        Debug.Log("DINK prototype saved at " + ScenePath);
    }

    private static Material Material(string name, Color tint)
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        var material = new Material(shader) { color = tint };
        AssetDatabase.CreateAsset(material, $"{MaterialFolder}/{name}.mat");
        return material;
    }

    private static GameObject Box(string name, Vector3 position, Vector3 size, Material material)
    {
        var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
        box.name = name;
        box.transform.position = position;
        box.transform.localScale = size;
        box.GetComponent<Renderer>().sharedMaterial = material;
        return box;
    }

    private static void Wall(string name, Vector3 position, Vector3 size, Material material)
    {
        Box(name, position, size, material).layer = 3;
    }

    private static void Scrap(string name, Vector3 position, Vector3 size, Material material, int value, float mass)
    {
        var box = Box(name, position, size, material);
        box.AddComponent<PrototypeScrap>().value = value;
        box.GetComponent<Rigidbody>().mass = mass;
    }
}

