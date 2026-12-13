using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed class WorkshopRoverPreview : MonoBehaviour, IDragHandler
{
    private static readonly Vector3[] Points = {
        new(0f, .56f, .56f), new(.61f, .32f, .48f), new(0f, .48f, -.84f)
    };
    private static readonly Vector3[] Views = {
        new(219f, 20f, 2.8f), new(272f, 12f, 2.5f), new(16f, 16f, 2.6f)
    };
    private Camera view;
    private RenderTexture texture;
    private Mesh floorMesh;
    private Material floorMaterial;
    private Transform stage;
    private Vector3 pose;
    private Vector3 desiredPose;
    private Vector3 target;
    private Vector3 desiredTarget;
    private Vector3 focusPoint;
    private RectTransform marker;

    public void Initialize(GameObject rover)
    {
        stage = new GameObject("Workshop Preview Stage").transform;
        stage.position = new Vector3(0f, -1200f, 0f);
        var model = Instantiate(rover, stage);
        model.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        foreach (var motion in model.GetComponentsInChildren<YardModelMotion>())
            motion.enabled = false;
        foreach (Transform child in model.GetComponentsInChildren<Transform>())
            child.gameObject.layer = 31;

        texture = new RenderTexture(720, 480, 24) { name = "Workshop Rover View", antiAliasing = 2 };
        GetComponent<RawImage>().texture = texture;
        view = new GameObject("Workshop Camera", typeof(Camera)).GetComponent<Camera>();
        view.transform.SetParent(stage, false);
        view.cullingMask = 1 << 31;
        view.targetTexture = texture;
        view.clearFlags = CameraClearFlags.SolidColor;
        view.backgroundColor = Color.clear;
        view.fieldOfView = 43f;
        view.nearClipPlane = .05f;
        view.farClipPlane = 12f;
        AddLight(new Vector3(2f, 3f, 2f), new Color(1f, .87f, .66f), 18f);
        AddLight(new Vector3(-2f, 1.7f, -2f), new Color(.53f, .85f, 1f), 13f);
        BuildFloorGrid(model.GetComponentInChildren<MeshRenderer>().sharedMaterial.shader);
        BuildOverlay();
        Focus(WorkshopProgress.Upgrade.Speed);
        target = desiredTarget;
        pose = desiredPose;
        UpdateView();
    }

    public void Focus(WorkshopProgress.Upgrade upgrade)
    {
        focusPoint = Points[(int)upgrade];
        desiredTarget = Vector3.Lerp(new Vector3(0f, .46f, 0f), focusPoint, .62f);
        desiredPose = Views[(int)upgrade];
    }

    public void OnDrag(PointerEventData eventData)
    {
        desiredPose.x -= eventData.delta.x * .33f;
        desiredPose.y = Mathf.Clamp(desiredPose.y + eventData.delta.y * .25f, -8f, 65f);
    }

    private void LateUpdate()
    {
        if (view == null)
            return;

        float blend = 1f - Mathf.Exp(-9f * Time.unscaledDeltaTime);
        target = Vector3.Lerp(target, desiredTarget, blend);
        pose.x = Mathf.LerpAngle(pose.x, desiredPose.x, blend);
        pose.y = Mathf.Lerp(pose.y, desiredPose.y, blend);
        pose.z = Mathf.Lerp(pose.z, desiredPose.z, blend);
        UpdateView();
    }

    private void UpdateView()
    {
        Quaternion orbit = Quaternion.Euler(pose.y, pose.x, 0f);
        view.transform.SetLocalPositionAndRotation(target + orbit * (Vector3.back * pose.z), orbit);
        Vector2 size = ((RectTransform)transform).rect.size;
        if (size.y > 0f)
            view.aspect = size.x / size.y;
        Vector3 spot = view.WorldToViewportPoint(stage.TransformPoint(focusPoint));
        marker.anchoredPosition = new Vector2((spot.x - .5f) * size.x, (spot.y - .5f) * size.y);
    }

    private void BuildFloorGrid(Shader shader)
    {
        const int halfCells = 6;
        const float cell = .23f;
        const float halfWidth = .004f;
        const float floor = -.055f;
        float edge = halfCells * cell;
        var vertices = new System.Collections.Generic.List<Vector3>();
        var indices = new System.Collections.Generic.List<int>();
        for (int i = -halfCells; i <= halfCells; i++)
        {
            float p = i * cell;
            Strip(new Vector3(p, floor, -edge), new Vector3(p, floor, edge), Vector3.right * halfWidth);
            Strip(new Vector3(-edge, floor, p), new Vector3(edge, floor, p), Vector3.back * halfWidth);
        }

        floorMesh = new Mesh { name = "Workshop Floor Grid" };
        floorMesh.SetVertices(vertices);
        floorMesh.SetTriangles(indices, 0);
        floorMesh.RecalculateNormals();
        floorMaterial = new Material(shader) { name = "Workshop Floor Lines" };
        floorMaterial.SetColor("_BaseColor", new Color(.035f, .05f, .036f));
        floorMaterial.SetColor("_EmissionColor", new Color(.032f, .061f, .037f));
        floorMaterial.EnableKeyword("_EMISSION");
        floorMaterial.SetFloat("_Smoothness", 0f);

        var grid = new GameObject("Workshop Perspective Grid", typeof(MeshFilter), typeof(MeshRenderer));
        grid.layer = 31;
        grid.transform.SetParent(stage, false);
        grid.GetComponent<MeshFilter>().sharedMesh = floorMesh;
        var renderer = grid.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = floorMaterial;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;

        void Strip(Vector3 start, Vector3 end, Vector3 side)
        {
            int first = vertices.Count;
            vertices.Add(start - side);
            vertices.Add(end - side);
            vertices.Add(end + side);
            vertices.Add(start + side);
            indices.Add(first);
            indices.Add(first + 1);
            indices.Add(first + 2);
            indices.Add(first);
            indices.Add(first + 2);
            indices.Add(first + 3);
        }
    }


    private void BuildOverlay()
    {
        // The workshop canvas supplies the full-screen grid.
        marker = (RectTransform)new GameObject("Selected Part Marker", typeof(RectTransform)).transform;
        marker.SetParent(transform, false);
        marker.sizeDelta = new Vector2(17f, 17f);
        marker.localRotation = Quaternion.Euler(0f, 0f, 45f);
        var lime = new Color(.92f, .97f, .35f);
        AddLine(marker, Vector2.zero, Vector2.right, new Vector2(0f, 2f), lime);
        AddLine(marker, Vector2.up, Vector2.one, new Vector2(0f, 2f), lime);
        AddLine(marker, Vector2.zero, Vector2.up, new Vector2(2f, 0f), lime);
        AddLine(marker, Vector2.right, Vector2.one, new Vector2(2f, 0f), lime);
    }

    private static void AddLine(Transform parent, Vector2 min, Vector2 max, Vector2 size, Color color)
    {
        var image = new GameObject("Preview Line", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        image.transform.SetParent(parent, false);
        image.color = color;
        image.raycastTarget = false;
        image.rectTransform.anchorMin = min;
        image.rectTransform.anchorMax = max;
        image.rectTransform.anchoredPosition = Vector2.zero;
        image.rectTransform.sizeDelta = size;
    }

    private void AddLight(Vector3 position, Color color, float intensity)
    {
        var light = new GameObject("Workshop Light", typeof(Light)).GetComponent<Light>();
        light.transform.SetParent(stage, false);
        light.transform.localPosition = position;
        light.type = LightType.Point;
        light.color = color;
        light.intensity = intensity;
        light.range = 7f;
        light.cullingMask = 1 << 31;
    }

    private void OnEnable()
    {
        if (stage != null)
            stage.gameObject.SetActive(true);
    }

    private void OnDisable()
    {
        if (stage != null)
            stage.gameObject.SetActive(false);
    }

    private void OnDestroy()
    {
        if (stage != null)
            Destroy(stage.gameObject);

        if (floorMesh != null)
            Destroy(floorMesh);
        if (floorMaterial != null)
            Destroy(floorMaterial);

        if (texture == null)
            return;

        if (view != null)
            view.targetTexture = null;
        texture.Release();
        Destroy(texture);
    }
}

