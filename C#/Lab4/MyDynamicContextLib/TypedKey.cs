namespace MyDynamicContextLib;

public sealed class TypedKey<T>
{
    public string Name { get; }

    internal TypedKey(string name)
    {
        Name = name;
    }

    public override string ToString() => $"TypedKey<{typeof(T).Name}>: {Name}";
}
