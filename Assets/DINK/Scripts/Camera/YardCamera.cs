using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

[DefaultExecutionOrder(-50)]
[DisallowMultipleComponent]
[RequireComponent(typeof(Camera), typeof(CinemachineBrain))]
public sealed class YardCamera : MonoBehaviour
{
    [SerializeField] private CinemachineCamera chaseCamera;
    [SerializeField, Range(6f, 22f)] private float pitch = 13f;
    [SerializeField, Range(3f, 6f)] private float distance = 5.3f;
    [SerializeField, Min(0f)] private float lookAhead = 2.2f;
    [SerializeField, Min(0.01f)] private float followTime = 0.12f;
    [SerializeField, Min(0.01f)] private float turnTime = 0.22f;

    private Transform target;
    private YardCameraClearance clearance;
    private Transform followPoint;
    private Transform aimPoint;
    private float yaw;
    private float orbitYaw;
    private float orbitPitch;
    private float viewPitch;
    private float pitchVelocity;
    private float yawVelocity;
    private Vector3 pivot;
    private Vector3 pivotVelocity;
    private bool initialized;

    public void Bind(Transform followTarget, LayerMask levelObstacles)
    {
        target = followTarget;
        GetComponent<CinemachineBrain>().UpdateMethod = CinemachineBrain.UpdateMethods.LateUpdate;
        if (chaseCamera == null)
            chaseCamera = new GameObject("DINK Follow Camera").AddComponent<CinemachineCamera>();

        followPoint = CreateTarget("Camera Follow Target");
        aimPoint = CreateTarget("Camera Look Target");
        chaseCamera.Lens = LensSettings.FromCamera(GetComponent<Camera>());
        chaseCamera.Follow = followPoint;
        chaseCamera.LookAt = aimPoint;

        var body = chaseCamera.GetComponent<CinemachineThirdPersonFollow>();
        if (body == null)
            body = chaseCamera.gameObject.AddComponent<CinemachineThirdPersonFollow>();

        body.Damping = Vector3.zero;
        body.ShoulderOffset = Vector3.zero;
        body.VerticalArmLength = 0f;
        body.CameraDistance = distance;
        body.AvoidObstacles = default;
        if (!chaseCamera.TryGetComponent<CinemachineHardLookAt>(out _))
            chaseCamera.gameObject.AddComponent<CinemachineHardLookAt>();

        if (!chaseCamera.TryGetComponent(out clearance))
            clearance = chaseCamera.gameObject.AddComponent<YardCameraClearance>();
        clearance.Bind(target, levelObstacles, GetComponent<Camera>());
        UpdateTargets();
    }

    private Transform CreateTarget(string name)
    {
        Transform point = new GameObject(name).transform;
        point.SetParent(target, false);
        return point;
    }

    private void LateUpdate()
    {
        if (target != null && Time.deltaTime > 0f)
            UpdateTargets();
    }

    private void UpdateTargets()
    {
        bool adjusting = ReadOrbitInput();
        Vector3 eye = target.position + Vector3.up * .85f;
        float heading = target.eulerAngles.y + orbitYaw;
        float requestedPitch = Mathf.Clamp(pitch + orbitPitch, 6f, 20f);
        if (!initialized || (pivot - eye).sqrMagnitude > 64f)
        {
            initialized = true;
            yaw = heading;
            viewPitch = requestedPitch;
            pitchVelocity = 0f;
            yawVelocity = 0f;
            pivot = eye;
            pivotVelocity = Vector3.zero;
            chaseCamera.PreviousStateIsValid = false;
        }
        else
        {
            float response = adjusting ? .09f : turnTime;
            yaw = Mathf.SmoothDampAngle(yaw, heading, ref yawVelocity, response);
            viewPitch = Mathf.SmoothDamp(viewPitch, requestedPitch, ref pitchVelocity, response);
            pivot = Vector3.SmoothDamp(pivot, eye, ref pivotVelocity, followTime);
        }

        followPoint.SetPositionAndRotation(pivot, Quaternion.Euler(viewPitch, yaw, 0f));
        aimPoint.position = pivot + target.forward * lookAhead;
    }

    private bool ReadOrbitInput()
    {
        if (DinkMenus.IsPaused || DinkMenus.IsResultOpen)
            return false;

        var mouse = Mouse.current;
        if (mouse == null || !mouse.rightButton.isPressed)
        {
            orbitYaw = 0f;
            orbitPitch = 0f;
            return false;
        }

        Vector2 delta = mouse.delta.ReadValue();
        orbitYaw = Mathf.Clamp(orbitYaw + delta.x * .23f, -80f, 80f);
        orbitPitch = Mathf.Clamp(orbitPitch - delta.y * .16f, 6f - pitch, 20f - pitch);
        return true;
    }
}


