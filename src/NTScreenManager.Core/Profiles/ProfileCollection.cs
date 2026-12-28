namespace NTScreenManager.Core.Profiles;

/// <summary>Perfiles en el orden del menú. Los nombres son únicos, sin distinguir mayúsculas.</summary>
public sealed class ProfileCollection
{
    private readonly List<DisplayProfile> _items = [];

    public ProfileCollection()
    {
    }

    /// <exception cref="ProfileException">Hay nombres o identificadores repetidos, o perfiles sin monitores.</exception>
    public ProfileCollection(IEnumerable<DisplayProfile> profiles)
    {
        foreach (var profile in profiles)
        {
            if (_items.Any(item => item.Id == profile.Id))
            {
                throw new ProfileException($"El identificador del perfil «{profile.Name}» está repetido.");
            }

            RequireMonitors(profile.Monitors);
            _items.Add(profile with { Name = CheckName(profile.Name) });
        }
    }

    public IReadOnlyList<DisplayProfile> Items => _items;

    public DisplayProfile? FindByName(string name) =>
        _items.Find(item => SameName(item.Name, name.Trim()));

    public DisplayProfile Add(string name, IReadOnlyList<ProfileMonitor> monitors)
    {
        RequireMonitors(monitors);
        var profile = new DisplayProfile(Guid.NewGuid(), CheckName(name), monitors);
        _items.Add(profile);
        return profile;
    }

    public void Rename(Guid id, string name)
    {
        var index = IndexOf(id);
        _items[index] = _items[index] with { Name = CheckName(name, except: id) };
    }

    /// <summary>Crea una copia justo detrás del original, pendiente de confirmar.</summary>
    public DisplayProfile Duplicate(Guid id)
    {
        var index = IndexOf(id);
        var original = _items[index];

        var name = $"{original.Name} (copia)";
        for (var number = 2; FindByName(name) is not null; number++)
        {
            name = $"{original.Name} (copia {number})";
        }

        var copy = original with { Id = Guid.NewGuid(), Name = name, Confirmed = false };
        _items.Insert(index + 1, copy);
        return copy;
    }

    /// <param name="newIndex">Posición final del perfil en la lista.</param>
    public void Move(Guid id, int newIndex)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(newIndex);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(newIndex, _items.Count);

        var index = IndexOf(id);
        var profile = _items[index];
        _items.RemoveAt(index);
        _items.Insert(newIndex, profile);
    }

    /// <summary>Cambia la disposición. Hay que volver a confirmarla, porque es otra.</summary>
    public void Overwrite(Guid id, IReadOnlyList<ProfileMonitor> monitors)
    {
        RequireMonitors(monitors);
        var index = IndexOf(id);
        _items[index] = _items[index] with { Monitors = monitors, Confirmed = false };
    }

    /// <summary>Anota que el usuario ha confirmado esta disposición, salvo que se haya cambiado mientras tanto.</summary>
    public void Confirm(Guid id, IReadOnlyList<ProfileMonitor> monitors)
    {
        var index = _items.FindIndex(item => item.Id == id);
        if (index >= 0 && _items[index].Monitors.SequenceEqual(monitors))
        {
            _items[index] = _items[index] with { Confirmed = true };
        }
    }

    public void Delete(Guid id) => _items.RemoveAt(IndexOf(id));

    // El perfil puede haberse borrado desde otra instancia (la App y la CLI comparten archivo).
    private int IndexOf(Guid id)
    {
        var index = _items.FindIndex(item => item.Id == id);
        return index >= 0 ? index : throw new ProfileException("El perfil ya no existe.");
    }

    private string CheckName(string name, Guid? except = null)
    {
        name = name.Trim();
        if (name.Length == 0)
        {
            throw new ProfileException("El nombre del perfil no puede estar vacío.");
        }

        if (_items.Any(item => item.Id != except && SameName(item.Name, name)))
        {
            throw new ProfileException($"Ya existe un perfil llamado «{name}».");
        }

        return name;
    }

    private static bool SameName(string a, string b) => a.Equals(b, StringComparison.OrdinalIgnoreCase);

    private static void RequireMonitors(IReadOnlyList<ProfileMonitor> monitors)
    {
        if (monitors.Count == 0)
        {
            throw new ProfileException("Un perfil debe tener al menos un monitor.");
        }
    }
}
