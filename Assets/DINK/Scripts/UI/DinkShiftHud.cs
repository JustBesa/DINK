using UnityEngine;
using UnityEngine.UI;

public sealed class DinkShiftHud : MonoBehaviour
{
    private static readonly Color Lime = new(.92f, .97f, .35f);
    private static readonly Color Mint = new(.46f, .98f, .84f);
    private static readonly Color Pale = new(.79f, .85f, .81f);
    private static readonly Color Danger = new(1f, .51f, .42f);
    private static readonly Color Panel = new(.045f, .08f, .055f, .94f);
    private YardPrototype rover;
    private Font font;
    private GameObject screen;
    private Text shift, timer, quota, load, skill, prompt, warning, rush;
    private Image meter;
    private readonly Image[] slots = new Image[3];
    private float nextPrompt;
    private bool canGrab;

    internal void Build(YardPrototype player)
    {
        rover = player;
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        screen = new GameObject("DINK Shift HUD", typeof(Canvas), typeof(CanvasScaler));
        screen.transform.SetParent(transform, false);
        screen.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        screen.GetComponent<Canvas>().sortingOrder = 5;
        var scaler = screen.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(960, 540);
        scaler.matchWidthOrHeight = .5f;

        var readouts = Bar(screen.transform, "Shift Readouts", Panel, new(0f, 1f), new(144f, -55f), new(248f, 68f));
        Bar(readouts.transform, "Timer Accent", Lime, new(0f, .5f), new(2f, 0f), new(4f, 68f));
        shift = Label(readouts.transform, "Shift Number", "", 11, Pale, new(-53f, 20f), new(112f, 21f));
        timer = Label(readouts.transform, "Shift Clock", "", 29, Lime, new(-53f, -8f), new(112f, 36f));
        Bar(readouts.transform, "Readout Divider", new(.33f, .4f, .34f), new(.5f, .5f), new(-4f, 0), new(1, 44));
        Label(readouts.transform, "Quota Caption", "SATIŞ KOTASI", 11, Pale, new(65f, 20f), new(112f, 21f));
        quota = Label(readouts.transform, "Quota Value", "", 24, Lime, new(65f, -2f), new(112f, 30f));
        var track = Bar(readouts.transform, "Quota Track", new(.20f, .26f, .21f), new(.5f,.5f), new(65f, -23f), new(94f, 5f));
        meter = Bar(track.transform, "Quota Fill", Mint, new(0f,.5f), Vector2.zero, new(0f, 5f));
        meter.rectTransform.pivot = new Vector2(0f, .5f);

        var cargo = Bar(screen.transform, "Magnet Cargo", Panel, new(0f, 0f), new(101f, 58f), new(162f, 70f));
        Label(cargo.transform, "Cargo Caption", "MIKNATIS YÜKÜ", 11, Pale, new(0f, 22f), new(154f, 18f));
        for (int i = 0; i < slots.Length; i++)
        {
            slots[i] = Bar(cargo.transform, "Cargo Slot", Mint, new(.5f,.5f), new((i - 1) * 27f, 3f), new(22f, 11f));
            slots[i].rectTransform.localRotation = Quaternion.Euler(0f, 0f, 13f);
        }
        load = Label(cargo.transform, "Cargo Value", "", 12, Pale, new(0f, -19f), new(154f, 21f));

        var ability = Bar(screen.transform, "Load Stabilizer", Panel, new(1f, 0f), new(-112f, 58f), new(184f, 70f));
        Bar(ability.transform, "Ability Accent", Mint, new(1f, .5f), new(-2f, 0f), new(4f, 70f));
        Label(ability.transform, "Ability Caption", "YÜK SABİTLEYİCİ", 11, Pale, new(0, 15), new(170, 22));
        skill = Label(ability.transform, "Ability State", "", 15, Mint, new(0, -10), new(172, 26));

        prompt = Banner("Context Prompt", Panel, Mint, new(.5f,.18f), 0f);
        warning = Banner("Inspection Alert", new(.20f, .10f, .08f, .96f), Danger, new(.5f,.77f), 0f);
        rush = Banner("Rush Salvage Notice", Panel, Lime, new(.5f,1f), -117f);
    }

