using UnityEngine;

public static class GarageProgress
{
    public enum Upgrade { Brakes, Magnet }

    public const int MaxLevel = 2;
    public static int Balance { get; private set; }
    public static int BrakeLevel { get; private set; }
    public static int MagnetLevel { get; private set; }
    public static float BrakeMultiplier => 1f + BrakeLevel * 0.35f;
    public static float MagnetRange => 3.2f + MagnetLevel * 0.75f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    public static void ResetRun()
    {
        Balance = 0;
        BrakeLevel = 0;
        MagnetLevel = 0;
    }

    public static void CreditSale(int value)
    {
        if (value > 0)
            Balance += value;
    }

    public static int Level(Upgrade upgrade) => upgrade == Upgrade.Brakes ? BrakeLevel : MagnetLevel;

    public static int Price(Upgrade upgrade) => upgrade == Upgrade.Brakes
        ? 18 + BrakeLevel * 14 : 22 + MagnetLevel * 16;

    public static bool CanBuy(Upgrade upgrade) =>
        Level(upgrade) < MaxLevel && Balance >= Price(upgrade);

    public static bool TryBuy(Upgrade upgrade)
    {
        if (!CanBuy(upgrade))
            return false;

        Balance -= Price(upgrade);
        if (upgrade == Upgrade.Brakes)
            BrakeLevel++;
        else
            MagnetLevel++;
        return true;
    }
}


