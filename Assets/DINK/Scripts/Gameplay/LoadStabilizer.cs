using UnityEngine;
using UnityEngine.InputSystem;

public sealed class LoadStabilizer : MonoBehaviour
{
    [SerializeField, Min(1f)] private float duration = 5f;
    [SerializeField, Min(0.5f)] private float interactionRange = 2.2f;
    [SerializeField, Range(0f, 1f)] private float stabilizedSway = 0.12f;

    private InputAction take;
    private InputAction use;
    private float activeUntil;
    private SkillCabinet nearby;

    public bool HasCharge { get; private set; }
    public float SecondsLeft => Mathf.Max(0f, activeUntil - Time.time);
    public float SwayMultiplier => SecondsLeft > 0f ? stabilizedSway : 1f;

    private void Awake()
    {
        take = new InputAction("Take Load Stabilizer", binding: "<Keyboard>/f");
        use = new InputAction("Use Load Stabilizer", binding: "<Keyboard>/leftShift");
        use.AddBinding("<Keyboard>/rightShift");
    }

    private void OnEnable()
    {
        take.Enable();
        use.Enable();
    }

    private void OnDisable()
    {
        take.Disable();
        use.Disable();
    }

    private void OnDestroy()
    {
        take.Dispose();
        use.Dispose();
    }

    public void Tick(ShiftLayout layout, LayerMask obstacles, bool hasLoad)
    {
        if (use.WasPressedThisFrame() && HasCharge && hasLoad && SecondsLeft <= 0f)
        {
            HasCharge = false;
            activeUntil = Time.time + duration;
        }

        nearby = HasCharge || SecondsLeft > 0f ? null : FindCabinet(layout, obstacles);
        if (take.WasPressedThisFrame() && nearby != null && nearby.TryTake())
        {
            HasCharge = true;
            nearby = null;
        }
    }

    public string GetHudText()
    {
        if (SecondsLeft > 0f)
            return $"Yük Sabitleyici aktif: {SecondsLeft:0.0} sn";
        if (HasCharge)
            return "Yük Sabitleyici hazır  |  Shift: Yük varken kullan";
        return nearby != null ? "F: Yük Sabitleyici al" : string.Empty;
    }

    private SkillCabinet FindCabinet(ShiftLayout layout, LayerMask obstacles)
    {
        if (layout == null)
            return null;

        Vector3 origin = transform.position + Vector3.up * 0.7f;
        float closestDistance = interactionRange * interactionRange;
        SkillCabinet closest = null;
        foreach (SkillCabinet cabinet in layout.SkillCabinets)
        {
            Vector3 target = cabinet.InteractionPoint;
            float distance = (target - origin).sqrMagnitude;
            if (!cabinet.IsAvailable || distance > closestDistance ||
                Physics.Linecast(origin, target, obstacles, QueryTriggerInteraction.Ignore))
                continue;

            closestDistance = distance;
            closest = cabinet;
        }

        return closest;
    }
}

