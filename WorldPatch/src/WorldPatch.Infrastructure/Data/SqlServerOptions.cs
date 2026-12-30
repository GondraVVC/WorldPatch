namespace WorldPatch.Infrastructure.Data;

/// <summary>
/// Strongly typed options bound from configuration section "ConnectionStrings".
/// </summary>
public sealed class SqlServerOptions
{
    public const string SectionName = "ConnectionStrings";

    public string WorldPatch { get; set; } = string.Empty;
}
