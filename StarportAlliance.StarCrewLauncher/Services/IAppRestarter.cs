namespace StarportAlliance.StarCrewLauncher.Services;

internal interface IAppRestarter
{
    event EventHandler? RestartRequiredChanged;

    bool IsRestartRequired { get; }

    void MarkRestartRequired();

    void DismissRestartRequired();

    void Restart();
}