    private void LateUpdate()
    {
        if (screen == null)
            return;

        bool visible = !DinkMenus.IsPaused && !DinkMenus.IsResultOpen &&
            !rover.HasWon && !rover.HasLost && !rover.IsGarageOpen;
        if (screen.activeSelf != visible)
            screen.SetActive(visible);
        if (!visible)
            return;

        int seconds = Mathf.CeilToInt(rover.SecondsRemaining);
        shift.text = $"VARDİYA {rover.ShiftDifficulty:00} / 03";
        timer.text = $"{seconds / 60:00}:{seconds % 60:00}";
        timer.color = seconds <= 15 || rover.ShowsInspectionPenalty ? Danger : Lime;
        quota.text = $"{rover.SoldValue} / {rover.quota}";
        meter.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,
            94f * Mathf.Clamp01((float)rover.SoldValue / rover.quota));
        load.text = $"{rover.CargoCount} / 3 parça · {rover.CargoValue} kredi";
        for (int i = 0; i < slots.Length; i++)
            slots[i].color = i < rover.CargoCount ? Mint : new Color(.21f, .29f, .25f);

        var stabilizer = rover.HudStabilizer;
        skill.text = stabilizer.SecondsLeft > 0f ? $"Etkin · {stabilizer.SecondsLeft:0.0} sn" :
            stabilizer.HasCharge ? (rover.CargoCount > 0 ? "Shift  ·  Hazır" : "Hazır · Yük gerekiyor") : "Şarj yok";

        if (Time.unscaledTime >= nextPrompt)
        {
            nextPrompt = Time.unscaledTime + .18f;
            canGrab = rover.CanGrabNearbyScrap();
        }

        string context = rover.RecentSale > 0 ? $"Satış tamamlandı · +{rover.RecentSale} coin" :
            rover.CargoBlocked ? "Yük sıkıştı · Q  Son parçayı bırak" :
            stabilizer.GetHudText().StartsWith("F:") ? "F  Yük Sabitleyici al" :
            canGrab ? "E  Hurdayı al" : "";
        Show(prompt, context);
        Show(warning, rover.ShowsInspectionPenalty ? "Denetçi uyarısı   −5 sn" : "");
        Show(rush, rover.RushNotice);
    }

    private Text Banner(string name, Color background, Color foreground, Vector2 anchor, float y)
    {
        var bar = Bar(screen.transform, name, background, anchor, new(0f, y), new(310f, 35f));
        Bar(bar.transform, name + " Accent", foreground, new(0f,.5f), new(1.5f, 0f), new(3f, 35f));
        return Label(bar.transform, name + " Text", "", 14, foreground, Vector2.zero, new(297f, 33f));
    }

    private static void Show(Text label, string value)
    {
        label.text = value;
        label.transform.parent.gameObject.SetActive(!string.IsNullOrEmpty(value));
    }

    private Text Label(Transform parent, string name, string value, int size, Color color, Vector2 position, Vector2 bounds)
    {
        var label = new GameObject(name, typeof(RectTransform), typeof(Text)).GetComponent<Text>();
        label.transform.SetParent(parent, false);
        label.font = font;
        label.fontStyle = FontStyle.Bold;
        label.fontSize = size;
        label.alignment = TextAnchor.MiddleCenter;
        label.color = color;
        label.text = value;
        label.raycastTarget = false;
        Place(label.rectTransform, new(.5f,.5f), position, bounds);
        return label;
    }

    private static Image Bar(Transform parent, string name, Color color, Vector2 anchor, Vector2 position, Vector2 bounds)
    {
        var image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        image.transform.SetParent(parent, false);
        image.color = color;
        image.raycastTarget = false;
        Place(image.rectTransform, anchor, position, bounds);
        return image;
    }

    private static void Place(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 bounds)
    {
        rect.anchorMin = rect.anchorMax = anchor;
        rect.anchoredPosition = position;
        rect.sizeDelta = bounds;
    }
}

