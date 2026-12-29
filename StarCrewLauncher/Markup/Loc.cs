using Microsoft.Extensions.DependencyInjection;
using StarCrewLauncher;
using StarCrewLauncher.Shared.Services;

namespace StarCrewLauncher.Markup;

internal static class Loc
{
    internal static string Get(string key) =>
        App.Services.GetRequiredService<AppStrings>().GetString(key);
}
