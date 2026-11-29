namespace Modules.Common.Domain;

/// <summary>
/// An entity whose creation and last-modification times are tracked automatically.
/// </summary>
/// <remarks><c>AuditableInterceptor</c> sets both; handlers never do.</remarks>
public interface IAuditableEntity
{
    /// <summary>Gets or sets the UTC time the row was inserted.</summary>
    DateTime CreatedAtUtc { get; set; }

    /// <summary>Gets or sets the UTC time the row was last updated, or null if never.</summary>
    DateTime? UpdatedAtUtc { get; set; }
}
