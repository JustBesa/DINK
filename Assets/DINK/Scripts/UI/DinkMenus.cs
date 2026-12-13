using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[DefaultExecutionOrder(-200)]
public sealed class DinkMenus : MonoBehaviour
{
    public const string MainScene = "MainMenu";
    public const string YardScene = "YardPrototype";
    public static bool IsPaused { get; private set; }
    public static bool IsResultOpen { get; private set; }

    private static readonly Color Backdrop = new(0.04f, 0.07f, 0.10f, 0.96f);
    private static readonly Color Gold = new(1f, 0.73f, 0.29f);
    private static readonly Color Pale = new(0.78f, 0.84f, 0.89f);
    private InputAction pause;
    private GameObject canvasRoot;
    private EventSystem events;
    private Button primaryButton;
    private GameObject workshopRoot;
    private GameObject garageRoot;
    private Text garageHeading, garageBalance;
    private Button nextShiftButton;
    private readonly (Button button, Text level, string shortcut)[] garageRows = new (Button, Text, string)[2];
    private Button workshopButton;
    private Button workshopBackButton;
    private Text menuCoins;
    private static readonly Color WorkshopLime = new(.92f, .97f, .35f);
    private static readonly Color WorkshopMint = new(.46f, .98f, .84f);
    private Text coinBalance;
    [SerializeField] private GameObject workshopRover;
    private WorkshopRoverPreview roverPreview;
    private WorkshopProgress.Upgrade selectedUpgrade;
    private Text partName, partFocus, upgradeName, upgradeEffect, upgradeDescription, upgradeLevel;
    private readonly Image[] levelPips = new Image[WorkshopProgress.MaxLevel];
    private Button buyButton;
    private readonly (Button button, Text label, string title)[] upgradeRows = new (Button, Text, string)[3];
    private Font font;
    private Texture2D menuGradient;
    private YardPrototype yard;
    private bool mainMenu;
    private bool transitioning;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetOverlay()
    {
        IsPaused = false;
        IsResultOpen = false;
        Time.timeScale = 1f;
        AudioListener.pause = false;
    }

    private void Awake()
    {
        mainMenu = gameObject.scene.name == MainScene;
        if (!mainMenu)
            yard = FindFirstObjectByType<YardPrototype>();
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        events = FindFirstObjectByType<EventSystem>();
        if (events == null)
        {
            var eventObject = new GameObject("Menu Event System", typeof(EventSystem));
            eventObject.transform.SetParent(transform, false);
            events = eventObject.GetComponent<EventSystem>();
            eventObject.AddComponent<InputSystemUIInputModule>();
        }

        BuildMenu();
        if (!mainMenu)
        {
            pause = new InputAction("Pause", binding: "<Keyboard>/escape");
            BuildGarage();
        }
    }

    private void OnEnable() => pause?.Enable();
    private void OnDisable() => pause?.Disable();

    private void Start()
    {
        if (mainMenu)
            events.SetSelectedGameObject(primaryButton.gameObject);
    }

    private void OnDestroy()
    {
        pause?.Dispose();
        if (menuGradient != null)
            Destroy(menuGradient);
        if (!mainMenu && (IsPaused || IsResultOpen))
            ResetOverlay();
    }

    private void Update()
    {
        if (transitioning || IsResultOpen)
            return;

        if (yard != null && (yard.HasWon || yard.HasLost))
        {
            ShowResult(yard.HasWon);
            return;
        }

        if (pause?.WasPressedThisFrame() == true)
            SetPaused(!IsPaused);
    }

    private void LateUpdate()
    {
        if (garageRoot == null)
            return;

        bool show = yard != null && yard.IsGarageOpen && !IsPaused && !IsResultOpen && !transitioning;
        if (garageRoot.activeSelf != show)
        {
            garageRoot.SetActive(show);
            if (show)
                events.SetSelectedGameObject(nextShiftButton.gameObject);
        }

        if (show)
            RefreshGarage();
    }

