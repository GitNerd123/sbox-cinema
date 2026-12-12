using Sandbox;

namespace Cinema;

public sealed partial class Player
{
    /// <summary>The player's current money. Only the host should change it.</summary>
    [Sync(SyncFlags.FromHost)]
    public int Money { get; set; }

    /// <summary>Checks if a player can afford a certain amount of money.</summary>
    public bool CanAfford(int amount) => Money >= amount;

    public void AddMoney(int amount) => Money += amount;

    public void TakeMoney(int amount) => Money = System.Math.Max(0, Money - amount);

    public void SetMoney(int amount) => Money = amount;
}
