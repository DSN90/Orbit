namespace DeskHider;

internal static class AppBrand
{
    public const string Name = "Orbit";
    public const string DisplayName = "Orbit · 星环";

    private static readonly Lazy<Icon> IconResource = new(() =>
    {
        using Stream stream = typeof(AppBrand).Assembly.GetManifestResourceStream("Orbit.AppIcon")
            ?? throw new InvalidOperationException("The application icon is missing.");
        using var source = new Icon(stream);
        return (Icon)source.Clone();
    });
    private static readonly Lazy<Bitmap> LogoResource = new(() =>
    {
        using Stream stream = typeof(AppBrand).Assembly.GetManifestResourceStream("Orbit.Logo")
            ?? throw new InvalidOperationException("The application logo is missing.");
        using var source = new Bitmap(stream);
        return new Bitmap(source);
    });

    public static Icon Icon => IconResource.Value;
    public static Bitmap Logo => LogoResource.Value;
}
