namespace TalentFlow.Infrastructure;

public sealed class AppOptions
{
    /// <summary>Bazowy URL SPA — do budowania linków w e-mailach (reset / potwierdzenie).</summary>
    public string FrontendBaseUrl { get; set; } = "http://localhost:3000";
}
