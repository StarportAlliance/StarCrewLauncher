using Microsoft.UI.Composition.SystemBackdrops;
using StarportAlliance.StarCrewLauncher.Shared.Abstractions;

namespace StarportAlliance.StarCrewLauncher.Platform;

internal sealed class BackdropSupport : IBackdropSupport
{
    public bool IsMicaSupported => MicaController.IsSupported();
}
