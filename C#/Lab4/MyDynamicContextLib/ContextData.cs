using System.Collections.Generic;

namespace MyDynamicContextLib;

public sealed class ContextData
{
    private readonly Dictionary<string, object?> _values = new();

    public void Set(string key, object value)
    {
        _values[key] = value;
    }

    public bool TryGet<T>(TypedKey<T> key, out T value)
    {
        if (_values.TryGetValue(key.Name, out var raw) && raw is T typed)
        {
            value = typed;
            return true;
        }

        value = default!;
        return false;
    }
}
