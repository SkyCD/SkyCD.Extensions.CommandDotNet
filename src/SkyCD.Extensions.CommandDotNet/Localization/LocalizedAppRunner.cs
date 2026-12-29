using System;
using CommandDotNet;

namespace SkyCD.Extensions.CommandDotNet.Localization;

/// <summary>Connects a translation lookup to CommandDotNet's command text and framework resources.</summary>
public static class LocalizedAppRunner
{
    /// <summary>
    /// Creates a runner that looks up attribute text by its declared key and framework text by resource member name.
    /// A lookup can return null to use CommandDotNet's default text.
    /// </summary>
    public static AppRunner Create(
        Type rootCommandType,
        Func<string, string?> localize,
        Func<string, string?>? localizeFramework = null,
        AppSettings? settings = null)
    {
        ArgumentNullException.ThrowIfNull(rootCommandType);
        ArgumentNullException.ThrowIfNull(localize);

        settings ??= new AppSettings();
        settings.Localization.Localize = localize;
        settings.Localization.UseMemberNamesAsKeys = true;
        return new AppRunner(rootCommandType, settings,
            new ResourcesProxy(localizeFramework ?? localize, memberNameAsKey: true));
    }
}
