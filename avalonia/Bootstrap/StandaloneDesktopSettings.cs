using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;

namespace ShareFileWatch;

/// <summary>監視セッションや監視キャッシュを立ち上げずに、各アプリの設定だけを保存する。</summary>
internal sealed class StandaloneDesktopSettings
{
    private readonly SettingsFile _file;
    private Window? _dialog;
    internal AppState State { get; }

    internal StandaloneDesktopSettings(string directory)
    {
        _file = new SettingsFile(new WindowsAppPaths(directory).Settings);
        var (state, warning) = _file.Load();
        State = state;
        if (Application.Current is { } app) DesktopAppearance.Apply(app, State);
        if (warning is not null) WinDesktop.Message(warning);
    }

    internal void Save() => _file.Save(State);

    internal Button Button(Window owner, Func<Window, Control[]> additional)
    {
        var button = new Button { Content = "共通設定…" };
        button.Click += (_, _) => Show(owner, additional);
        return button;
    }

    internal void Show(Window owner, Func<Window, Control[]> additional)
    {
        if (_dialog is { } opened) { opened.Activate(); return; }
        var window = new Window
        {
            Title = "共通設定", Width = 650, Height = 480,
            MinWidth = 380, MinHeight = 210, WindowStartupLocation = WindowStartupLocation.CenterOwner
        };
        var body = new StackPanel { Spacing = 10, Margin = new Thickness(12) };
        var dark = new CheckBox { Content = "ダークモード", IsChecked = State.DarkMode };
        var size = new NumericUpDown { Minimum = 9, Maximum = 22, Value = State.TextSizePoints, Width = 100 };
        var saveAppearance = new Button { Content = "外観を適用" };
        var status = new TextBlock();
        saveAppearance.Click += (_, _) =>
        {
            bool oldDark = State.DarkMode;
            int oldSize = State.TextSizePoints;
            State.DarkMode = dark.IsChecked == true;
            State.TextSizePoints = (int)(size.Value ?? oldSize);
            try
            {
                Save();
                if (Application.Current is { } app) DesktopAppearance.Apply(app, State);
                status.Text = "外観を保存しました。";
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException)
            {
                State.DarkMode = oldDark;
                State.TextSizePoints = oldSize;
                status.Text = "保存できません: " + error.Message;
            }
        };
        body.Children.Add(new StackPanel
        {
            Orientation = Orientation.Horizontal, Spacing = 8,
            Children = { dark, new TextBlock { Text = "文字サイズ (pt)", VerticalAlignment = VerticalAlignment.Center }, size, saveAppearance }
        });
        body.Children.Add(status);
        foreach (var control in additional(window)) body.Children.Add(control);
        window.Content = new ScrollViewer { Content = body };
        _dialog = window;
        window.Closed += (_, _) => _dialog = null;
        _ = window.ShowDialog(owner);
    }
}
