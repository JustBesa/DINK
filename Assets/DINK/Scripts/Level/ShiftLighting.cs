using UnityEngine;
using UnityEngine.Rendering;

public static class ShiftLighting
{
    internal static void Apply(YardPrototype rover, int difficulty, YardRooms yard)
    {
        Color duskAir = new(0.29f, 0.31f, 0.38f);
        RenderSettings.skybox = null;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.40f, 0.41f, 0.45f);
        RenderSettings.reflectionIntensity = 0.18f;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = duskAir;
        RenderSettings.fogStartDistance = 11f;
        RenderSettings.fogEndDistance = 26f - (difficulty - 1) * 2f;

        rover.followCamera.clearFlags = CameraClearFlags.SolidColor;
        rover.followCamera.backgroundColor = duskAir;

        foreach (Light light in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
        {
            if (light.type != LightType.Directional)
                continue;

            light.color = new Color(1f, .86f, .72f);
            light.intensity = 1.13f;
        }

        var headlight = AddLight("Rover Headlight", rover.transform, new Vector3(0f, .68f, .72f),
            new Color(1f, .86f, .64f), 13.8f, 13f - (difficulty - 1) * 0.7f, LightType.Spot);
        headlight.transform.localRotation = Quaternion.Euler(11f, 0f, 0f);
        headlight.spotAngle = 79f;
        headlight.innerSpotAngle = 51f;
        headlight.shadows = LightShadows.Soft;
        headlight.shadowStrength = .82f;
        headlight.shadowBias = .18f;
        headlight.shadowNormalBias = .22f;

        AddLight("Rover Work Light", rover.transform, new Vector3(0f, 1.25f, -.55f),
            new Color(.56f, .75f, 1f), 2.9f, 5.25f, LightType.Point);

        foreach (YardRooms.Room room in yard.Rooms)
        {
            Vector3 overhead = room.Center + Vector3.up * 3.85f;
            AddLight("Room Work Light", null, overhead, room.Depth == 0 ? new Color(1f, .76f, .46f) : new Color(.80f, .87f, 1f),
                3.2f, 9.1f, LightType.Point);
        }

        AddLight("Garage bench wash", null, yard.Rooms[0].Center + new Vector3(0f, 2.85f, -5.65f),
            new Color(1f, .72f, .44f), 4.4f, 8f, LightType.Point);

        var saleLight = AddLight("Sale Pad Beacon", rover.sellZone.transform, Vector3.zero,
            new Color(.18f, 1f, .54f), 1.8f, 4.6f, LightType.Point);
        saleLight.transform.position = rover.sellZone.transform.position + Vector3.up * 1.8f;
    }

    private static Light AddLight(string name, Transform parent, Vector3 position,
        Color color, float intensity, float range, LightType type)
    {
        var light = new GameObject(name, typeof(Light)).GetComponent<Light>();
        light.transform.SetParent(parent, false);
        light.transform.localPosition = position;
        light.type = type;
        light.color = color;
        light.intensity = intensity;
        light.range = range;
        return light;
    }
}


