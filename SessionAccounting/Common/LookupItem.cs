namespace SessionAccounting.Common;

public sealed class LookupItem<T>
{
    public LookupItem(int id, string displayName, T value)
    {
        Id = id;
        DisplayName = displayName;
        Value = value;
    }

    public int Id { get; }

    public string DisplayName { get; }

    public T Value { get; }
}
