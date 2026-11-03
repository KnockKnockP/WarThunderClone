namespace WarThunderClone
{
    internal interface IHealth
    {
        float MaxHealth { get; }
        float CurrentHealth { get; set; }
    }
}