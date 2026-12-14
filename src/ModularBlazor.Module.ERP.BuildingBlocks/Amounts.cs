namespace ModularBlazor.Module.ERP.BuildingBlocks;

/// <summary>Precision and rounding, the same in every module.</summary>
public static class Amounts
{
    /// <summary>Database precision of every number below: <c>decimal(19, scale)</c>. Set it on every column.</summary>
    public const int Precision = 19;

    public const int MoneyScale = 4;
    public const int QuantityScale = 6;
    public const int CostScale = 6;
    public const int RateScale = 6;

    // ISO 4217 minor units where they are not 2.
    private static readonly HashSet<string> NoDecimals =
        ["BIF", "CLP", "DJF", "GNF", "ISK", "JPY", "KMF", "KRW", "PYG", "RWF", "UGX", "VND", "VUV", "XAF", "XOF", "XPF"];
    private static readonly HashSet<string> ThreeDecimals = ["BHD", "IQD", "JOD", "KWD", "LYD", "OMR", "TND"];

    /// <summary>The decimals of a currency (ISO 4217): EGP 2, KWD 3, JPY 0.</summary>
    public static int DecimalsOf(string currency) =>
        NoDecimals.Contains(currency) ? 0 : ThreeDecimals.Contains(currency) ? 3 : 2;

    /// <summary>Half away from zero, as accountants round: 2.345 is 2.35 and -2.345 is -2.35.</summary>
    public static decimal Round(decimal value, int decimals) => Math.Round(value, decimals, MidpointRounding.AwayFromZero);
}
