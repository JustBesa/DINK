using UnityEngine;
using UnityEngine.AI;

public sealed class YardModelMotion : MonoBehaviour
{
    [SerializeField] private Transform[] wheels = System.Array.Empty<Transform>();
    [SerializeField, Min(0.05f)] private float wheelRadius = 0.26f;
    [SerializeField] private Transform leftLeg;
    [SerializeField] private Transform rightLeg;
    [SerializeField] private Transform leftClaw;
    [SerializeField] private Transform rightClaw;
    [SerializeField] private Renderer beacon;

    private YardRobot robot;
    private NavMeshAgent agent;
    private MaterialPropertyBlock beaconProperties;
    private Vector3 lastPosition;
    private float wheelAngle;
    private float walkPhase;
    private float walkBlend;
    private float gripBlend;

    private void OnEnable()
    {
        robot = GetComponentInParent<YardRobot>();
        agent = GetComponentInParent<NavMeshAgent>();
        lastPosition = transform.position;
        if (beacon != null)
            beaconProperties = new MaterialPropertyBlock();
    }

    private void LateUpdate()
    {
        Vector3 delta = Vector3.ProjectOnPlane(transform.position - lastPosition, Vector3.up);
        lastPosition = transform.position;
        if (delta.sqrMagnitude > 4f)
            delta = Vector3.zero;

        wheelAngle = Mathf.Repeat(wheelAngle + Vector3.Dot(delta, transform.forward) /
            wheelRadius * Mathf.Rad2Deg, 360f);
        foreach (Transform wheel in wheels)
            wheel.localRotation = Quaternion.Euler(wheelAngle, 0f, 0f);

        if (leftLeg != null && rightLeg != null)
        {
            walkPhase = Mathf.Repeat(walkPhase + delta.magnitude * 10f, 2f * Mathf.PI);
            float speed = agent != null && agent.isOnNavMesh ? agent.velocity.magnitude : 0f;
            walkBlend = Mathf.MoveTowards(walkBlend, Mathf.Clamp01(speed / 1.4f), Time.deltaTime * 5f);
            float angle = Mathf.Sin(walkPhase) * 29f * walkBlend;
            leftLeg.localRotation = Quaternion.Euler(angle, 0f, 0f);
            rightLeg.localRotation = Quaternion.Euler(-angle, 0f, 0f);
        }

        if (leftClaw != null && rightClaw != null && robot != null)
        {
            bool reaching = robot.CurrentState is YardRobot.State.Collect or YardRobot.State.Deliver;
            gripBlend = Mathf.MoveTowards(gripBlend, reaching ? 1f : 0f, Time.deltaTime * 4f);
            float spread = Mathf.Lerp(13f, -13f, gripBlend);
            leftClaw.localRotation = Quaternion.Euler(0f, -spread, 0f);
            rightClaw.localRotation = Quaternion.Euler(0f, spread, 0f);
        }

        if (beacon != null && robot != null && robot.statusLight != null)
        {
            beaconProperties.SetColor("_BaseColor", robot.statusLight.color);
            beacon.SetPropertyBlock(beaconProperties);
        }
    }
}

