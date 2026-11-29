namespace StarportAlliance.StarCrewLauncher.Services;

internal interface IAppRestarter
{
    event EventHandler? RestartRequiredChanged;

    bool IsRestartRequired { get; }

    void RefreshRestartRequired();

    void Restart();
}
