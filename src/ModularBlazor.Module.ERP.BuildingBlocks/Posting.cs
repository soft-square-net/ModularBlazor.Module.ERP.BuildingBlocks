namespace ModularBlazor.Module.ERP.BuildingBlocks;

/// <summary>
/// The events between a module with something to book and Finance. A module sends facts, never accounts or debits and
/// credits: Finance's posting rules turn (document type, role) into both.
/// <para>Rules: publish in the same save as the document; Finance keeps one entry per (source module, document,
/// version), because events can be delivered again; a handler ignores a version older than one it has seen; a refusal
/// is <see cref="PostingRejected"/>, not an exception. A published shape never changes: add a v2 beside it.</para>
/// </summary>
public static class PostingEvents
{
    /// <summary>What Finance subscribes to.</summary>
    public const string AnyRequest = "erp-*.posting-requested.v1";

    /// <summary>Published by Finance.</summary>
    public const string EntryPosted = "erp-finance.entry-posted.v1";

    /// <summary>Published by Finance.</summary>
    public const string PostingRejected = "erp-finance.posting-rejected.v1";

    /// <summary>The request of a module, e.g. <c>erp-inventory.posting-requested.v1</c>.</summary>
    public static string Requested(string sourceModule) => $"{sourceModule}.posting-requested.v1";

    /// <summary>What a posting event is about.</summary>
    public static string Subject(string documentType, string documentId) => $"{documentType}:{documentId}";
}

/// <summary>Which document, in which version: what makes a request unique and ties the answer to it.</summary>
/// <param name="SourceModule">The module's id, e.g. "erp-inventory".</param>
/// <param name="DocumentType">The kind of document, e.g. "goods-received"; Finance's rules are keyed by it.</param>
/// <param name="DocumentId">The document's id in its module.</param>
/// <param name="Version">Grows with every change of the document.</param>
public sealed record DocumentRef(string SourceModule, string DocumentType, string DocumentId, int Version);

/// <param name="Role">What the amount is, e.g. "stock", "goods-received", "salary-expense". Not an account code.</param>
/// <param name="Amount">In the request's currency; negative takes back.</param>
/// <param name="CostCentre">The cost centre's code, when the amount belongs to one.</param>
public sealed record PostingLine(string Role, decimal Amount, string? CostCentre = null);

/// <param name="Document">The document to book.</param>
/// <param name="CompanyCode">The code of the company whose ledger, as Master data has it.</param>
/// <param name="Date">The accounting date.</param>
/// <param name="Currency">ISO 4217 code of the amounts.</param>
/// <param name="ExchangeRate">To the company's currency; 1 when they are the same. Finance takes only the company's currency for now.</param>
/// <param name="Lines">At least one.</param>
/// <param name="Description">Shown on the entry.</param>
public sealed record PostingRequested(
    DocumentRef Document,
    string CompanyCode,
    DateOnly Date,
    string Currency,
    decimal ExchangeRate,
    IReadOnlyList<PostingLine> Lines,
    string? Description = null);

/// <summary>Finance wrote the entry.</summary>
public sealed record EntryPosted(DocumentRef Document, string CompanyCode, string EntryNumber, DateOnly Date);

/// <summary>Finance refused: a closed period, a missing rule. The document shows it, with the reason.</summary>
/// <param name="Code">Stable, for code and translation, e.g. "period-closed".</param>
/// <param name="Reason">For people, in English.</param>
public sealed record PostingRejected(DocumentRef Document, string CompanyCode, string Code, string Reason);
