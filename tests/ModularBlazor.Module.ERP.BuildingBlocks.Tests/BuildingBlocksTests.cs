using System.Text.Json;

namespace ModularBlazor.Module.ERP.BuildingBlocks.Tests;

public sealed class MoneyTests
{
    private static Money Egp(decimal amount) => new(amount, "EGP");

    [Fact]
    public void Amounts_of_one_currency_add_up_exactly()
    {
        (Egp(0.1m) + Egp(0.2m)).ShouldBe(Egp(0.3m));
        (Egp(5) - Egp(7)).ShouldBe(Egp(-2));
        (-Egp(3)).ShouldBe(Egp(-3));
        (Egp(2) > Egp(1)).ShouldBeTrue();
    }

    [Fact]
    public void Two_currencies_do_not_combine()
    {
        Should.Throw<InvalidOperationException>(() => Egp(1) + new Money(1, "USD"));
        Should.Throw<InvalidOperationException>(() => Egp(1) < new Money(2, "USD"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("egp")]
    [InlineData("EG")]
    [InlineData("E1P")]
    public void A_currency_is_three_capital_letters(string currency) => Should.Throw<ArgumentException>(() => new Money(1, currency));

    [Theory]
    [InlineData("EGP", 2.345, 2.35)]
    [InlineData("EGP", -2.345, -2.35)]
    [InlineData("KWD", 2.3455, 2.346)]
    [InlineData("JPY", 2.5, 3)]
    public void Rounds_half_away_from_zero_to_the_currency(string currency, decimal value, decimal expected) =>
        new Money(value, currency).Round().Amount.ShouldBe(expected);

    [Fact]
    public void Converts_and_rounds_to_the_target_currency()
    {
        new Money(10, "USD").Convert(48.123456m, "EGP").ShouldBe(Egp(481.23m));
        Should.Throw<ArgumentOutOfRangeException>(() => Egp(1).Convert(0, "USD"));
    }

    [Theory]
    [InlineData(100, new[] { 1.0, 1.0, 1.0 }, new[] { 33.34, 33.33, 33.33 })]
    [InlineData(-100, new[] { 1.0, 1.0, 1.0 }, new[] { -33.34, -33.33, -33.33 })]
    [InlineData(0.05, new[] { 3.0, 7.0 }, new[] { 0.02, 0.03 })]
    [InlineData(10, new[] { 0.0, 1.0 }, new[] { 0.0, 10.0 })]
    public void Allocates_without_losing_a_piastre(double total, double[] weights, double[] expected)
    {
        var parts = Egp((decimal)total).Allocate([.. weights.Select(w => (decimal)w)]);
        parts.Select(p => p.Amount).ShouldBe(expected.Select(e => (decimal)e));
        parts.Sum(p => p.Amount).ShouldBe((decimal)total);
    }

    [Fact]
    public void Allocation_needs_a_weight_above_zero()
    {
        Should.Throw<ArgumentException>(() => Egp(1).Allocate([]));
        Should.Throw<ArgumentException>(() => Egp(1).Allocate([0m, 0m]));
        Should.Throw<ArgumentException>(() => Egp(1).Allocate([2m, -1m]));
    }

    [Fact]
    public void Prints_with_the_currency_s_decimals() => new Money(5, "KWD").ToString().ShouldBe("5.000 KWD");

    [Fact]
    public void Quantities_keep_their_unit()
    {
        (new Quantity(2, "kg") + new Quantity(0.5m, "kg")).ShouldBe(new Quantity(2.5m, "kg"));
        (new Quantity(3, "pcs") * Egp(1.25m)).ShouldBe(Egp(3.75m));
        Should.Throw<InvalidOperationException>(() => new Quantity(1, "kg") + new Quantity(1, "g"));
        Should.Throw<ArgumentException>(() => new Quantity(1, " "));
    }

    [Fact]
    public void Money_survives_json()
    {
        var json = JsonSerializer.Serialize(Egp(12.5m), JsonSerializerOptions.Web);
        JsonSerializer.Deserialize<Money>(json, JsonSerializerOptions.Web).ShouldBe(Egp(12.5m));
    }
}

public sealed class DocumentNumberTests
{
    private static readonly DateOnly Date = new(2026, 3, 9);

    [Theory]
    [InlineData("INV-{yyyy}-{n:6}", "INV-2026-000042")]
    [InlineData("JV/{yy}{mm}/{n}", "JV/2603/42")]
    [InlineData("{n:1}", "42")]
    public void Formats_a_number(string pattern, string expected) => new DocumentNumberFormat(pattern).Format(42, Date).ShouldBe(expected);

    [Theory]
    [InlineData("INV-{yyyy}")]
    [InlineData("{n}-{n}")]
    [InlineData("{n}-{month}")]
    [InlineData("{n")]
    public void Refuses_a_pattern_it_cannot_fill(string pattern) => Should.Throw<ArgumentException>(() => new DocumentNumberFormat(pattern));

    [Fact]
    public void Numbers_start_at_one() => Should.Throw<ArgumentOutOfRangeException>(() => new DocumentNumberFormat("{n}").Format(0, Date));
}

public sealed class PostingTests
{
    [Fact]
    public void A_request_survives_json()
    {
        var request = new PostingRequested(new("erp-inventory", "goods-received", "17", 2), "HQ", new(2026, 3, 9), "EGP", 1m,
            [new("stock", 1500.25m, "WH1")]);

        var back = JsonSerializer.Deserialize<PostingRequested>(JsonSerializer.Serialize(request, JsonSerializerOptions.Web), JsonSerializerOptions.Web)!;

        back.Document.ShouldBe(request.Document);
        back.Date.ShouldBe(request.Date);
        back.Lines.ShouldBe(request.Lines);
    }

    /// <summary>Finance reads these names with its own copy of the records, so they are the contract.</summary>
    [Fact]
    public void The_json_names_are_the_ones_Finance_reads()
    {
        var request = new PostingRequested(new("erp-inventory", "goods-received", "17", 2), "HQ", new(2026, 3, 9), "EGP", 1m,
            [new("stock", 5m)]);

        var json = JsonSerializer.Serialize(request, JsonSerializerOptions.Web);

        json.ShouldStartWith("""{"document":{"sourceModule":"erp-inventory","documentType":"goods-received","documentId":"17","version":2},"companyCode":"HQ","date":"2026-03-09","currency":"EGP",""");
        json.ShouldContain("""{"role":"stock","amount":5,""");
        JsonSerializer.Serialize(new EntryPosted(request.Document, "HQ", "JV-1", request.Date), JsonSerializerOptions.Web).ShouldContain("\"companyCode\":\"HQ\"");
    }

    [Fact]
    public void Event_types_name_the_sender()
    {
        PostingEvents.Requested("erp-payroll").ShouldBe("erp-payroll.posting-requested.v1");
        PostingEvents.Subject("payroll-run", "8").ShouldBe("payroll-run:8");
    }
}