    private void BuildGarage()
    {
        var panel = BuildPanel("Shift Garage Canvas", new Color(.035f, .055f, .04f, .86f),
            380f, out garageRoot, 710f);
        panel.GetComponent<Image>().color = new Color(.073f, .112f, .084f);
        panel.Find("Accent").GetComponent<Image>().color = WorkshopLime;

        garageHeading = WorkshopLabel(panel, "Garage Shift Number", "", 15, WorkshopMint, .06f, .80f, .60f, .92f);
        var title = WorkshopLabel(panel, "Garage Title", "Vardiya Garajı", 44, Color.white, .06f, .67f, .64f, .84f);
        title.fontStyle = FontStyle.BoldAndItalic;
        WorkshopLabel(panel, "Garage Balance Caption", "VARDİYA BAKİYESİ", 13, Pale, .73f, .82f, .94f, .91f);
        garageBalance = WorkshopLabel(panel, "Garage Balance", "", 24, WorkshopLime, .73f, .72f, .94f, .84f);

        BuildGarageCard(panel, GarageProgress.Upgrade.Brakes, "Fren", "Daha kısa durma mesafesi", "1", .06f);
        BuildGarageCard(panel, GarageProgress.Upgrade.Magnet, "Mıknatıs", "Daha uzaktan hurda çek", "2", .52f);

        nextShiftButton = MakeButton(panel, "Continue Shift", "", 0f, () =>
        {
            if (transitioning || !yard.IsGarageOpen)
                return;

            transitioning = true;
            yard.AdvanceToNextShift();
        }, true);
        Anchor(nextShiftButton.GetComponent<RectTransform>(), .52f, .07f, .94f, .20f);
        TintGarageAction(nextShiftButton);
        garageRoot.SetActive(false);
    }

    private void BuildGarageCard(Transform panel, GarageProgress.Upgrade upgrade, string title,
        string description, string shortcut, float left)
    {
        var card = CreateImage(title + " Card", panel, new Color(.105f, .17f, .124f));
        Anchor(card.rectTransform, left, .27f, left + .42f, .64f);
        var accent = CreateImage(title + " Accent", card.transform, WorkshopMint);
        Anchor(accent.rectTransform, 0f, .98f, 1f, 1f);

        WorkshopLabel(card.transform, title + " Title", title, 25, Color.white, .07f, .65f, .9f, .94f);
        WorkshopLabel(card.transform, title + " Description", description, 14, Pale, .07f, .44f, .94f, .67f);
        var level = WorkshopLabel(card.transform, upgrade + " Garage Level", "", 13, WorkshopMint,
            .07f, .29f, .94f, .47f);
        var button = MakeButton(card.transform, upgrade + " Garage Purchase", "", 0f, () =>
        {
            GarageProgress.TryBuy(upgrade);
            RefreshGarage();
        }, false);
        Anchor(button.GetComponent<RectTransform>(), .07f, .06f, .93f, .29f);
        button.GetComponentInChildren<Text>().fontSize = 14;
        garageRows[(int)upgrade] = (button, level, shortcut);
    }

    private void RefreshGarage()
    {
        garageHeading.text = $"VARDİYA {yard.ShiftDifficulty:00} TAMAMLANDI";
        garageBalance.text = $"{GarageProgress.Balance} kredi";
        nextShiftButton.GetComponentInChildren<Text>().text = $"N   Sonraki vardiya · {yard.ShiftDifficulty + 1:00}  →";
        foreach (GarageProgress.Upgrade upgrade in Enum.GetValues(typeof(GarageProgress.Upgrade)))
        {
            var (button, levelLabel, shortcut) = garageRows[(int)upgrade];
            int level = GarageProgress.Level(upgrade);
            int price = GarageProgress.Price(upgrade);
            bool maxed = level >= GarageProgress.MaxLevel;
            levelLabel.text = $"Seviye {level} / {GarageProgress.MaxLevel}";
            button.interactable = GarageProgress.CanBuy(upgrade);
            button.GetComponentInChildren<Text>().text = maxed ? "Tamamlandı" :
                button.interactable ? $"{shortcut}   Satın al · {price} kredi" : $"{price} kredi · Bakiye yetersiz";
        }
    }

    private static void TintGarageAction(Button button)
    {
        var colors = button.colors;
        colors.normalColor = colors.highlightedColor = colors.selectedColor = WorkshopLime;
        button.colors = colors;
    }


