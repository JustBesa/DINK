using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public sealed class PrototypeScrap : MonoBehaviour
{
    [Min(1)] public int value = 10;

    private Rigidbody body;
    public Rigidbody Body => body != null ? body : body = GetComponent<Rigidbody>();
}

