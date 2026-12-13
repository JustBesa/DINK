using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(CharacterController), typeof(LoadStabilizer))]
public sealed class YardPrototype : MonoBehaviour
{
    public Camera followCamera;
    public Transform cargoAnchor;
    public Collider sellZone;
    internal const int YardObstacleLayer = 3;
    public LayerMask obstacles;
    [Min(1)] public int quota = 40;
    [Min(1)] public float shiftSeconds = 90f;

    private readonly List<PrototypeScrap> cargo = new();
    private CharacterController controller;
    private InputAction move;
    private InputAction grab;
    private InputAction drop;
    private InputAction jump;
    private InputAction restart;
    private InputAction advance;
    private ShiftLayout layout;
    private LoadStabilizer stabilizer;
    private float cargoSway;

    public void SetShiftRules(int shiftQuota, float seconds)
    {
        quota = shiftQuota;
        shiftSeconds = seconds;
        remaining = seconds;
    }
    [Header("Arcade Driving")]
    [SerializeField, Min(0.1f)] private float driveSpeed = 7f;
    [SerializeField, Min(0.1f)] private float acceleration = 32f;
    [SerializeField, Min(0.1f)] private float braking = 41f;
    [SerializeField, Min(0.1f)] private float reversalBraking = 76f;
    [SerializeField, Min(1f)] private float parkedTurnRate = 72f;
    [SerializeField, Min(1f)] private float movingTurnRate = 82f;
    [SerializeField, Min(0.1f)] private float steeringResponse = 6f;
    [SerializeField, Min(0.1f)] private float jumpSpeed = 5.6f;

    private Vector3 planarVelocity;
    private float steering;
    private float EffectiveDriveSpeed => driveSpeed * WorkshopProgress.SpeedMultiplier;
    private float signedSpeed;
    private float groundedUntil = float.NegativeInfinity;
    private float jumpUntil = float.NegativeInfinity;
    private float verticalSpeed;
    private float remaining;
    private int total;
    public event System.Action<Vector3> CargoNoise;

    private bool blocked;
    private float nextNoise;
    private float nextInspection;

    private float saleNoticeUntil;
    private int lastSale;

    internal float SecondsRemaining => remaining;
    internal int CargoCount => cargo.Count;
    internal int CargoValue
    {
        get
        {
            int value = 0;
            foreach (PrototypeScrap scrap in cargo)
                value += scrap.value;
            return value;
        }
    }
    internal bool CargoBlocked => blocked;
    internal LoadStabilizer HudStabilizer => stabilizer;
    internal string RushNotice => layout?.Rush?.HudText();
    internal int RecentSale => Time.time < saleNoticeUntil ? lastSale : 0;
    public bool ShowsInspectionPenalty => Time.time < nextInspection;

    public bool ApplyInspectionPenalty()
    {
        if (DinkMenus.IsPaused || Finished || ShowsInspectionPenalty)
            return false;

        nextInspection = Time.time + 2f;
        remaining = Mathf.Max(0f, remaining - 5f);
        return true;
    }
    private bool Finished => total >= quota || remaining <= 0f;
    public bool IsGarageOpen => layout != null && total >= quota && layout.Difficulty < 3;
    public bool HasWon => layout != null && layout.Difficulty == 3 && total >= quota;
    public bool HasLost => remaining <= 0f && total < quota;
    public int SoldValue => total;
    public int ShiftDifficulty => layout != null ? layout.Difficulty : 1;
    public int ShiftSeed => layout != null ? layout.Seed : 0;

    private void Awake()
    {
        obstacles = obstacles.value | (1 << YardObstacleLayer);
        controller = GetComponent<CharacterController>();
        controller.minMoveDistance = 0f;
        var cameraRig = followCamera.GetComponent<YardCamera>();
        if (cameraRig == null)
            cameraRig = followCamera.gameObject.AddComponent<YardCamera>();
        cameraRig.Bind(transform, obstacles);
        remaining = shiftSeconds;
        move = new InputAction("Move", InputActionType.Value);
        move.AddCompositeBinding("2DVector(mode=1)")
            .With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s")
            .With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
        grab = new InputAction("Grab", binding: "<Keyboard>/e");
        drop = new InputAction("Drop", binding: "<Keyboard>/q");
        jump = new InputAction("Jump", binding: "<Keyboard>/space");
        restart = new InputAction("Restart", binding: "<Keyboard>/r");
        advance = new InputAction("Next Shift", binding: "<Keyboard>/n");
        layout = FindFirstObjectByType<ShiftLayout>();
        gameObject.AddComponent<DinkShiftHud>().Build(this);
        stabilizer = GetComponent<LoadStabilizer>();
    }

