using Microsoft.Extensions.DependencyInjection;
using StarportAlliance.StarCrewLauncher;
using StarportAlliance.StarCrewLauncher.Shared.Services;

namespace StarportAlliance.StarCrewLauncher.Markup;

internal static class Loc
{
    internal static string Get(string key) =>
        App.Services.GetRequiredService<AppStrings>().GetString(key);
}
