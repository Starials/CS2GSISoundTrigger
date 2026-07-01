using System.Windows;
using System.Windows.Input;
using CS2GSISoundTrigger.App.ViewModels;
using CS2GSISoundTrigger.Core.Models;

namespace CS2GSISoundTrigger.App;

public partial class MainWindow : Window
{
    private MainViewModel ViewModel => (MainViewModel)DataContext;

    public MainWindow()
    {
        InitializeComponent();
        Loaded += (_, _) => UpdateShortcutBinding(ViewModel.ToggleShortcut);
    }

    private void UpdateShortcutBinding(string shortcut)
    {
        // Remove existing toggle key bindings
        var toRemove = InputBindings.Cast<InputBinding>()
            .Where(b => b.Command is RoutedCommand cmd && cmd.Name == "ToggleCommand")
            .ToList();
        foreach (var b in toRemove) InputBindings.Remove(b);

        if (string.IsNullOrWhiteSpace(shortcut) || !SettingsViewModel.IsValidShortcut(shortcut))
            return;

        try
        {
            var converter = new KeyGestureConverter();
            var gesture = (KeyGesture)converter.ConvertFromString(shortcut)!;

            var command = new RoutedCommand("ToggleCommand", typeof(MainWindow));
            InputBindings.Add(new KeyBinding(command, gesture));
            CommandBindings.Add(new CommandBinding(command, (_, _) => ViewModel.ToggleListening()));
        }
        catch
        {
            // Ignore invalid shortcuts
        }
    }

    private void BtnToggle_Click(object sender, RoutedEventArgs e)
    {
        ViewModel.ToggleListening();
    }

    private void BtnAdd_Click(object sender, RoutedEventArgs e)
    {
        ViewModel.AddMapping();
    }

    private void BtnClearAll_Click(object sender, RoutedEventArgs e)
    {
        ViewModel.ClearAllMappings();
    }

    private void BtnGenerateConfig_Click(object sender, RoutedEventArgs e)
    {
        ViewModel.GenerateConfigFile();
    }

    private void BtnSettings_Click(object sender, RoutedEventArgs e)
    {
        ViewModel.OpenSettings();
        // Settings may have changed the shortcut, refresh it
        UpdateShortcutBinding(ViewModel.ToggleShortcut);
    }

    private void BtnExport_Click(object sender, RoutedEventArgs e)
    {
        ViewModel.ExportMappings();
    }

    private void BtnImport_Click(object sender, RoutedEventArgs e)
    {
        ViewModel.ImportMappings();
    }

    private void BtnBrowse_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement element && element.Tag is SoundEventMapping mapping)
        {
            ViewModel.BrowseSoundFile(mapping);
        }
    }

    private void BtnPreview_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement element && element.Tag is SoundEventMapping mapping)
        {
            ViewModel.PreviewSound(mapping);
        }
    }

    private void BtnRemove_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement element && element.Tag is SoundEventMapping mapping)
        {
            var result = MessageBox.Show(
                $"确定要删除映射「{mapping.EventName}」吗？",
                "确认删除", MessageBoxButton.YesNo, MessageBoxImage.Warning);

            if (result == MessageBoxResult.Yes)
            {
                ViewModel.RemoveMapping(mapping);
            }
        }
    }
}