    private void OnEnable()
    {
        move.Enable();
        grab.Enable();
        drop.Enable();
        jump.Enable();
        restart.Enable();
        advance.Enable();
    }

    private void OnDisable()
    {
        move.Disable();
        grab.Disable();
        drop.Disable();
        jump.Disable();
        restart.Disable();
        advance.Disable();
    }

    private void OnDestroy()
    {
        move.Dispose();
        grab.Dispose();
        drop.Dispose();
        jump.Dispose();
        restart.Dispose();
        advance.Dispose();
    }

    private void Update()
    {
        if (DinkMenus.IsPaused || DinkMenus.IsResultOpen || HasWon || HasLost)
            return;

        if (IsGarageOpen)
        {
            var keyboard = Keyboard.current;
            if (keyboard?.digit1Key.wasPressedThisFrame == true)
                GarageProgress.TryBuy(GarageProgress.Upgrade.Brakes);
            if (keyboard?.digit2Key.wasPressedThisFrame == true)
                GarageProgress.TryBuy(GarageProgress.Upgrade.Magnet);

            if (advance.WasPressedThisFrame())
            {
                AdvanceToNextShift();
                return;
            }
        }
        if (restart.WasPressedThisFrame())
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
            return;
        }

        if (Finished)
            return;

        remaining = Mathf.Max(0f, remaining - Time.deltaTime);
        if (HasLost)
            return;

        if (grab.WasPressedThisFrame())
            GrabClosest();
        if (drop.WasPressedThisFrame())
            DropLast();

