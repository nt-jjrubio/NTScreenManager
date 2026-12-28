using System.Windows;
using System.Windows.Input;
using NTScreenManager.Core.Profiles;

namespace NTScreenManager.App.Views;

/// <summary>Una opción de la ventana emergente.</summary>
public sealed record SelectorOption(DisplayTarget Target, string Title, string Description, bool IsActive, bool IsEnabled = true)
{
    public string AccessibleName => string.Join(", ", new[] { Title, Description, IsActive ? "activo" : "" }.Where(t => t.Length > 0));

    // Los lectores de pantalla leen este texto en los elementos de la lista.
    public override string ToString() => AccessibleName;
}

/// <summary>Ventana emergente junto a la bandeja. Se cierra al elegir o al perder el foco.</summary>
public partial class SelectorWindow : Window
{
    private System.Drawing.Point _cursor;
    private bool _closing;

    public SelectorWindow(MenuState menu)
    {
        InitializeComponent();
        Update(menu);
        SizeChanged += (_, _) => PlaceIfVisible();
        Deactivated += (_, _) => CloseOnce();
        Closing += (_, _) => _closing = true;
    }

    public event EventHandler<DisplayTarget>? Chosen;

    public void Update(MenuState menu)
    {
        var current = menu.Current;
        ProfileList.ItemsSource = menu.Profiles.Select(profile => new SelectorOption(
            new DisplayTarget.Profile(profile.Id),
            profile.Name,
            profile.MissingMonitors.Count == 0
                ? profile.Description
                : $"Falta: {string.Join(", ", profile.MissingMonitors)}",
            IsActive: current.ProfileId == profile.Id,
            IsEnabled: profile.MissingMonitors.Count == 0)).ToList();
        EmptyText.Visibility = menu.Profiles.Count == 0 ? Visibility.Visible : Visibility.Collapsed;

        // Con un solo monitor no hay nada que extender ni que apagar.
        var builtIn = new List<SelectorOption>();
        if (menu.Monitors.Count > 0)
        {
            builtIn.Add(new SelectorOption(
                new DisplayTarget.Extend(), "Extender", "Todos los monitores", current.Kind == DisplayStateKind.Extended));
            builtIn.AddRange(menu.Monitors.Select(monitor => new SelectorOption(
                new DisplayTarget.Single(monitor.DevicePath),
                $"Solo {monitor.Label}",
                monitor.Description,
                IsActive: current.Kind == DisplayStateKind.Single && current.DevicePath == monitor.DevicePath)));
        }

        BuiltInList.ItemsSource = builtIn;
        Divider.Visibility = builtIn.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    public void ShowNear(System.Drawing.Point cursor)
    {
        _cursor = cursor;
        WindowPlacement.RoundCorners(this);
        Opacity = 0;
        Show();
        WindowPlacement.PlaceNear(this, cursor);
        Opacity = 1;
        Activate();
        MoveFocus(new TraversalRequest(FocusNavigationDirection.First));
    }

    protected override void OnPreviewKeyDown(System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            CloseOnce();
        }

        base.OnPreviewKeyDown(e);
    }

    private void OnOptionClick(object sender, RoutedEventArgs e)
    {
        var option = (SelectorOption)((FrameworkElement)sender).DataContext;
        CloseOnce();
        if (!option.IsActive)
        {
            Chosen?.Invoke(this, option.Target);
        }
    }

    private void PlaceIfVisible()
    {
        if (IsVisible && !_closing)
        {
            WindowPlacement.PlaceNear(this, _cursor);
        }
    }

    // Cerrar la ventana también la desactiva: sin esto se intentaría cerrar dos veces.
    private void CloseOnce()
    {
        if (!_closing)
        {
            Close();
        }
    }
}
