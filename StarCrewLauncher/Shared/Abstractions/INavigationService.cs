using StarCrewLauncher.Shared.Models;

namespace StarCrewLauncher.Shared.Abstractions;

internal interface INavigationService
{
    void NavigateTo(NavigationTarget target);
}
