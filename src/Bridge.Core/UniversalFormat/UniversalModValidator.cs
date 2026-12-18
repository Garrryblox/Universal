namespace Bridge.Core.UniversalFormat;

public sealed class UniversalModValidator
{
    public IReadOnlyList<string> Validate(
        UniversalModPackage package)
    {
        var errors = new List<string>();

        if (string.IsNullOrWhiteSpace(package.ModId))
            errors.Add("Mod ID is required.");

        if (string.IsNullOrWhiteSpace(package.Name))
            errors.Add("Mod name is required.");

        if (string.IsNullOrWhiteSpace(package.Version))
            errors.Add("Mod version is required.");

        if (string.IsNullOrWhiteSpace(package.PackageFormatVersion))
            errors.Add("Package format version is required.");

        if (package.SupportedTargets.Count == 0)
            errors.Add("At least one target platform is required.");

        return errors;
    }
}
