namespace Modules.Projects.Infrastructure.Database;

/// <summary>
/// Database names owned by the Projects module.
/// </summary>
public static class DbConsts
{
    /// <summary>The Postgres schema every table in this module lives in (ADR-0007).</summary>
    public const string Schema = "projects";

    /// <summary>The module's own migration history table, so modules' histories don't mix.</summary>
    public const string MigrationHistoryTable = "migration_history";
}
