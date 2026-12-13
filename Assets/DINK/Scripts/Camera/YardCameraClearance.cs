using Unity.Cinemachine;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class YardCameraClearance : CinemachineExtension
{
    internal const int CameraObstacleLayer = 30;
    private const float Padding = .12f;
    private const float Skin = .035f;
    private const float RecoverySpeed = 7f;
    private Transform rover;
    private LayerMask obstacles;
    private Camera output;
    private float currentDistance;

    internal static void AddCameraVolumes(Transform level)
    {
        for (int layer = 0; layer < 32; layer++)
            Physics.IgnoreLayerCollision(CameraObstacleLayer, layer);

        foreach (BoxCollider wall in level.GetComponentsInChildren<BoxCollider>())
        {
            if (wall.gameObject.layer != YardPrototype.YardObstacleLayer || !wall.enabled || wall.isTrigger)
                continue;

            var volume = new GameObject("Camera Obstacle Volume", typeof(BoxCollider));
            volume.layer = CameraObstacleLayer;
            volume.transform.SetParent(wall.transform, false);
            var collider = volume.GetComponent<BoxCollider>();
            Vector3 scale = wall.transform.lossyScale;
            collider.center = wall.center;
            collider.size = wall.size + new Vector3(
                2f * Padding / Mathf.Max(.001f, Mathf.Abs(scale.x)), 0f,
                2f * Padding / Mathf.Max(.001f, Mathf.Abs(scale.z)));
            collider.isTrigger = true;
        }
    }

    internal void Bind(Transform target, LayerMask obstacleLayers, Camera camera)
    {
        rover = target;
        output = camera;
        obstacles = obstacleLayers.value | (1 << CameraObstacleLayer);
        currentDistance = float.PositiveInfinity;
    }

    protected override void PostPipelineStageCallback(CinemachineVirtualCameraBase virtualCamera,
        CinemachineCore.Stage stage, ref CameraState state, float deltaTime)
    {
        if (stage != CinemachineCore.Stage.Body || rover == null)
            return;

        Vector3 eye = rover.position + Vector3.up * .85f;
        Vector3 offset = state.RawPosition - eye;
        float desiredDistance = offset.magnitude;
        if (desiredDistance < .001f)
            return;

        Vector3 direction = offset / desiredDistance;
        float near = state.Lens.NearClipPlane;
        float halfHeight = near * Mathf.Tan(state.Lens.FieldOfView * Mathf.Deg2Rad * .5f);
        float radius = Mathf.Max(.16f, new Vector3(halfHeight * output.aspect, halfHeight, near).magnitude);
        float allowedDistance = desiredDistance;
        if (Physics.SphereCast(eye, radius, direction, out RaycastHit hit, desiredDistance,
                obstacles, QueryTriggerInteraction.Collide))
            allowedDistance = Mathf.Max(0f, hit.distance - Skin);
        else if (Physics.Raycast(eye, direction, out hit, desiredDistance,
                obstacles, QueryTriggerInteraction.Collide))
            allowedDistance = Mathf.Max(0f, hit.distance - radius - Skin);

        if (deltaTime < 0f || allowedDistance < currentDistance)
            currentDistance = allowedDistance;
        else
            currentDistance = Mathf.MoveTowards(currentDistance, allowedDistance, RecoverySpeed * deltaTime);

        state.RawPosition = eye + direction * currentDistance;
    }
}

