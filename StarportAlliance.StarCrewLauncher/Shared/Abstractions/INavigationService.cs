using StarportAlliance.StarCrewLauncher.Shared.Models;

namespace StarportAlliance.StarCrewLauncher.Shared.Abstractions;

internal interface INavigationService
{
    void NavigateTo(NavigationTarget target);
}
