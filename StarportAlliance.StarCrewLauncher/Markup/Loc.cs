using Microsoft.Extensions.DependencyInjection;

namespace StarportAlliance.StarCrewLauncher.Markup;

internal static class Loc
{
    internal static string Get(string key) =>
        App.Services.GetRequiredService<IAppStrings>().GetString(key);
}
