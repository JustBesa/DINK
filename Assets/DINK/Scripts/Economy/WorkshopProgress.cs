using System;
using UnityEngine;

public static class WorkshopProgress
{
    public enum Upgrade { Speed, Jump, Quiet }

    private const string SaveKey = "DINK.Workshop.v1";
    public const int MaxLevel = 3;

    [Serializable]
    private sealed class Progress
    {
        public int coins;
        public int speed;
        public int jump;
        public int quiet;
    }

    private static Progress progress;
    private static Progress Current => progress ??= Load();

    public static int Coins => Current.coins;
    public static float SpeedMultiplier => 1f + Current.speed * .08f;
    public static float JumpMultiplier => 1f + Current.jump * .10f;
    public static float NoiseRangeMultiplier => 1f - Current.quiet * .20f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetCache() => progress = null;

    private static Progress Load()
    {
        string saved = PlayerPrefs.GetString(SaveKey);
        if (string.IsNullOrEmpty(saved))
            return new Progress();

        Progress data;
        try
        {
            data = JsonUtility.FromJson<Progress>(saved);
        }
        catch (ArgumentException)
        {
            return new Progress();
        }

        data ??= new Progress();
        data.coins = Mathf.Max(0, data.coins);
        data.speed = Mathf.Clamp(data.speed, 0, MaxLevel);
        data.jump = Mathf.Clamp(data.jump, 0, MaxLevel);
        data.quiet = Mathf.Clamp(data.quiet, 0, MaxLevel);
        return data;
    }

    public static int Level(Upgrade upgrade) => upgrade switch
    {
        Upgrade.Speed => Current.speed,
        Upgrade.Jump => Current.jump,
        Upgrade.Quiet => Current.quiet,
        _ => throw new ArgumentOutOfRangeException(nameof(upgrade))
    };

    public static int Price(Upgrade upgrade) => 25 + 20 * Level(upgrade);

    public static void CreditSale(int value)
    {
        if (value <= 0)
            return;

        Current.coins = (int)Math.Min(int.MaxValue, (long)Current.coins + value);
        Save();
    }

    public static bool TryBuy(Upgrade upgrade)
    {
        if (Level(upgrade) >= MaxLevel || Coins < Price(upgrade))
            return false;

        Current.coins -= Price(upgrade);
        switch (upgrade)
        {
            case Upgrade.Speed: Current.speed++; break;
            case Upgrade.Jump: Current.jump++; break;
            case Upgrade.Quiet: Current.quiet++; break;
        }
        Save();
        return true;
    }

    private static void Save()
    {
        PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(Current));
        PlayerPrefs.Save();
    }
}

