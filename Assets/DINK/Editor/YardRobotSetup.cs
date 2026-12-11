using System;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

public static class YardRobotSetup
{
    public static void AddRobots()
    {
        const string scenePath = "Assets/Scenes/YardPrototype.unity";
        var scene = EditorSceneManager.OpenScene(scenePath);
        if (UnityEngine.Object.FindFirstObjectByType<YardRobot>() != null)
            throw new InvalidOperationException("Prototype already has robots.");

        var rover = UnityEngine.Object.FindFirstObjectByType<YardPrototype>();
        var markers = new GameObject("Robot Routes").transform;
        var material = AssetDatabase.LoadAssetAtPath<Material>("Assets/DINK/Materials/Wall.mat");
        var inspectorMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/DINK/Materials/Rover.mat");

        var navigation = new GameObject("Yard Navigation").AddComponent<NavMeshSurface>();
        navigation.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
        navigation.BuildNavMesh();
        if (navigation.navMeshData == null)
            throw new InvalidOperationException("Could not bake the yard NavMesh.");

        AssetDatabase.CreateAsset(navigation.navMeshData, "Assets/Scenes/YardPrototypeNavMesh.asset");

        AddRobot("Scavenger", YardRobot.Role.Scavenger, rover, material, markers,
            new Vector3(-7, 0, -6), 2.1f, new Vector3(-9, 0, -9),
            new Vector3(-7, 0, -2), new Vector3(-3, 0, -5), new Vector3(-7, 0, -9));
        AddRobot("Inspector", YardRobot.Role.Inspector, rover, inspectorMaterial, markers,
            new Vector3(8, 0, 7), 3.1f, Vector3.zero,
            new Vector3(8, 0, 3), new Vector3(8, 0, -8), new Vector3(12, 0, 1));

        if (!EditorSceneManager.SaveScene(scene))
            throw new InvalidOperationException("Could not save robots to the yard scene.");
        AssetDatabase.SaveAssets();
        Debug.Log("DINK ROBOTS SAVED");
    }

    private static void AddRobot(string name, YardRobot.Role role, YardPrototype rover,
        Material material, Transform markers, Vector3 spawn, float speed, Vector3 bin, params Vector3[] route)
    {
        var root = new GameObject(name);
        if (!NavMesh.SamplePosition(spawn, out NavMeshHit hit, 2f, NavMesh.AllAreas))
            throw new InvalidOperationException("No NavMesh at " + name + " spawn.");
        root.transform.position = hit.position;
        root.transform.forward = (route[0] - spawn).normalized;

        var agent = root.AddComponent<NavMeshAgent>();
        agent.radius = 0.35f;
        agent.height = 1.3f;
        agent.speed = speed;
        agent.stoppingDistance = 0.55f;

        var robot = root.AddComponent<YardRobot>();
        robot.role = role;
        robot.rover = rover;
        robot.patrolPoints = Array.ConvertAll(route, point => Marker(name + " Patrol", point, markers));
        if (role == YardRobot.Role.Scavenger)
            robot.dropOff = Marker("Scavenger Bin", bin, markers);

        var body = GameObject.CreatePrimitive(role == YardRobot.Role.Scavenger
            ? PrimitiveType.Cube : PrimitiveType.Capsule);
        body.name = "Chassis";
        body.transform.SetParent(root.transform, false);
        body.transform.localPosition = new Vector3(0, 0.62f, 0);
        body.transform.localScale = role == YardRobot.Role.Scavenger
            ? new Vector3(0.9f, 0.65f, 0.8f) : new Vector3(0.65f, 0.75f, 0.65f);
        body.GetComponent<Renderer>().sharedMaterial = material;
        UnityEngine.Object.DestroyImmediate(body.GetComponent<Collider>());

        var light = new GameObject("Status Light").AddComponent<Light>();
        light.transform.SetParent(root.transform, false);
        light.transform.localPosition = new Vector3(0, 1.35f, 0.4f);
        light.type = LightType.Point;
        light.range = 2.5f;
        light.intensity = 2f;
        robot.statusLight = light;
    }

    private static Transform Marker(string name, Vector3 position, Transform parent)
    {
        var marker = new GameObject(name).transform;
        marker.SetParent(parent);
        marker.position = position;
        return marker;
    }
}

