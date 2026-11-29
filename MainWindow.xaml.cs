using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using WarLikeOSW.Core;

namespace WarLikeOSW;

public partial class MainWindow : Window
{
    private const string DefaultStatus =
        "Double-clic ou Entrée pour ouvrir · Ctrl+D ou clic droit pour les favoris · Ctrl+F rechercher · F5 actualiser. " +
        "OSW est une application Windows et ne remplace pas Windows.";

    private readonly List<Entry> services;
    private readonly UserState state;
    private readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromSeconds(10) };
    private List<Entry> installed = new();
    private bool ready;
    private bool scanning;

    public MainWindow()
    {
        services = ServiceCatalog.Merge(ServiceCatalog.LoadCustom(ServiceCatalog.CustomPath));
        state = UserState.Load(UserState.DefaultPath);
        InitializeComponent();
        ready = true;
        InstallTaskManager();
        InstallWorkspaceToolbar();
        Closed += (_, _) => timer.Stop();
        timer.Tick += (_, _) => UpdateClock();
        timer.Start();
        UpdateClock();
        ControlWindow.Apply(this);
        ApplyFilter();
        Loaded += async (_, _) =>
        {
            Search.Focus();
            if (Content is Grid grid && grid.Children[0] is DockPanel header)
            {
                var controlButton = new Button { Content = "Contrôle", Margin = new Thickness(8,0,8,0) };
                DockPanel.SetDock(controlButton, Dock.Right);
                header.Children.Insert(1,controlButton);
                controlButton.Click += (_,_) => new ControlWindow(this).Show();
                var diagnosticsButton = new Button { Content = "Diagnostics", Margin = new Thickness(8,0,8,0) };
                DockPanel.SetDock(diagnosticsButton, Dock.Right);
                header.Children.Insert(1,diagnosticsButton);
                diagnosticsButton.Click += (_,_) => new DiagnosticsWindow { Owner=this }.Show();
            }
            await ScanAppsAsync();
        };
    }

    private void InstallWorkspaceToolbar()
    {
        if (Content is not Grid grid) return;
        var bar = new WrapPanel { Margin = new Thickness(0,0,0,12) };
        void Add(string label, string shortcut, Action action)
        {
            var button = new Button { Content=label, ToolTip=shortcut };
            button.Click += (_,_) => action();
            bar.Children.Add(button);
        }
        Add("Bureau", "Raccourcis épinglés", () => new DesktopWindow(services.Concat(installed), Open) { Owner=this }.Show());
        Add("Fichiers", "Ctrl+E", () => new FileWindow { Owner=this }.Show());
        Add("Sessions", "Espaces de travail", () => new SessionWindow(services.Concat(installed), Open) { Owner=this }.Show());
        Add("Applications", "Ctrl+L", () => new ServiceWindow(services) { Owner=this }.Show());
        Add("Logiciels", "Inventaire et distribution", () => new SoftwareWindow { Owner=this }.Show());
        Add("Mises à jour", "Ctrl+U", () => new UpdateWindow { Owner=this }.Show());
        if (grid.Children.OfType<StackPanel>().FirstOrDefault(p=>Grid.GetRow(p)==1) is { } intro)
            intro.Children.Add(bar);
    }

    private void InstallTaskManager()
    {
        if (Content is Grid grid && grid.Children[0] is DockPanel header)
        {
            var button = new Button { Content = "Fenêtres", Margin = new Thickness(8,0,8,0) };
            DockPanel.SetDock(button, Dock.Right);
            header.Children.Insert(1,button);
            button.Click += (_,_) => new TaskWindow { Owner=this }.Show();
        }
    }

    private void UpdateClock() => Clock.Text = DateTime.Now.ToString("dddd d MMMM  ·  HH:mm");

    // --- Données ---

    /// <summary>Lit les menus Démarrer hors du fil d'interface pour ne pas figer la fenêtre.</summary>
    private async Task ScanAppsAsync()
    {
        if (scanning) return;
        scanning = true;
        RefreshButton.IsEnabled = false;
        Status.Text = "Recherche des applications…";
        try
        {
            // Le menu de l'utilisateur d'abord : il l'emporte en cas de doublon.
            var roots = new[]
            {
                Environment.GetFolderPath(Environment.SpecialFolder.StartMenu),
                Environment.GetFolderPath(Environment.SpecialFolder.CommonStartMenu)
            };
            installed = await Task.Run(() => StartMenuScanner.Scan(roots));
            IconConverter.ClearCache();
        }
        catch (Exception)
        {
            installed = new List<Entry>();
        }
        finally
        {
            scanning = false;
            RefreshButton.IsEnabled = true;
        }
        ApplyFilter();
    }

    private void ApplyFilter()
    {
        if (!ready) return;
        string term = Search.Text;
        SearchHint.Visibility = term.Length == 0 ? Visibility.Visible : Visibility.Collapsed;

        List<EntryView> shownServices = EntrySearch.Filter(services, term, state.IsFavorite);
        List<EntryView> shownApps = EntrySearch.Filter(installed, term, state.IsFavorite);
        Services.ItemsSource = shownServices;
        Installed.ItemsSource = shownApps;

        ServicesTitle.Text = $"SERVICES WARLIKE  ·  {shownServices.Count}";
        InstalledTitle.Text = $"APPLICATIONS WINDOWS  ·  {shownApps.Count}";
        ServicesEmpty.Visibility = shownServices.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        InstalledEmpty.Text = scanning ? "Recherche des applications…" : "Aucune application ne correspond.";
        InstalledEmpty.Visibility = shownApps.Count == 0 ? Visibility.Visible : Visibility.Collapsed;

        UpdateRecents();
        if (!scanning) Status.Text = DefaultStatus;
    }

    private void UpdateRecents()
    {
        // Seuls les éléments encore connus sont proposés (un raccourci supprimé disparaît).
        var known = new Dictionary<string, Entry>(StringComparer.OrdinalIgnoreCase);
        foreach (Entry entry in services.Concat(installed)) known.TryAdd(entry.Target, entry);
        var recents = state.Recents.Where(known.ContainsKey).Select(target => known[target]).ToList();
        RecentsList.ItemsSource = recents;
        RecentsPanel.Visibility = recents.Count == 0 ? Visibility.Collapsed : Visibility.Visible;
    }

    // --- Actions ---

    private void Open(string target)
    {
        // On n'ouvre que des adresses web ou des raccourcis existants, jamais une commande arbitraire.
        bool allowed = ServiceCatalog.IsWebUrl(target) || (StartMenuScanner.IsShortcut(target) && File.Exists(target));
        if (!allowed)
        {
            MessageBox.Show(this, "Cet élément n’existe plus ou ne peut pas être ouvert. Actualise la liste (F5).", "WarLike OSW", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        try
        {
            Process.Start(new ProcessStartInfo(target) { UseShellExecute = true });
            state.MarkOpened(target);
            state.Save();
            UpdateRecents();
        }
        catch (Exception error)
        {
            MessageBox.Show(this, "Impossible d’ouvrir cet élément : " + error.Message, "WarLike OSW", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void ToggleFavorite(EntryView item)
    {
        bool added = state.ToggleFavorite(item.Target);
        bool saved = state.Save();
        ApplyFilter();
        Status.Text = (added ? $"« {item.Name} » ajouté aux favoris." : $"« {item.Name} » retiré des favoris.")
                      + (saved ? "" : " (Enregistrement impossible : le choix sera perdu à la fermeture.)");
    }

    private void FocusFirst(ListBox list)
    {
        if (list.Items.Count == 0) return;
        if (list.SelectedIndex < 0) list.SelectedIndex = 0;
        list.UpdateLayout();
        list.ScrollIntoView(list.SelectedItem);
        if (list.ItemContainerGenerator.ContainerFromIndex(list.SelectedIndex) is ListBoxItem container) container.Focus();
        else list.Focus();
    }

    // --- Événements ---

    private void SearchChanged(object sender, TextChangedEventArgs e) => ApplyFilter();

    private async void RefreshApps(object sender, RoutedEventArgs e) => await ScanAppsAsync();

    private void ListDoubleClick(object sender, MouseButtonEventArgs e)
    {
        // Un double-clic dans le vide ou sur la barre de défilement n'ouvre rien.
        if (sender is not ListBox list || e.OriginalSource is not DependencyObject source) return;
        if (ItemsControl.ContainerFromElement(list, source) is ListBoxItem { DataContext: EntryView item }) Open(item.Target);
    }

    private void ListKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter || sender is not ListBox { SelectedItem: EntryView item }) return;
        Open(item.Target);
        e.Handled = true;
    }

    private void SearchKeyDown(object sender, KeyEventArgs e)
    {
        ListBox target = Services.Items.Count > 0 ? Services : Installed;
        if (e.Key == Key.Down)
        {
            FocusFirst(target);
            e.Handled = true;
        }
        else if (e.Key == Key.Enter && target.Items.Count > 0 && target.Items[0] is EntryView first)
        {
            // Entrée dans la recherche ouvre le premier résultat.
            Open(first.Target);
            e.Handled = true;
        }
    }

    private async void WindowKeyDown(object sender, KeyEventArgs e)
    {
        bool control = (Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control;
        if (control && e.Key == Key.E)
        {
            new FileWindow { Owner = this }.Show();
            e.Handled = true;
        }
        else if (control && (e.Key == Key.F || e.Key == Key.K))
        {
            Search.Focus();
            Search.SelectAll();
            e.Handled = true;
        }
        else if (control && e.Key == Key.D)
        {
            ListBox? list = Services.IsKeyboardFocusWithin ? Services : Installed.IsKeyboardFocusWithin ? Installed : null;
            if (list?.SelectedItem is EntryView item) ToggleFavorite(item);
            e.Handled = true;
        }
        else if (control && e.Key == Key.L)
        {
            new ServiceWindow(services) { Owner = this }.Show();
            e.Handled = true;
        }
        else if (e.Key == Key.F5)
        {
            e.Handled = true;
            await ScanAppsAsync();
        }
        else if (control && e.Key == Key.U)
        {
            new UpdateWindow { Owner = this }.Show();
            e.Handled = true;
        }
        else if (e.Key == Key.Escape && Search.Text.Length > 0)
        {
            Search.Clear();
            Search.Focus();
            e.Handled = true;
        }
    }

    private void OpenRecent(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: string target }) Open(target);
    }

    private static EntryView? MenuSelection(object sender) =>
        sender is MenuItem { Parent: ContextMenu { PlacementTarget: ListBox { SelectedItem: EntryView item } } } ? item : null;

    private void MenuOpen(object sender, RoutedEventArgs e)
    {
        if (MenuSelection(sender) is { } item) Open(item.Target);
    }

    private void MenuFavorite(object sender, RoutedEventArgs e)
    {
        if (MenuSelection(sender) is { } item) ToggleFavorite(item);
    }

    private void MenuCopy(object sender, RoutedEventArgs e)
    {
        if (MenuSelection(sender) is not { } item) return;
        try
        {
            Clipboard.SetText(item.Target);
            Status.Text = "Copié : " + item.Target;
        }
        catch (Exception)
        {
            Status.Text = "Le presse-papiers est occupé, réessaie.";
        }
    }
}
