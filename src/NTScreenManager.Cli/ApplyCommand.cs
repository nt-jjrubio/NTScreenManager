using System.Runtime.InteropServices;
using NTScreenManager.Core.Displays;
using NTScreenManager.Core.Profiles;

namespace NTScreenManager.Cli;

internal static class ApplyCommand
{
    private static readonly TimeSpan ConfirmationTime = TimeSpan.FromSeconds(15);

    public static int Profile(AppData data, string name, bool dryRun)
    {
        var profile = data.Profiles.Load().FindByName(name)
            ?? throw new ProfileException($"No existe ningún perfil llamado «{name}».");

        return Run(
            data,
            $"Perfil «{profile.Name}»",
            applier => applier.Prepare(profile.Monitors),
            dryRun,
            () => data.Profiles.Update(profiles => profiles.Confirm(profile.Id, profile.Monitors)));
    }

    public static int Extend(AppData data, bool dryRun) =>
        Run(data, "Extender", applier => applier.PrepareExtend(data.Layouts.Load()), dryRun, () => { });

    public static int Single(AppData data, string monitorName, bool dryRun)
    {
        var monitor = FindMonitor(MonitorInfo.FromSnapshot(data.Api.Query()), monitorName);

        return Run(
            data,
            $"Solo {monitor.Name}",
            applier => applier.PrepareSingle(monitor.DevicePath, data.Layouts.Load(), data.Profiles.Load()),
            dryRun,
            () => { });
    }

    private static int Run(
        AppData data, string option, Func<ProfileApplier, PreparedChange> prepare, bool dryRun, Action onConfirmed)
    {
        // Antes de cambiar nada, para que «Extender» pueda volver a la disposición actual.
        if (!dryRun)
        {
            data.RememberLayout();
        }

        var applier = new ProfileApplier(data.Api);
        var change = prepare(applier);

        if (change.AlreadyActive)
        {
            Console.WriteLine($"{option}: ya está activo.");
            return 0;
        }

        if (change.Expected is null)
        {
            Console.WriteLine("No hay ninguna disposición guardada: la elegirá Windows.");
        }
        else if (change.AllowChanges)
        {
            Console.WriteLine("Aviso: Windows no admite la configuración exacta y ajustará algún valor.");
        }

        if (dryRun)
        {
            Console.WriteLine($"{option}: Windows lo acepta. No se ha cambiado nada.");
            return 0;
        }

        if (!ApplyAndConfirm(applier, change))
        {
            Console.WriteLine("Sin confirmar: se ha vuelto a la configuración anterior.");
            return 1;
        }

        onConfirmed();
        data.RememberLayout();
        Console.WriteLine($"{option}: aplicado.");
        return 0;
    }

    /// <summary>Busca por nombre exacto o ruta y, si no hay, por una parte del nombre.</summary>
    private static MonitorInfo FindMonitor(IReadOnlyList<MonitorInfo> monitors, string text)
    {
        const StringComparison ignoreCase = StringComparison.OrdinalIgnoreCase;
        var found = monitors.Where(m => m.Name.Equals(text, ignoreCase) || m.DevicePath.Equals(text, ignoreCase)).ToList();
        if (found.Count == 0 && text.Trim().Length > 0)
        {
            found = monitors.Where(m => m.Name.Contains(text.Trim(), ignoreCase)).ToList();
        }

        return found switch
        {
            [var monitor] => monitor,
            [] => throw new ProfileException(
                $"No hay ningún monitor conectado llamado «{text}». Conectados: {string.Join(", ", monitors.Select(m => m.Name))}."),
            _ => throw new ProfileException(
                $"Hay varios monitores que coinciden con «{text}». Indica la ruta que muestra status:\n  "
                + string.Join("\n  ", found.Select(m => $"{m.Name}: {m.DevicePath}"))),
        };
    }

    private static bool ApplyAndConfirm(ProfileApplier applier, PreparedChange change)
    {
        using var interrupted = new CancellationTokenSource();
        using var finished = new ManualResetEventSlim();

        // Ctrl+C o cerrar la consola cuentan como «no». El proceso no debe morir sin haber revertido,
        // y al cerrar la consola Windows lo termina en cuanto acaba este controlador.
        void Interrupt(PosixSignalContext context)
        {
            context.Cancel = true;
            interrupted.Cancel();
            finished.Wait(TimeSpan.FromSeconds(10));
        }

        using var interrupt = PosixSignalRegistration.Create(PosixSignal.SIGINT, Interrupt);
        using var close = PosixSignalRegistration.Create(PosixSignal.SIGHUP, Interrupt);
        try
        {
            return applier.Apply(change, differences => Confirm(differences, interrupted.Token));
        }
        finally
        {
            finished.Set();
        }
    }

    private static bool Confirm(IReadOnlyList<string> differences, CancellationToken interrupted)
    {
        if (differences.Count > 0)
        {
            Console.WriteLine("Diferencias con lo pedido:");
            foreach (var difference in differences)
            {
                Console.WriteLine($"  {difference}");
            }
        }

        Console.Write($"¿Conservar esta configuración? Escribe S y pulsa Intro en {ConfirmationTime.TotalSeconds:0} segundos: ");
        var answer = Task.Run(Console.ReadLine);
        try
        {
            if (answer.Wait((int)ConfirmationTime.TotalMilliseconds, interrupted))
            {
                return answer.Result?.Trim().ToUpperInvariant() is "S" or "SÍ" or "SI";
            }
        }
        catch (OperationCanceledException)
        {
        }

        Console.WriteLine();
        return false;
    }
}
