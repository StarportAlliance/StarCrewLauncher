using StarportAlliance.StarCrewLauncher.Models;

namespace StarportAlliance.StarCrewLauncher.Services;

internal interface INavigationService
{
    void NavigateTo(NavigationTarget target);
}
