namespace NTScreenManager.Core.Profiles;

/// <summary>
/// Última disposición con todos los monitores activos, una por combinación de monitores conectados.
/// Las usadas más recientemente van al final.
/// </summary>
public sealed class LayoutCollection
{
    private readonly List<IReadOnlyList<ProfileMonitor>> _items = [];

    public LayoutCollection()
    {
    }

    internal LayoutCollection(IEnumerable<IReadOnlyList<ProfileMonitor>> layouts) => _items.AddRange(layouts);

    public IReadOnlyList<IReadOnlyList<ProfileMonitor>> Items => _items;

    /// <summary>Disposición de exactamente esos monitores, si se conoce.</summary>
    public IReadOnlyList<ProfileMonitor>? Find(IEnumerable<string> devicePaths)
    {
        var wanted = devicePaths.ToHashSet(StringComparer.OrdinalIgnoreCase);
        return _items.Find(layout => wanted.SetEquals(layout.Select(monitor => monitor.DevicePath)));
    }

    /// <returns><c>false</c> si ya estaba guardada igual.</returns>
    public bool Remember(IReadOnlyList<ProfileMonitor> layout)
    {
        var known = Find(layout.Select(monitor => monitor.DevicePath));
        if (known is not null)
        {
            if (known.ToHashSet().SetEquals(layout))
            {
                return false;
            }

            _items.Remove(known);
        }

        _items.Add(layout);
        return true;
    }
}
