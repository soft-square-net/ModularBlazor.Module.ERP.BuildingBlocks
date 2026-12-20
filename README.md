# ModularBlazor.Module.ERP.BuildingBlocks

Types every ModularBlazor ERP module needs. A NuGet library, not a module, with no dependencies.

| Type | For |
| --- | --- |
| `Money`, `Quantity` | An amount with its currency, a quantity with its unit. Different ones cannot be combined |
| `Amounts` | Database precision, currency decimals, rounding (half away from zero) |
| `DocumentNumberKey`, `DocumentNumberFormat` | Gap-free numbers per company, document type and year |
| `PostingRequested`, `EntryPosted`, `PostingRejected`, `PostingEvents` | Asking Finance to book a document, and its answer |

```csharp
var net = new Money(100m, "EGP");
var tax = (net * 0.14m).Round();                       // 14.00 EGP
var parts = new Money(100m, "EGP").Allocate([1, 1, 1]); // 33.34, 33.33, 33.33

new DocumentNumberFormat("INV-{yyyy}-{n:6}").Format(42, new DateOnly(2026, 12, 14)); // INV-2026-000042
```

The counter row itself, and locking it, belong to the module's own database.

0.2.0 names the company by its code (`CompanyCode`) instead of a number, in the posting records and `DocumentNumberKey`.

## Building

```powershell
dotnet test
dotnet pack src/ModularBlazor.Module.ERP.BuildingBlocks -c Release -o artifacts
```

## Publishing

A tag publishes that version to the GitHub Packages feed, `https://nuget.pkg.github.com/soft-square-net/index.json`:

```powershell
git tag v0.2.0
git push origin v0.2.0
```

A manual run of the Build workflow publishes a preview (`0.2.0-ci.<run>`). A module restores it like the platform's
packages, with `<package pattern="ModularBlazor.Module.ERP.*" />` added to the feed's mapping in its `NuGet.Config`.