        stabilizer.Tick(layout, obstacles, cargo.Count > 0);
        Drive(move.ReadValue<Vector2>());
        if (sellZone.bounds.Contains(transform.position))
            SellCargo();
    }

    private void Drive(Vector2 input)
    {
        float dt = Time.deltaTime;
        float loadMass = 0f;
        foreach (PrototypeScrap scrap in cargo)
            loadMass += scrap.Body.mass;

        float topSpeedFactor = 1f / (1f + loadMass * 0.065f);
        float accelerationFactor = 1f / (1f + loadMass * 0.035f);
        float throttle = input.y;
        float targetSpeed = throttle * EffectiveDriveSpeed * topSpeedFactor * (throttle < 0f ? 0.55f : 1f);
        float rate = Mathf.Abs(targetSpeed) > 0.001f ? acceleration : braking * GarageProgress.BrakeMultiplier;
        if (signedSpeed * targetSpeed < 0f)
            rate = reversalBraking * GarageProgress.BrakeMultiplier;
        signedSpeed = Mathf.MoveTowards(signedSpeed, targetSpeed, rate * accelerationFactor * dt);

        float steeringRate = steering * input.x < 0f ? steeringResponse * 2.2f : steeringResponse;
        steering = Mathf.MoveTowards(steering, input.x, dt * steeringRate);
        float speedFraction = Mathf.Clamp01(Mathf.Abs(signedSpeed) / EffectiveDriveSpeed);
        float turnRate = Mathf.Lerp(parkedTurnRate, movingTurnRate, speedFraction);
        float reverse = signedSpeed < -0.1f ? -1f : 1f;
        blocked = false;
        Quaternion start = transform.rotation;
        float turn = steering * turnRate * reverse * dt;
        float originalSway = cargoSway;
        bool startedOverlapping = CargoHitsWall(Vector3.zero);
        float initialContact = startedOverlapping ? CargoContactDepth(Vector3.zero) : 0f;

        transform.rotation = start * Quaternion.Euler(0f, turn, 0f);
        Vector3 travel = transform.forward * (signedSpeed * dt);
        if (!TryHitchPose(travel, turn, originalSway, initialContact, dt))
        {
            transform.rotation = start;
            travel = transform.forward * (signedSpeed * dt);
            if (!TryHitchPose(travel, 0f, originalSway, initialContact, dt))
            {
                travel = Vector3.zero;
                signedSpeed = 0f;
                // Keep rotating in place when there is room for the tow, even if the requested travel is blocked.
                transform.rotation = start * Quaternion.Euler(0f, turn, 0f);
                if (!TryHitchPose(Vector3.zero, turn, originalSway, initialContact, dt))
                    transform.rotation = start;
            }

            blocked = true;
        }

        planarVelocity = travel / Mathf.Max(dt, .0001f);
        if (blocked && Time.time >= nextNoise)
        {
            nextNoise = Time.time + 0.8f;
            CargoNoise?.Invoke(cargoAnchor.position);
        }

        if (controller.isGrounded && verticalSpeed <= 0f)
        {
            verticalSpeed = -2f;
            groundedUntil = Time.time + 0.10f;
        }

        if (jump.WasPressedThisFrame())
            jumpUntil = Time.time + 0.12f;

        if (Time.time <= groundedUntil && Time.time <= jumpUntil)
        {
            verticalSpeed = jumpSpeed * WorkshopProgress.JumpMultiplier;
            groundedUntil = float.NegativeInfinity;
            jumpUntil = float.NegativeInfinity;
        }
        else
        {
            verticalSpeed = Mathf.Max(-22f, verticalSpeed - 18f * dt);
        }

        Vector3 beforeMove = transform.position;
        CollisionFlags contact = controller.Move(travel + Vector3.up * (verticalSpeed * dt));
        if ((contact & CollisionFlags.Sides) != 0 && !CargoFits(Vector3.zero, initialContact))
        {
            // CharacterController sliding can otherwise push the tow into a wall sideways.
            Vector3 actual = transform.position;
            controller.enabled = false;
            transform.position = new Vector3(beforeMove.x, actual.y, beforeMove.z);
            controller.enabled = true;
            planarVelocity = Vector3.zero;
            signedSpeed = 0f;
        }

        if ((contact & CollisionFlags.Sides) != 0 && travel.sqrMagnitude > 0.0001f)
        {
            Vector3 moved = Vector3.ProjectOnPlane(transform.position - beforeMove, Vector3.up);
            if (moved.sqrMagnitude < travel.sqrMagnitude * 0.04f)
                signedSpeed = 0f;
        }
        if ((contact & CollisionFlags.Above) != 0 && verticalSpeed > 0f)
            verticalSpeed = 0f;
    }

    private bool TryHitchPose(Vector3 step, float turn, float previous, float contact, float dt)
    {
        if (cargo.Count == 0)
        {
            SetHitchAngle(0f);
            return true;
        }

        float motion = Mathf.Clamp01(Mathf.Abs(signedSpeed) / EffectiveDriveSpeed);
        float sway = Mathf.Clamp(-turn / Mathf.Max(dt, .001f) * .17f, -24f, 24f)
            * motion * stabilizer.SwayMultiplier;
        float wanted = Mathf.Lerp(previous, sway, 1f - Mathf.Exp(-14f * dt));
        float compensated = previous - turn;
        float swing = Mathf.Min(7f, dt * 330f);

        if (TryAngle(wanted) || TryAngle(compensated) || TryAngle(previous) ||
            TryAngle(compensated + swing) || TryAngle(compensated - swing))
            return true;

        SetHitchAngle(previous);
        return false;

        bool TryAngle(float angle)
        {
            angle = Mathf.Clamp(angle, -68f, 68f);
            SetHitchAngle((previous + angle) * .5f);
            if (!CargoFits(step * .5f, contact))
                return false;

            SetHitchAngle(angle);
            return CargoFits(Vector3.zero, contact) && CargoFits(step, contact);
        }
    }

    private void SetHitchAngle(float angle)
    {
        cargoSway = angle;
        cargoAnchor.localRotation = Quaternion.Euler(0f, angle, 0f);
    }

    private bool CargoFits(Vector3 step, float previousContact)
    {
        if (!CargoHitsWall(step))
            return true;

        return previousContact > 0f && CargoContactDepth(step) <= previousContact + .00005f;
    }

    private readonly Collider[] cargoWallHits = new Collider[16];

    private float CargoContactDepth(Vector3 step)
    {
        float contact = 0f;
        foreach (PrototypeScrap scrap in cargo)
        {
            if (!scrap.TryGetComponent(out Collider shape))
                continue;
            Transform piece = scrap.transform;
            Vector3 position = piece.position + step;
            int count = Physics.OverlapBoxNonAlloc(position, piece.lossyScale * .47f, cargoWallHits,
                piece.rotation, obstacles, QueryTriggerInteraction.Ignore);

            for (int index = 0; index < count; index++)
            {
                Collider wall = cargoWallHits[index];
                if (Physics.ComputePenetration(shape, position, piece.rotation, wall,
                    wall.transform.position, wall.transform.rotation, out _, out float depth))
                    contact += depth;
            }
        }

        return contact;
    }

    private bool CargoHitsWall(Vector3 travel)
    {
        foreach (PrototypeScrap scrap in cargo)
        {
            Vector3 halfSize = scrap.transform.lossyScale * 0.47f;
            if (Physics.CheckBox(scrap.transform.position + travel, halfSize,
                scrap.transform.rotation, obstacles, QueryTriggerInteraction.Ignore))
                return true;
        }

        return false;
    }

    private void GrabClosest()
    {
        PrototypeScrap closest = FindNearbyScrap(out Vector3 closestSlot, out Quaternion closestRotation);
        if (closest == null)
            return;

        closest.Body.isKinematic = true;
        closest.Body.detectCollisions = false;
        closest.transform.SetParent(cargoAnchor, true);
        closest.transform.SetLocalPositionAndRotation(closestSlot, closestRotation);
        cargo.Add(closest);
    }

    internal bool CanGrabNearbyScrap() => FindNearbyScrap(out _, out _) != null;

    private PrototypeScrap FindNearbyScrap(out Vector3 closestSlot, out Quaternion closestRotation)
    {
        closestSlot = default;
        closestRotation = Quaternion.identity;
        if (cargo.Count >= 3)
            return null;

        PrototypeScrap closest = null;
        float bestDistance = GarageProgress.MagnetRange;
        Vector3 origin = cargoAnchor.position;

        foreach (PrototypeScrap scrap in FindObjectsByType<PrototypeScrap>(FindObjectsSortMode.None))
        {
            if (!scrap.IsAvailable || !scrap.TryGetComponent(out Collider shape))
                continue;

            Vector3 offset = shape.ClosestPoint(origin) - origin;
            float distance = offset.magnitude;
            if (distance >= bestDistance || (distance > .01f && Physics.Raycast(origin,
                offset / distance, distance, obstacles, QueryTriggerInteraction.Ignore)))
                continue;

            if (!TryFindCargoSlot(scrap.transform.localScale, out Vector3 slot, out Quaternion rotation))
                continue;

            closest = scrap;
            closestSlot = slot;
            closestRotation = rotation;
            bestDistance = distance;
        }

        return closest;
    }

    private bool TryFindCargoSlot(Vector3 size, out Vector3 slot, out Quaternion rotation)
    {
        float edge = .42f;
        foreach (PrototypeScrap existing in cargo)
        {
            Transform item = existing.transform;
            float halfLength = CargoHalfLength(item.localScale, item.localRotation);
            edge = Mathf.Min(edge, item.localPosition.z - halfLength - .14f);
        }

        rotation = Quaternion.identity;
        if (Fits(rotation, out slot))
            return true;

        if (size.x <= size.z * 1.5f)
            return false;

        rotation = Quaternion.Euler(0f, 90f, 0f);
        return Fits(rotation, out slot);

        bool Fits(Quaternion orientation, out Vector3 position)
        {
            position = new Vector3(0f, size.y * .5f, edge - CargoHalfLength(size, orientation));
            return !Physics.CheckBox(cargoAnchor.TransformPoint(position), size * .47f,
                cargoAnchor.rotation * orientation, obstacles, QueryTriggerInteraction.Ignore);
        }
    }

    private static float CargoHalfLength(Vector3 size, Quaternion rotation)
    {
        Vector3 x = rotation * Vector3.right;
        Vector3 z = rotation * Vector3.forward;
        return .5f * (Mathf.Abs(x.z) * size.x + Mathf.Abs(z.z) * size.z);
    }

    private void DropLast()
    {
        if (cargo.Count == 0)
            return;

        int index = cargo.Count - 1;
        PrototypeScrap scrap = cargo[index];
        cargo.RemoveAt(index);
        scrap.transform.SetParent(null, true);
        scrap.Body.detectCollisions = true;
        scrap.Body.isKinematic = false;
        scrap.Body.linearVelocity = planarVelocity * 0.4f;
        scrap.MarkDropped();
        CargoNoise?.Invoke(scrap.transform.position);
    }

    private void SellCargo()
    {
        int saleValue = 0;
        int bonus = 0;
        foreach (PrototypeScrap scrap in cargo)
        {
            saleValue += scrap.value;
            bonus += layout?.Rush?.ClaimBonus(scrap) ?? 0;
            Destroy(scrap.gameObject);
        }

        cargo.Clear();
        total += saleValue;
        GarageProgress.CreditSale(saleValue + bonus);
        WorkshopProgress.CreditSale(saleValue + bonus);
        if (saleValue + bonus > 0)
        {
            lastSale = saleValue + bonus;
            saleNoticeUntil = Time.time + 2.5f;
        }
    }
    internal void AdvanceToNextShift()
    {
        if (IsGarageOpen)
            layout.LoadShift(layout.Difficulty + 1);
    }
}