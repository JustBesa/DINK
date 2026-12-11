using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public sealed class PrototypeScrap : MonoBehaviour
{
    [Min(1)] public int value = 10;

    private Rigidbody body;
    public Rigidbody Body => body != null ? body : body = GetComponent<Rigidbody>();
    public bool IsAvailable => !Body.isKinematic;
    public bool WasDropped { get; private set; }

    public void MarkDropped() => WasDropped = true;

    public bool TryAttachToRobot(Transform robot)
    {
        if (!IsAvailable)
            return false;

        Body.isKinematic = true;
        Body.detectCollisions = false;
        transform.SetParent(robot, true);
        transform.SetLocalPositionAndRotation(new Vector3(0f, 0.7f, -0.7f), Quaternion.identity);
        return true;
    }

    public void ReleaseFromRobot()
    {
        transform.SetParent(null, true);
        Body.detectCollisions = true;
        Body.isKinematic = false;
        WasDropped = false;
    }
}
