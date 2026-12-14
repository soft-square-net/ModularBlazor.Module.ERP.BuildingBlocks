namespace ModularBlazor.Module.ERP.BuildingBlocks;

/// <summary>A quantity in one unit of measure. Units are never converted silently.</summary>
public sealed record Quantity
{
    public Quantity(decimal value, string unit)
    {
        if (string.IsNullOrWhiteSpace(unit)) throw new ArgumentException("A quantity has a unit.", nameof(unit));
        Value = value;
        Unit = unit;
    }

    public decimal Value { get; }

    /// <summary>The unit's code from master data, e.g. "pcs" or "kg".</summary>
    public string Unit { get; }

    public static Quantity Zero(string unit) => new(0m, unit);

    public static Quantity operator +(Quantity a, Quantity b) => new(a.Value + b.Value, a.Same(b));
    public static Quantity operator -(Quantity a, Quantity b) => new(a.Value - b.Value, a.Same(b));
    public static Quantity operator -(Quantity a) => new(-a.Value, a.Unit);

    /// <summary>Quantity times unit price, unrounded.</summary>
    public static Money operator *(Quantity quantity, Money unitPrice) => unitPrice * quantity.Value;

    private string Same(Quantity other) => Unit == other.Unit
        ? Unit
        : throw new InvalidOperationException($"{Unit} and {other.Unit} cannot be combined: convert one first.");
}