    private void ShowResult(bool won)
    {
        IsResultOpen = true;
        Time.timeScale = 0f;
        AudioListener.pause = true;
        canvasRoot.SetActive(false);
        var panel = BuildPanel(won ? "Victory Canvas" : "Defeat Canvas",
            new Color(0.025f, 0.045f, 0.06f, 0.87f), 246f, out _);
        Color titleColor = won ? Gold : new Color(1f, 0.56f, 0.43f);
        Label(panel, "Result Title", won ? "Kazandın!" : "Süre Doldu", 39, 62, titleColor);
        Label(panel, "Result Summary", won ? "Üç vardiyayı da tamamladın." :
            $"Vardiya {yard.ShiftDifficulty}   •   Kota {yard.SoldValue}/{yard.quota}",
            18, 9, Pale);
        Button action = won
            ? MakeButton(panel, "Victory Main Menu", "Ana Menüye Dön", -59, ReturnToMenu, true)
            : MakeButton(panel, "Retry Shift", "Tekrar Dene", -59, RetryShift, true);
        events.SetSelectedGameObject(action.gameObject);
    }

    private void RetryShift()
    {
        if (transitioning || !yard.HasLost)
            return;

        transitioning = true;
        ShiftLayout.ConfigureNextShift(yard.ShiftDifficulty, yard.ShiftSeed);
        ResetOverlay();
        SceneManager.LoadScene(YardScene);
    }

    private void SetPaused(bool paused)
    {
        IsPaused = paused;
        Time.timeScale = paused ? 0f : 1f;
        AudioListener.pause = paused;
        canvasRoot.SetActive(paused);
        events.SetSelectedGameObject(null);
        if (paused)
            events.SetSelectedGameObject(primaryButton.gameObject);
    }

    private void StartGame()
    {
        if (transitioning)
            return;
        transitioning = true;
        ResetOverlay();
        GarageProgress.ResetRun();
        ShiftLayout.ConfigureNextShift(1);
        SceneManager.LoadScene(YardScene);
    }

    private void ReturnToMenu()
    {
        if (transitioning)
            return;
        transitioning = true;
        ResetOverlay();
        SceneManager.LoadScene(MainScene);
    }

