using UnityEngine;

public sealed class RushSalvage : MonoBehaviour
{
    private const int BaseValue = 25;
    private const int BonusCredits = 15;

    private YardPrototype rover;
    private PrototypeScrap template;
    private GameObject marker;
    private Material markerMaterial;
    private Vector3[] positions;
    private float startsAt;
    private float endsAt;
    private float noticeUntil;
    private float duration;
    private string resultNotice;
    private bool launched;

    public PrototypeScrap ActiveScrap { get; private set; }
    public float SecondsLeft => ActiveScrap != null ? Mathf.Max(0f, endsAt - Time.time) : 0f;

    public void Begin(YardPrototype player, PrototypeScrap scrapTemplate, int difficulty, int seed, Vector3[] spawnPositions)
    {
        rover = player;
        template = scrapTemplate;
        startsAt = Time.time + 16f;
        duration = 27f - difficulty * 3f;
        positions = (Vector3[])spawnPositions.Clone();
        var random = new System.Random(seed ^ 0x1AE716);
        for (int i = positions.Length - 1; i > 0; i--)
        {
            int pick = random.Next(i + 1);
            (positions[i], positions[pick]) = (positions[pick], positions[i]);
        }
    }

    private void Update()
    {
        if (rover == null || DinkMenus.IsPaused || DinkMenus.IsResultOpen)
            return;

        if (rover.IsGarageOpen || rover.HasLost || rover.HasWon)
        {
            if (marker != null)
                marker.SetActive(false);
            return;
        }

        if (!launched && Time.time >= startsAt)
            TrySpawn();

        if (ActiveScrap != null && SecondsLeft <= 0f)
        {
            ActiveScrap = null;
            if (marker != null)
                marker.SetActive(false);
            SetNotice("Bonus süresi doldu. Hurda normal değerinden satılabilir.");
        }
    }

    private void LateUpdate()
    {
        if (marker == null || !marker.activeSelf || ActiveScrap == null)
            return;

        marker.transform.SetPositionAndRotation(ActiveScrap.transform.position + Vector3.up * 1.3f,
            Quaternion.Euler(0f, Time.time * 92f, 45f));
    }

    public int ClaimBonus(PrototypeScrap scrap)
    {
        if (ActiveScrap == null || scrap != ActiveScrap || SecondsLeft <= 0f)
            return 0;

        ActiveScrap = null;
        marker.SetActive(false);
        SetNotice($"Acil satış tamamlandı! +{BonusCredits} kredi");
        return BonusCredits;
    }

    public string HudText()
    {
        if (SecondsLeft <= 0f)
            return Time.time < noticeUntil ? resultNotice : string.Empty;

        Vector3 direction = Vector3.ProjectOnPlane(ActiveScrap.transform.position - rover.transform.position, Vector3.up);
        string location;
        if (ActiveScrap.transform.IsChildOf(rover.cargoAnchor))
            location = "Yükte. Satışa dön!";
        else if (direction.magnitude <= 2f)
            location = "Hemen yanında";
        else
        {
            float angle = Vector3.SignedAngle(rover.transform.forward, direction, Vector3.up);
            string bearing = Mathf.Abs(angle) < 25f ? "önünde" : Mathf.Abs(angle) > 155f ? "arkanda" :
                angle > 0f ? "sağında" : "solunda";
            location = $"{bearing}, {Mathf.CeilToInt(direction.magnitude)} m";
        }

        return $"ACİL HURDA   {Mathf.CeilToInt(SecondsLeft)} sn   +{BonusCredits} kredi • {location}";
    }

    private void TrySpawn()
    {
        foreach (Vector3 point in positions)
        {
            if (Physics.CheckBox(point, new Vector3(.57f, .39f, .49f), Quaternion.identity,
                rover.obstacles.value | 1, QueryTriggerInteraction.Ignore))
                continue;

            launched = true;
            ActiveScrap = Instantiate(template, point, Quaternion.identity);
            ActiveScrap.name = "Acil Hurda";
            ActiveScrap.value = BaseValue;
            ActiveScrap.gameObject.SetActive(true);
            endsAt = Time.time + duration;
            CreateMarker();
            return;
        }
    }

    private void CreateMarker()
    {
        marker = GameObject.CreatePrimitive(PrimitiveType.Cube);
        marker.name = "Acil Hurda İşareti";
        marker.transform.SetParent(transform, false);
        marker.transform.localScale = Vector3.one * .42f;
        var collider = marker.GetComponent<Collider>();
        collider.enabled = false;
        Destroy(collider);

        markerMaterial = new Material(Shader.Find("Universal Render Pipeline/Unlit"))
            { color = new Color(1f, .65f, .08f) };
        marker.GetComponent<Renderer>().sharedMaterial = markerMaterial;
        marker.transform.position = ActiveScrap.transform.position + Vector3.up * 1.3f;
    }

    private void SetNotice(string message)
    {
        resultNotice = message;
        noticeUntil = Time.time + 3.5f;
    }

    private void OnDestroy()
    {
        if (markerMaterial != null)
            Destroy(markerMaterial);
    }
}


