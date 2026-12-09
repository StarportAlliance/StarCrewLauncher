namespace StarportAlliance.StarCrewLauncher.Shared.Settings;

internal enum StorageSizeUnit
{
    Decimal,
    Binary,
}

internal enum TransferDataUnit
{
    Bits,
    Bytes,
}

internal sealed class UnitSettings
{
    public const string StorageSizeUnitKey = "StorageSizeUnit";
    public const string TransferDataUnitKey = "TransferDataUnit";

    private readonly IDictionary<string, object> _store;

    public UnitSettings(IDictionary<string, object> store)
    {
        ArgumentNullException.ThrowIfNull(store);
        _store = store;
    }

    public StorageSizeUnit StorageUnit
    {
        get => Read(StorageSizeUnitKey, StorageSizeUnit.Decimal);
        set => Write(StorageSizeUnitKey, value);
    }

    public TransferDataUnit TransferUnit
    {
        get => Read(TransferDataUnitKey, TransferDataUnit.Bits);
        set => Write(TransferDataUnitKey, value);
    }

    private T Read<T>(string key, T fallback)
        where T : struct, Enum
    {
        if (
            _store.TryGetValue(key, out object? raw)
            && raw is string text
            && Enum.TryParse(text, ignoreCase: true, out T parsed)
            && Enum.IsDefined(parsed)
        )
        {
            return parsed;
        }

        return fallback;
    }

    private void Write<T>(string key, T value)
        where T : struct, Enum
    {
        if (!Enum.IsDefined(value))
        {
            throw new ArgumentOutOfRangeException(nameof(value), value, "未知的单位设置。");
        }

        _store[key] = value.ToString();
    }
}
