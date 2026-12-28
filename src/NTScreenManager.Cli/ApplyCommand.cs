using System.Runtime.InteropServices;
using NTScreenManager.Core.Displays;
using NTScreenManager.Core.Profiles;

namespace NTScreenManager.Cli;

internal static class ApplyCommand
{
    private static readonly TimeSpan ConfirmationTime = TimeSpan.FromSeconds(15);

    public static int Run(ProfileStore store, IDisplayApi api, string name, bool dryRun)
    {
        var profile = store.Load().FindByName(name)
            ?? throw new ProfileException($"No existe ningún perfil llamado «{name}».");
        var applier = new ProfileApplier(api);
        var change = applier.Prepare(profile.Monitors);

        if (change.AlreadyActive)
        {
            Console.WriteLine($"El perfil «{profile.Name}» ya está activo.");
            return 0;
        }

        if (change.AllowChanges)
        {
            Console.WriteLine("Aviso: Windows no admite el perfil exacto y ajustará algún valor.");
        }

        if (dryRun)
        {
            Console.WriteLine($"Windows acepta el perfil «{profile.Name}». No se ha cambiado nada.");
            return 0;
        }

        if (!ApplyAndConfirm(applier, change))
        {
            Console.WriteLine("Sin confirmar: se ha vuelto a la configuración anterior.");
            return 1;
        }

        store.Update(profiles => profiles.Confirm(profile.Id, profile.Monitors));
        Console.WriteLine($"Perfil «{profile.Name}» aplicado.");
        return 0;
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
            Console.WriteLine("Diferencias con el perfil:");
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
