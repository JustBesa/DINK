using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(CharacterController))]
public sealed class YardPrototype : MonoBehaviour
{
    public Camera followCamera;
    public Transform cargoAnchor;
    public Collider sellZone;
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
    private float speed;
    private float verticalSpeed;
    private float remaining;
    private int total;
    public event System.Action<Vector3> CargoNoise;

    private bool blocked;
    private float nextNoise;
    private float nextInspection;

    public void ApplyInspectionPenalty()
    {
        if (Finished || Time.time < nextInspection)
            return;

        nextInspection = Time.time + 2f;
        remaining = Mathf.Max(0f, remaining - 5f);
    }
    private bool Finished => total >= quota || remaining <= 0f;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        remaining = shiftSeconds;
        move = new InputAction("Move", InputActionType.Value);
        move.AddCompositeBinding("2DVector")
            .With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s")
            .With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
        grab = new InputAction("Grab", binding: "<Keyboard>/e");
        drop = new InputAction("Drop", binding: "<Keyboard>/q");
        jump = new InputAction("Jump", binding: "<Keyboard>/space");
        restart = new InputAction("Restart", binding: "<Keyboard>/r");
    }

    private void OnEnable()
    {
        move.Enable();
        grab.Enable();
        drop.Enable();
        jump.Enable();
        restart.Enable();
    }

    private void OnDisable()
    {
        move.Disable();
        grab.Disable();
        drop.Disable();
        jump.Disable();
        restart.Disable();
    }

    private void OnDestroy()
    {
        move.Dispose();
        grab.Dispose();
        drop.Dispose();
        jump.Dispose();
        restart.Dispose();
    }

    private void Update()
    {
        if (restart.WasPressedThisFrame())
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
            return;
        }

        if (Finished)
            return;

        remaining = Mathf.Max(0f, remaining - Time.deltaTime);
        if (grab.WasPressedThisFrame())
            GrabClosest();
        if (drop.WasPressedThisFrame())
            DropLast();

        Drive(move.ReadValue<Vector2>());
        if (sellZone.bounds.Contains(transform.position))
            SellCargo();
    }

    private void Drive(Vector2 input)
    {
        float dt = Time.deltaTime;
        float mass = 0f;
        foreach (PrototypeScrap scrap in cargo)
            mass += scrap.Body.mass;

        float load = 1f / (1f + mass * 0.09f);
        Quaternion previousRotation = transform.rotation;
        transform.Rotate(0f, input.x * 115f * dt, 0f);
        blocked = CargoHitsWall(Vector3.zero);
        if (blocked)
            transform.rotation = previousRotation;

        float targetSpeed = input.y * (input.y < 0f ? 3f : 7f) * load;
        speed = Mathf.MoveTowards(speed, targetSpeed, 12f * load * dt);
        Vector3 travel = transform.forward * (speed * dt);
        if (travel.sqrMagnitude > 0f && CargoHitsWall(travel))
        {
            blocked = true;
            if (Time.time >= nextNoise)
            {
                nextNoise = Time.time + 0.8f;
                CargoNoise?.Invoke(cargoAnchor.position);
            }
            travel = Vector3.zero;
            speed = 0f;
        }

        if (controller.isGrounded)
            verticalSpeed = jump.WasPressedThisFrame() ? 5f : -2f;

        verticalSpeed -= 16f * dt;
        controller.Move(travel + Vector3.up * (verticalSpeed * dt));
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
        if (cargo.Count >= 3)
            return;

        PrototypeScrap closest = null;
        float bestDistance = 3.2f;
        foreach (PrototypeScrap scrap in FindObjectsByType<PrototypeScrap>(FindObjectsSortMode.None))
        {
            if (!scrap.IsAvailable)
                continue;

            Vector3 offset = scrap.transform.position - cargoAnchor.position;
            float distance = offset.magnitude;
            if (distance >= bestDistance || Physics.Raycast(cargoAnchor.position,
                offset.normalized, distance, obstacles, QueryTriggerInteraction.Ignore))
                continue;

            closest = scrap;
            bestDistance = distance;
        }

        if (closest == null)
            return;

        Transform item = closest.transform;
        Vector3 slot = new(0f, item.localScale.y * 0.5f, -cargo.Count * 1f);
        Vector3 position = cargoAnchor.TransformPoint(slot);
        if (Physics.CheckBox(position, item.localScale * 0.47f, cargoAnchor.rotation,
            obstacles, QueryTriggerInteraction.Ignore))
            return;

        closest.Body.isKinematic = true;
        closest.Body.detectCollisions = false;
        item.SetParent(cargoAnchor, true);
        item.SetLocalPositionAndRotation(slot, Quaternion.identity);
        cargo.Add(closest);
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
        scrap.Body.linearVelocity = transform.forward * (speed * 0.4f);
        scrap.MarkDropped();
        CargoNoise?.Invoke(scrap.transform.position);
    }

    private void SellCargo()
    {
        foreach (PrototypeScrap scrap in cargo)
        {
            total += scrap.value;
            Destroy(scrap.gameObject);
        }

        cargo.Clear();
    }

    private void LateUpdate()
    {
        Vector3 target = transform.position + Vector3.up * 0.8f;
        Vector3 offset = -transform.forward * 6.2f + Vector3.up * 3.7f;
        float distance = offset.magnitude;
        if (Physics.SphereCast(target, 0.25f, offset.normalized, out RaycastHit hit,
            distance, obstacles, QueryTriggerInteraction.Ignore))
            offset = offset.normalized * Mathf.Max(0.3f, hit.distance - 0.15f);

        followCamera.transform.position = target + offset;
        followCamera.transform.LookAt(target);
    }

    private void OnGUI()
    {
        int loadValue = 0;
        foreach (PrototypeScrap scrap in cargo)
            loadValue += scrap.value;

        GUILayout.BeginArea(new Rect(16, 16, 370, 155), GUI.skin.box);
        GUILayout.Label($"DINK   |   Kota: {total}/{quota}   |   Sure: {Mathf.CeilToInt(remaining)}");
        GUILayout.Label($"Yuk: {cargo.Count}/3   |   Deger: {loadValue}");
        GUILayout.Label("WASD Sur   E Cek   Q Birak   SPACE Zipla   R Tekrar");
        if (Finished)
            GUILayout.Label(total >= quota ? "Vardiya tamamlandi. R ile tekrar oyna." : "Sure doldu. R ile tekrar dene.");
        else if (Time.time < nextInspection)
            GUILayout.Label("Denetci yakaladi. 5 saniye kaybettin.");
        else if (blocked)
            GUILayout.Label("Yuk gecide takildi. Q ile son parcayi birak.");
        GUILayout.EndArea();
    }
}


