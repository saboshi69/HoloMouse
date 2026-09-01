namespace HoloMouse.Core;

public static class ProfileMatcher
{
    public static CursorProfile? Match(
        IEnumerable<CursorProfile> profiles,
        string executableName,
        string? fullPath)
    {
        if (string.IsNullOrWhiteSpace(executableName))
        {
            return null;
        }

        foreach (var profile in profiles)
        {
            if (!profile.Enabled)
            {
                continue;
            }

            if (profile.Targets.Any(rule => Matches(rule, executableName, fullPath)))
            {
                return profile;
            }
        }

        return null;
    }

    public static bool Matches(TargetRule rule, string executableName, string? fullPath)
    {
        if (!string.Equals(NormalizeExe(rule.ExecutableName), NormalizeExe(executableName),
                StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        if (string.IsNullOrWhiteSpace(rule.FullPath))
        {
            return true;
        }

        if (string.IsNullOrWhiteSpace(fullPath))
        {
            return false;
        }

        return string.Equals(NormalizePath(rule.FullPath), NormalizePath(fullPath),
            StringComparison.OrdinalIgnoreCase);
    }

    public static CursorProfile? FindOwner(AppConfiguration configuration, TargetRule target) =>
        configuration.Profiles.FirstOrDefault(profile => profile.Targets.Any(existing =>
            Matches(existing, target.ExecutableName, target.FullPath) ||
            Matches(target, existing.ExecutableName, existing.FullPath)));

    public static void AssignTarget(AppConfiguration configuration, Guid profileId, TargetRule target)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(target.ExecutableName);
        var destination = configuration.Profiles.Single(x => x.Id == profileId);

        foreach (var profile in configuration.Profiles)
        {
            profile.Targets.RemoveAll(existing =>
                Matches(existing, target.ExecutableName, target.FullPath) ||
                Matches(target, existing.ExecutableName, existing.FullPath));
        }

        destination.Targets.Add(target.Clone());
    }

    public static string NormalizeExe(string value)
    {
        var fileName = Path.GetFileName(value.Trim());
        return fileName.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)
            ? fileName
            : fileName + ".exe";
    }

    private static string NormalizePath(string value) =>
        Path.TrimEndingDirectorySeparator(Path.GetFullPath(value.Trim()));
}
