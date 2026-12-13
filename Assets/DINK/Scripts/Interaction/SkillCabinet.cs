using UnityEngine;

public sealed class SkillCabinet : MonoBehaviour
{
    [SerializeField] private GameObject availableLight;

    public bool IsAvailable { get; private set; } = true;
    public Vector3 InteractionPoint => transform.position + Vector3.up * 0.8f;

    public bool TryTake()
    {
        if (!IsAvailable)
            return false;

        IsAvailable = false;
        availableLight.SetActive(false);
        return true;
    }
}