    private void BuildMenu()
    {
        if (!mainMenu)
        {
            var pausePanel = BuildPanel("Pause Canvas", new Color(.025f, .045f, .06f, .78f), 242f, out canvasRoot);
            Label(pausePanel, "Title", "DURAKLATILDI", 32, 66, Gold);
            Label(pausePanel, "Subtitle", "Vardiya beklemede.", 18, 15, Pale);
            primaryButton = MakeButton(pausePanel, "Resume", "Devam Et", -38, () => SetPaused(false), true);
            MakeButton(pausePanel, "Main Menu", "Ana Menüye Dön", -91, ReturnToMenu, false);
            canvasRoot.SetActive(false);
            return;
        }

        var panel = BuildPanel("Main Menu Canvas", Backdrop, 322f, out canvasRoot);
        Stretch((RectTransform)panel);
        panel.GetComponent<Image>().color = new Color(.062f, .092f, .068f);
        panel.Find("Accent").gameObject.SetActive(false);

        var background = new GameObject("Yard Backdrop", typeof(RectTransform), typeof(RawImage), typeof(AspectRatioFitter));
        background.transform.SetParent(panel, false);
        var raw = background.GetComponent<RawImage>();
        raw.texture = Resources.Load<Texture2D>("DINK/YardMenuBackdrop");
        raw.raycastTarget = false;
        if (raw.texture != null)
        {
            var aspect = background.GetComponent<AspectRatioFitter>();
            aspect.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            aspect.aspectRatio = (float)raw.texture.width / raw.texture.height;
        }
        else
        {
            background.SetActive(false);
        }

        var shade = new GameObject("Menu Gradient", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
        shade.transform.SetParent(panel, false);
        Stretch(shade.rectTransform);
        menuGradient = new Texture2D(64, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        for (int i = 0; i < menuGradient.width; i++)
        {
            float alpha = 1f - Mathf.SmoothStep(0f, .97f, Mathf.InverseLerp(.16f, .91f, i / 63f));
            menuGradient.SetPixel(i, 0, new Color(.063f, .082f, .061f, alpha));
        }
        menuGradient.Apply();
        shade.texture = menuGradient;
        shade.raycastTarget = false;

        var title = WorkshopLabel(panel, "Title", "DINK", 155, WorkshopLime, .08f, .43f, .64f, .79f);
        title.fontStyle = FontStyle.BoldAndItalic;
        primaryButton = MakeButton(panel, "Start Game", "Oyuna Başla", 0f, StartGame, true);
        Anchor(primaryButton.GetComponent<RectTransform>(), .09f, .32f, .26f, .405f);
        var startColors = primaryButton.colors;
        startColors.normalColor = startColors.highlightedColor = startColors.selectedColor = WorkshopLime;
        primaryButton.colors = startColors;
        workshopButton = MakeButton(panel, "Workshop", "Atölye", 0f, () => ShowWorkshop(true), false);
        Anchor(workshopButton.GetComponent<RectTransform>(), .275f, .32f, .4f, .405f);
        menuCoins = WorkshopLabel(panel, "Saved Coins", "", 15, Pale, .09f, .25f, .36f, .31f);
        BuildWorkshop();
    }


    private void BuildWorkshop()
    {
        var panel = BuildPanel("Workshop Canvas", Backdrop, 410f, out workshopRoot, 740f);
        Stretch((RectTransform)panel);
        panel.Find("Accent").gameObject.SetActive(false);
        panel.GetComponent<Image>().color = new Color(.068f, .106f, .079f);
        var columnColor = new Color(.63f, .76f, .62f, .075f);
        var rowColor = new Color(.67f, .78f, .65f, .19f);
        for (int column = 1; column < 30; column++)
        {
            float x = column / 30f;
            var line = CreateImage("Workshop Grid Column", panel, columnColor);
            Anchor(line.rectTransform, x, 0f, x, 1f);
            line.rectTransform.sizeDelta = new Vector2(1f, 0f);
            line.raycastTarget = false;
        }
        for (int row = 1; row < 16; row++)
        {
            float y = row / 16f;
            var line = CreateImage("Workshop Grid Row", panel, rowColor);
            Anchor(line.rectTransform, 0f, y, 1f, y);
            line.rectTransform.sizeDelta = new Vector2(0f, 1f);
            line.raycastTarget = false;
        }

        var title = WorkshopLabel(panel, "Workshop Title", "Atölye", 64, Pale, .03f, .81f, .37f, .96f);
        title.fontStyle = FontStyle.BoldAndItalic;
        WorkshopLabel(panel, "Balance Caption", "KALICI BAKİYE", 12, Pale, .86f, .89f, .99f, .94f);
        coinBalance = WorkshopLabel(panel, "Workshop Balance", "", 18, WorkshopLime, .86f, .85f, .99f, .9f);
        var balanceRule = CreateImage("Balance Rule", panel, WorkshopLime);
        Anchor(balanceRule.rectTransform, .85f, .84f, .97f, .843f);

        var display = new GameObject("Rover 3D Preview", typeof(RectTransform), typeof(RawImage));
        display.transform.SetParent(panel, false);
        Anchor(display.GetComponent<RectTransform>(), .42f, .20f, .97f, .79f);
        roverPreview = display.AddComponent<WorkshopRoverPreview>();
        if (workshopRover != null)
            roverPreview.Initialize(workshopRover);
        WorkshopLabel(panel, "Orbit Help", "Sürükle · Aracı döndür", 13, Pale, .43f, .16f, .71f, .22f);
        partFocus = WorkshopLabel(panel, "Focused Part", "", 14, WorkshopMint, .73f, .16f, .97f, .22f);
        partFocus.alignment = TextAnchor.MiddleRight;

        AddUpgrade(panel, WorkshopProgress.Upgrade.Speed, "Hız", .03f, .081f);
        AddUpgrade(panel, WorkshopProgress.Upgrade.Jump, "Zıplama", .089f, .168f);
        AddUpgrade(panel, WorkshopProgress.Upgrade.Quiet, "Sessiz sürüş", .176f, .28f);

        var detail = CreateImage("Part Details", panel, new Color(.043f, .073f, .047f, .97f));
        Anchor(detail.rectTransform, .03f, .22f, .395f, .655f);
        var rule = CreateImage("Part Accent", detail.transform, WorkshopLime);
        Anchor(rule.rectTransform, 0f, 0f, .006f, 1f);

        partName = WorkshopLabel(detail.transform, "Part Name", "", 13, Pale, .05f, .83f, .96f, .98f);
        upgradeName = WorkshopLabel(detail.transform, "Upgrade Name", "", 36, Color.white, .05f, .68f, .96f, .86f);
        upgradeEffect = WorkshopLabel(detail.transform, "Effect Value", "", 29, WorkshopMint, .05f, .51f, .96f, .69f);
        upgradeDescription = WorkshopLabel(detail.transform, "Effect Description", "", 16, Pale, .05f, .40f, .96f, .53f);
        upgradeLevel = WorkshopLabel(detail.transform, "Upgrade Level", "", 14, Pale, .05f, .28f, .96f, .40f);
        for (int i = 0; i < levelPips.Length; i++)
        {
            float start = .05f + .068f * i;
            levelPips[i] = CreateImage("Level Pip", detail.transform, WorkshopMint);
            Anchor(levelPips[i].rectTransform, start, .266f, start + .055f, .29f);
        }

        buyButton = MakeButton(detail.transform, "Buy Upgrade", "", 0f, BuyUpgrade, true);
        Anchor(buyButton.GetComponent<RectTransform>(), .05f, .065f, .49f, .216f);
        var buyColors = buyButton.colors;
        buyColors.normalColor = buyColors.selectedColor = buyColors.highlightedColor = WorkshopLime;
        buyButton.colors = buyColors;
        workshopBackButton = MakeButton(panel, "Back to Main Menu", "← Ana Menü", 0f,
            () => ShowWorkshop(false), false);
        Anchor(workshopBackButton.GetComponent<RectTransform>(), .03f, .055f, .165f, .13f);
        workshopRoot.SetActive(false);
        RefreshWorkshop();
    }

    private void AddUpgrade(Transform panel, WorkshopProgress.Upgrade upgrade, string title, float left, float right)
    {
        var button = MakeButton(panel, upgrade + " Upgrade", "", 0f, () =>
        {
            selectedUpgrade = upgrade;
            roverPreview.Focus(upgrade);
            RefreshWorkshop();
        }, false);
        Anchor(button.GetComponent<RectTransform>(), left, .68f, right, .745f);
        var label = button.GetComponentInChildren<Text>();
        label.fontSize = 14;
        upgradeRows[(int)upgrade] = (button, label, title);
    }

    private void BuyUpgrade()
    {
        if (WorkshopProgress.TryBuy(selectedUpgrade))
            RefreshWorkshop();
    }

    private void RefreshWorkshop()
    {
        int coins = WorkshopProgress.Coins;
        menuCoins.text = $"{coins} coin";
        coinBalance.text = $"{coins} coin";
        foreach (WorkshopProgress.Upgrade upgrade in Enum.GetValues(typeof(WorkshopProgress.Upgrade)))
        {
            var (button, label, title) = upgradeRows[(int)upgrade];
            bool selected = upgrade == selectedUpgrade;
            label.text = title;
            label.color = selected ? new Color(.075f, .10f, .08f) : Pale;
            var colors = button.colors;
            colors.normalColor = selected ? WorkshopLime : new Color(.15f, .22f, .16f);
            colors.selectedColor = colors.highlightedColor = selected ? WorkshopLime : new Color(.23f, .32f, .24f);
            button.colors = colors;
        }

        var (part, effect, description) = selectedUpgrade switch
        {
            WorkshopProgress.Upgrade.Speed => ("MOTOR", "+%8", "Azami sürüş hızı / seviye"),
            WorkshopProgress.Upgrade.Jump => ("SÜSPANSİYON", "+%10", "Kalkış hızı / seviye"),
            _ => ("YÜK BAĞLANTISI", "−%20", "Hurda sesi menzili / seviye")
        };
        partName.text = partFocus.text = part;
        upgradeName.text = upgradeRows[(int)selectedUpgrade].title;
        upgradeEffect.text = effect;
        upgradeDescription.text = description;
        int level = WorkshopProgress.Level(selectedUpgrade);
        upgradeLevel.text = $"Seviye {level} / {WorkshopProgress.MaxLevel}";
        for (int i = 0; i < levelPips.Length; i++)
            levelPips[i].color = i < level ? WorkshopMint : new Color(.23f, .32f, .34f);

        int price = WorkshopProgress.Price(selectedUpgrade);
        bool maxed = level >= WorkshopProgress.MaxLevel;
        buyButton.interactable = !maxed && coins >= price;
        buyButton.GetComponentInChildren<Text>().text = maxed ? "Tamamlandı" : $"Satın al · {price} coin";
    }

    private Text WorkshopLabel(Transform parent, string name, string value, int size, Color color,
        float left, float bottom, float right, float top)
    {
        var label = Label(parent, name, value, size, 0f, color);
        label.alignment = TextAnchor.MiddleLeft;
        label.resizeTextForBestFit = true;
        label.resizeTextMinSize = 8;
        label.resizeTextMaxSize = size;
        Anchor(label.rectTransform, left, bottom, right, top);
        return label;
    }

    private static void Anchor(RectTransform rect, float left, float bottom, float right, float top)
    {
        rect.anchorMin = new Vector2(left, bottom);
        rect.anchorMax = new Vector2(right, top);
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }


    private void ShowWorkshop(bool open)
    {
        events.SetSelectedGameObject(null);
        canvasRoot.SetActive(!open);
        workshopRoot.SetActive(open);
        RefreshWorkshop();
        events.SetSelectedGameObject((open ? workshopBackButton : workshopButton).gameObject);
    }

    private Transform BuildPanel(string canvasName, Color shadeColor, float height, out GameObject root, float width = 410f)
    {
        root = new GameObject(canvasName, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        root.transform.SetParent(transform, false);
        var canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 50;
        var scale = root.GetComponent<CanvasScaler>();
        scale.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scale.referenceResolution = new Vector2(960, 540);
        scale.matchWidthOrHeight = 0.5f;

        var shade = CreateImage("Backdrop", root.transform, shadeColor);
        Stretch(shade.rectTransform);
        var plate = CreateImage("Menu Panel", shade.transform, new Color(0.085f, 0.135f, 0.17f));
        Center(plate.rectTransform, width, height, 0);
        var accent = CreateImage("Accent", plate.transform, Gold);
        Center(accent.rectTransform, width, 4, height * 0.5f - 2f);
        return plate.transform;
    }

    private Button MakeButton(Transform parent, string name, string title, float y, Action action, bool primary)
    {
        var background = CreateImage(name, parent, Color.white);
        Center(background.rectTransform, 300, 45, y);
        var button = background.gameObject.AddComponent<Button>();
        button.targetGraphic = background;
        var colors = button.colors;
        colors.normalColor = primary ? Gold : new Color(0.20f, 0.28f, 0.34f);
        colors.highlightedColor = primary ? new Color(1f, 0.82f, 0.49f) : new Color(0.29f, 0.39f, 0.46f);
        colors.selectedColor = colors.highlightedColor;
        colors.pressedColor = primary ? new Color(0.86f, 0.52f, 0.14f) : new Color(0.14f, 0.21f, 0.26f);
        button.colors = colors;
        var text = Label(background.transform, "Label", title, 20, 0,
            primary ? new Color(0.075f, 0.10f, 0.13f) : Color.white);
        Stretch(text.rectTransform);
        button.onClick.AddListener(() => action());
        return button;
    }

    private static Image CreateImage(string name, Transform parent, Color color)
    {
        var image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        image.transform.SetParent(parent, false);
        image.color = color;
        return image;
    }

    private Text Label(Transform parent, string name, string value, int size, float y, Color color)
    {
        var text = new GameObject(name, typeof(RectTransform), typeof(Text)).GetComponent<Text>();
        text.transform.SetParent(parent, false);
        text.font = font;
        text.text = value;
        text.fontSize = size;
        text.fontStyle = FontStyle.Bold;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = color;
        text.raycastTarget = false;
        Center(text.rectTransform, 390, 66, y);
        return text;
    }

    private static void Center(RectTransform rect, float width, float height, float y)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(width, height);
        rect.anchoredPosition = new Vector2(0f, y);
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }
}


