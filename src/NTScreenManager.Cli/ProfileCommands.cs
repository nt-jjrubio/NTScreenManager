using NTScreenManager.Core.Displays;
using NTScreenManager.Core.Profiles;

namespace NTScreenManager.Cli;

internal static class ProfileCommands
{
    public static int List(ProfileStore store)
    {
        var profiles = store.Load().Items;
        if (profiles.Count == 0)
        {
            Console.WriteLine("No hay perfiles. Crea el primero con: save <nombre>");
            return 0;
        }

        foreach (var profile in profiles)
        {
            Console.WriteLine(profile.Name);
            foreach (var monitor in profile.Monitors)
            {
                var size = monitor.Resolution.Rotated(monitor.Rotation);
                var primary = monitor.Position == new PixelPoint(0, 0) ? ", principal" : "";
                Console.WriteLine(
                    $"  {monitor.FriendlyName}: {size.Width} x {size.Height}, {monitor.Refresh.ToDouble():0.00} Hz{primary}");
            }
        }

        return 0;
    }

    public static int Save(ProfileStore store, IDisplayApi api, string name, bool overwrite)
    {
        var monitors = ProfileCapture.FromSnapshot(api.Query());
        store.Update(profiles =>
        {
            if (overwrite && profiles.FindByName(name) is { } existing)
            {
                profiles.Overwrite(existing.Id, monitors);
            }
            else
            {
                profiles.Add(name, monitors);
            }
        });

        Console.WriteLine($"Perfil «{name.Trim()}» guardado. Monitores: {monitors.Count}.");
        return 0;
    }

    public static int Delete(ProfileStore store, string name)
    {
        store.Update(profiles =>
        {
            var profile = profiles.FindByName(name)
                ?? throw new ProfileException($"No existe ningún perfil llamado «{name}».");
            profiles.Delete(profile.Id);
        });

        Console.WriteLine($"Perfil «{name.Trim()}» borrado.");
        return 0;
    }
}
