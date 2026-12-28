using System.Windows;
using System.Windows.Controls;

namespace WpfClient.Localization;

// Native MessageBox buttons follow the OS language, not the selected application language.
public static class LocalizedMessageBox
{
    public static MessageBoxResult Show(Window owner, string message, string? title = null,
        MessageBoxButton buttons = MessageBoxButton.OK, MessageBoxImage image = MessageBoxImage.None,
        MessageBoxResult defaultResult = MessageBoxResult.None)
    {
        var window = new Window
        {
            Owner = owner, Title = title ?? L.Get("Notice"),
            Width = 460, MaxWidth = SystemParameters.WorkArea.Width,
            SizeToContent = SizeToContent.Height, MaxHeight = SystemParameters.WorkArea.Height,
            ResizeMode = ResizeMode.NoResize, WindowStartupLocation = WindowStartupLocation.CenterOwner,
            ShowInTaskbar = false
        };

        var panel = new DockPanel { Margin = new Thickness(18) };
        var actions = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right,
            Margin = new Thickness(0, 16, 0, 0) };
        DockPanel.SetDock(actions, Dock.Bottom);
        panel.Children.Add(actions);
        if (image != MessageBoxImage.None)
        {
            var icon = new TextBlock
            {
                Text = image == MessageBoxImage.Error ? "\u26D4" :
                       image == MessageBoxImage.Warning ? "\u26A0" : "\u2139",
                FontSize = 26, Margin = new Thickness(0, 0, 14, 0),
                VerticalAlignment = VerticalAlignment.Top
            };
            DockPanel.SetDock(icon, Dock.Left);
            panel.Children.Add(icon);
        }
        panel.Children.Add(new ScrollViewer
        {
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            Content = new TextBlock { Text = message, TextWrapping = TextWrapping.Wrap }
        });

        MessageBoxResult result = buttons == MessageBoxButton.YesNo ? MessageBoxResult.No : MessageBoxResult.OK;
        void Add(string key, MessageBoxResult value, bool isDefault, bool isCancel)
        {
            var button = new Button { Content = L.Get(key), MinWidth = 85, Padding = new Thickness(12, 5, 12, 5),
                Margin = new Thickness(8, 0, 0, 0), IsDefault = isDefault, IsCancel = isCancel };
            button.Click += (_, _) => { result = value; window.DialogResult = value != MessageBoxResult.No; };
            actions.Children.Add(button);
        }

        if (buttons == MessageBoxButton.YesNo)
        {
            Add("Yes", MessageBoxResult.Yes, defaultResult == MessageBoxResult.Yes, false);
            Add("No", MessageBoxResult.No, defaultResult != MessageBoxResult.Yes, true);
        }
        else
            Add("OK", MessageBoxResult.OK, true, true);

        window.Content = panel;
        window.ShowDialog();
        return result;
    }
}
