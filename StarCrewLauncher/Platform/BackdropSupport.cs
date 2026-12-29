using Microsoft.UI.Composition.SystemBackdrops;
using StarCrewLauncher.Shared.Abstractions;

namespace StarCrewLauncher.Platform;

internal sealed class BackdropSupport : IBackdropSupport
{
    public bool IsMicaSupported => MicaController.IsSupported();
}
