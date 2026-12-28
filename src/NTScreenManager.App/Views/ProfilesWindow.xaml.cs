using System.Windows;
using System.Windows.Controls;
using NTScreenManager.Core.Profiles;

namespace NTScreenManager.App.Views;

public partial class ProfilesWindow : Window
{
    private readonly ProfileStore _store;
    private readonly DisplaySwitcher _switcher;

    public ProfilesWindow(ProfileStore store, DisplaySwitcher switcher)
    {
        InitializeComponent();
        _store = store;
        _switcher = switcher;

        // Al volver a la ventana se recarga: los perfiles pueden haber cambiado desde la CLI.
        Activated += async (_, _) => await RunAsync(_store.Load);
    }

    private Item? Selected => (Item?)ProfileList.SelectedItem;

    /// <summary>Ejecuta la operación fuera del hilo de la interfaz y muestra la lista resultante.</summary>
    private async Task RunAsync(Func<ProfileCollection> action, Guid? select = null)
    {
        try
        {
            var profiles = await Task.Run(action);
            var selectedId = select ?? Selected?.Id;
            var items = profiles.Items
                .Select(p => new Item(p.Id, p.Name, string.Join(", ", p.Monitors.Select(m => m.FriendlyName))))
                .ToList();

            ProfileList.ItemsSource = items;
            ProfileList.SelectedItem = items.Find(item => item.Id == selectedId);
            EmptyText.Visibility = items.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        }
        catch (Exception ex) when (TrayController.IsExpected(ex))
        {
            Messages.ShowError(ex.Message);
        }
    }

    private Task UpdateAsync(Action<ProfileCollection> change) => RunAsync(() => _store.Update(change));

    private void OnSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        Buttons.IsEnabled = Selected is not null;
        UpButton.IsEnabled = ProfileList.SelectedIndex > 0;
        DownButton.IsEnabled = ProfileList.SelectedIndex < ProfileList.Items.Count - 1;
    }

    private async void OnMoveUp(object sender, RoutedEventArgs e) => await MoveAsync(-1);

    private async void OnMoveDown(object sender, RoutedEventArgs e) => await MoveAsync(1);

    private async Task MoveAsync(int offset)
    {
        if (Selected is not { } item)
        {
            return;
        }

        await UpdateAsync(profiles =>
        {
            // La posición se busca en la lista recién leída, que puede no ser la de la ventana.
            var index = profiles.Items.ToList().FindIndex(p => p.Id == item.Id) + offset;
            profiles.Move(item.Id, Math.Clamp(index, 0, profiles.Items.Count - 1));
        });
    }

    private async void OnNew(object sender, RoutedEventArgs e)
    {
        Guid? created = null;
        var dialog = NameDialog.ForNewProfile(_store, _switcher, id => created = id);
        dialog.Owner = this;
        dialog.WindowStartupLocation = WindowStartupLocation.CenterOwner;
        dialog.ShowDialog();

        if (created is not null)
        {
            await RunAsync(_store.Load, created);
        }
    }

    private void OnRename(object sender, RoutedEventArgs e)
    {
        if (Selected is { } item)
        {
            new NameDialog("Renombrar perfil", "Nuevo nombre:", item.Name, name => _store.Update(p => p.Rename(item.Id, name)))
            {
                Owner = this,
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
            }.ShowDialog();
        }
    }

    private async void OnDuplicate(object sender, RoutedEventArgs e)
    {
        if (Selected is { } item)
        {
            await UpdateAsync(profiles => profiles.Duplicate(item.Id));
        }
    }

    private async void OnOverwrite(object sender, RoutedEventArgs e)
    {
        if (Selected is { } item
            && Messages.Ask(this, $"¿Sustituir «{item.Name}» por la configuración actual de las pantallas?"))
        {
            await RunAsync(() =>
            {
                var monitors = _switcher.CaptureCurrent();
                return _store.Update(profiles => profiles.Overwrite(item.Id, monitors));
            });
        }
    }

    private async void OnDelete(object sender, RoutedEventArgs e)
    {
        if (Selected is { } item && Messages.Ask(this, $"¿Eliminar el perfil «{item.Name}»?"))
        {
            await UpdateAsync(profiles => profiles.Delete(item.Id));
        }
    }

    private sealed record Item(Guid Id, string Name, string Description)
    {
        // Los lectores de pantalla leen este texto en los elementos de la lista.
        public override string ToString() => Name;
    }
}
