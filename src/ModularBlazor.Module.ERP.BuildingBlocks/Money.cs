namespace ModularBlazor.Module.ERP.BuildingBlocks;

/// <summary>
/// An amount in one currency. Adding or comparing two currencies throws: convert first, at a stated rate. Nothing is
/// rounded unless asked (<see cref="Round()"/>, <see cref="Convert"/>, <see cref="Allocate(IReadOnlyList{decimal})"/>).
/// </summary>
public sealed record Money : IComparable<Money>
{
    public Money(decimal amount, string currency)
    {
        if (currency is not { Length: 3 } || !currency.All(char.IsAsciiLetterUpper))
            throw new ArgumentException($"'{currency}' is not a currency code: three capital letters, e.g. EGP.", nameof(currency));
        Amount = amount;
        Currency = currency;
    }

    public decimal Amount { get; }

    /// <summary>ISO 4217 code.</summary>
    public string Currency { get; }

    public static Money Zero(string currency) => new(0m, currency);

    public static Money operator +(Money a, Money b) => new(a.Amount + b.Amount, a.Same(b));
    public static Money operator -(Money a, Money b) => new(a.Amount - b.Amount, a.Same(b));
    public static Money operator -(Money a) => new(-a.Amount, a.Currency);
    public static Money operator *(Money a, decimal factor) => new(a.Amount * factor, a.Currency);
    public static bool operator <(Money a, Money b) => a.CompareTo(b) < 0;
    public static bool operator >(Money a, Money b) => a.CompareTo(b) > 0;
    public static bool operator <=(Money a, Money b) => a.CompareTo(b) <= 0;
    public static bool operator >=(Money a, Money b) => a.CompareTo(b) >= 0;

    public int CompareTo(Money? other)
    {
        if (other is null) return 1;
        Same(other);
        return Amount.CompareTo(other.Amount);
    }

    /// <summary>Rounded to the currency's decimals.</summary>
    public Money Round() => Round(Amounts.DecimalsOf(Currency));

    public Money Round(int decimals) => new(Amounts.Round(Amount, decimals), Currency);

    /// <summary>In another currency: the amount times <paramref name="rate"/>, rounded to that currency.</summary>
    public Money Convert(decimal rate, string currency)
    {
        if (rate <= 0) throw new ArgumentOutOfRangeException(nameof(rate), rate, "An exchange rate is positive.");
        return new Money(Amount * rate, currency).Round();
    }

    /// <summary>
    /// Splits the rounded amount in proportion to <paramref name="weights"/> so that the parts add up to it exactly:
    /// the units left over go to the parts that lost most to rounding (the earlier part when two lost the same).
    /// </summary>
    public IReadOnlyList<Money> Allocate(IReadOnlyList<decimal> weights) => Allocate(weights, Amounts.DecimalsOf(Currency));

    public IReadOnlyList<Money> Allocate(IReadOnlyList<decimal> weights, int decimals)
    {
        if (weights.Count == 0 || weights.Any(w => w < 0) || weights.Sum() == 0)
            throw new ArgumentException("Weights are zero or more, with at least one above zero.", nameof(weights));

        var unit = new decimal(1, 0, 0, false, checked((byte)decimals));
        var total = Amounts.Round(Math.Abs(Amount), decimals);
        var sum = weights.Sum();
        var exact = weights.Select(w => total * w / sum).ToArray();
        var parts = exact.Select(x => Math.Floor(x / unit) * unit).ToArray();
        var left = (int)((total - parts.Sum()) / unit);
        foreach (var i in Enumerable.Range(0, parts.Length).OrderByDescending(i => exact[i] - parts[i]).ThenBy(i => i).Take(left))
            parts[i] += unit;

        var sign = Amount < 0 ? -1 : 1;
        return [.. parts.Select(p => new Money(sign * p, Currency))];
    }

    public override string ToString() =>
        $"{Amount.ToString($"F{Amounts.DecimalsOf(Currency)}", System.Globalization.CultureInfo.InvariantCulture)} {Currency}";

    private string Same(Money other) => Currency == other.Currency
        ? Currency
        : throw new InvalidOperationException($"{Currency} and {other.Currency} cannot be combined: convert one first.");
}
