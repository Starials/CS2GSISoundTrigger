using System.Windows;
using CS2GSISoundTrigger.App.ViewModels;

namespace CS2GSISoundTrigger.App.Views;

public partial class SettingsWindow : Window
{
    private SettingsViewModel ViewModel => (SettingsViewModel)DataContext;

    public SettingsWindow()
    {
        InitializeComponent();
    }

    private void BtnSave_Click(object sender, RoutedEventArgs e)
    {
        if (!SettingsViewModel.IsValidShortcut(ViewModel.ToggleShortcut))
        {
            MessageBox.Show($"快捷键格式无效：\"{ViewModel.ToggleShortcut}\"\n\n" +
                "请使用 WPF KeyGesture 格式，例如：\n" +
                "Ctrl+F9   Ctrl+Shift+F9   Alt+S",
                "格式错误", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        ViewModel.Save();
        DialogResult = true;
        Close();
    }

    private void BtnCancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }
}
