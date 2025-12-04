using System;
using System.Collections.Generic;

namespace MyDynamicContextLib;

public static class KeyRegistry
{
    private static readonly Dictionary<string, Type> _keys = new();

    public static TypedKey<T> Register<T>(string name)
    {
        if (_keys.TryGetValue(name, out var existingType))
        {
            if (existingType != typeof(T))
                throw new InvalidOperationException(
                    $"Key '{name}' already registered with type {existingType.Name}, not {typeof(T).Name}");

            return new TypedKey<T>(name);
        }

        _keys[name] = typeof(T);
        return new TypedKey<T>(name);
    }
}
