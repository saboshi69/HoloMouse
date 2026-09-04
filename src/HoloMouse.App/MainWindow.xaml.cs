using System.ComponentModel;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using HoloMouse.App.Overlay;
using HoloMouse.App.Services;
using HoloMouse.Core;
using Microsoft.Win32;
using MessageBox = System.Windows.MessageBox;
using OpenFileDialog = Microsoft.Win32.OpenFileDialog;
using SaveFileDialog = Microsoft.Win32.SaveFileDialog;

namespace HoloMouse.App;

public partial class MainWindow : Window, IDisposable
{
    private static readonly DisplayModeOption[] DisplayModeOptions =
    [
        new(CursorDisplayMode.Replacement, "Custom pointer overlay"),
        new(CursorDisplayMode.HaloAssist, "Halo Assist (recommended)")
    ];

    private readonly ConfigurationStore _store = new();
    private readonly CursorImportService _importService;
    private readonly OverlayController _overlay;
    private AppConfiguration _configuration;
    private AppConfiguration _savedConfiguration;
    private HotkeyManager? _hotkey;
    private System.Windows.Forms.NotifyIcon? _trayIcon;
    private System.Drawing.Icon? _trayIconImage;
    private bool _loadingControls;
    private bool _isExiting;
    private bool _disposed;
    private string? _activeProfile;

    public MainWindow()
    {
        _configuration = _store.Load();
        _savedConfiguration = _store.Clone(_configuration);
        _importService = new CursorImportService(_store);
        InitializeComponent();
        _overlay = new OverlayController(_store.Clone(_savedConfiguration));
        _overlay.ActiveProfileChanged += Overlay_ActiveProfileChanged;
        SourceInitialized += MainWindow_SourceInitialized;
        Closing += MainWindow_Closing;
        Loaded += (_, _) => InitializeControls();
        CreateTrayIcon();
    }

    public bool StartMinimized => _configuration.Settings.StartMinimized;
    public event EventHandler? ExitRequested;

    public void SetSessionLocked(bool value) => _overlay.SetSessionLocked(value);
    public void RecoverAfterIdle() => _overlay.RecoverAfterIdle();

    private void InitializeControls()
    {
        _loadingControls = true;
        ProfileModeCombo.ItemsSource = DisplayModeOptions;
        ThemeShapeCombo.ItemsSource = Enum.GetValues<CursorShape>();
        PreviewModeCombo.ItemsSource = DisplayModeOptions;
        PreviewModeCombo.SelectedItem = DisplayModeOptions[0];
        RefreshCollections();
        ProfilesList.SelectedIndex = _configuration.Profiles.Count > 0 ? 0 : -1;
        ThemesList.SelectedIndex = _configuration.Themes.Count > 0 ? 0 : -1;
        StartWithWindowsCheck.IsChecked = StartupManager.IsEnabled();
        StartMinimizedCheck.IsChecked = _configuration.Settings.StartMinimized;
        HideCursorHiddenCheck.IsChecked = _configuration.Settings.HideWhenSystemCursorHidden;
        LowLatencyTrackingCheck.IsChecked = _configuration.Settings.LowLatencyTracking;
        HotkeyBox.Text = FormatHotkey(_configuration.Settings.PauseHotkey);
        SaveStatusText.Text = _store.RecoveredFromBackup
            ? "Recovered configuration from the last valid backup."
            : "Configuration ready";
        _loadingControls = false;
        LoadSelectedProfile();
        LoadSelectedTheme();
    }

    private void RefreshCollections()
    {
        var selectedProfile = (ProfilesList.SelectedItem as CursorProfile)?.Id;
        var selectedTheme = (ThemesList.SelectedItem as CursorTheme)?.Id;
        ProfilesList.ItemsSource = null;
        ProfilesList.ItemsSource = _configuration.Profiles;
        ThemesList.ItemsSource = null;
        ThemesList.ItemsSource = _configuration.Themes;
        ProfileThemeCombo.ItemsSource = null;
        ProfileThemeCombo.ItemsSource = _configuration.Themes;
        LibraryThemeCombo.ItemsSource = null;
        LibraryThemeCombo.ItemsSource = _configuration.Themes;
        ProfilesList.SelectedItem = _configuration.Profiles.FirstOrDefault(x => x.Id == selectedProfile);
        ThemesList.SelectedItem = _configuration.Themes.FirstOrDefault(x => x.Id == selectedTheme);
        LibraryThemeCombo.SelectedItem = ThemesList.SelectedItem ?? _configuration.Themes.FirstOrDefault();
    }

    private void MainWindow_SourceInitialized(object? sender, EventArgs e)
    {
        _hotkey = new HotkeyManager(new WindowInteropHelper(this).Handle);
        _hotkey.Pressed += (_, _) => TogglePause();
        if (!_hotkey.Register(_configuration.Settings.PauseHotkey))
        {
            HotkeyStatusText.Text = "The selected hotkey is already used by another app.";
        }
    }

    private void CreateTrayIcon()
    {
        if (!string.IsNullOrWhiteSpace(Environment.ProcessPath))
        {
            _trayIconImage = System.Drawing.Icon.ExtractAssociatedIcon(Environment.ProcessPath);
        }
        _trayIcon = new System.Windows.Forms.NotifyIcon
        {
            Icon = _trayIconImage ?? System.Drawing.SystemIcons.Application,
            Text = "HoloMouse — no matching profile",
            Visible = true
        };
        _trayIcon.DoubleClick += (_, _) => ShowFromTray();
        RebuildTrayMenu();
    }

    private void RebuildTrayMenu()
    {
        if (_trayIcon is null)
        {
            return;
        }

        var menu = new System.Windows.Forms.ContextMenuStrip();
        menu.Items.Add("Open HoloMouse", null, (_, _) => Dispatcher.BeginInvoke(ShowFromTray));
        menu.Items.Add(_overlay.IsPaused ? "Resume overlay" : "Pause overlay", null,
            (_, _) => Dispatcher.BeginInvoke(TogglePause));
        var activeItem = new System.Windows.Forms.ToolStripMenuItem(
            _activeProfile is null ? "Active: none" : $"Active: {_activeProfile}")
        {
            Enabled = false
        };
        menu.Items.Add(activeItem);
        menu.Items.Add(new System.Windows.Forms.ToolStripSeparator());
        var startup = new System.Windows.Forms.ToolStripMenuItem("Start with Windows")
        {
            Checked = StartupManager.IsEnabled(),
            CheckOnClick = true
        };
        startup.Click += (_, _) => Dispatcher.BeginInvoke(() =>
        {
            SetStartup(startup.Checked);
            SaveConfiguration("Startup setting saved");
        });
        menu.Items.Add(startup);
        menu.Items.Add(new System.Windows.Forms.ToolStripSeparator());
        menu.Items.Add("Exit", null, (_, _) => Dispatcher.BeginInvoke(RequestExit));
        var previous = _trayIcon.ContextMenuStrip;
        _trayIcon.ContextMenuStrip = menu;
        previous?.Dispose();
    }

    private void ShowFromTray()
    {
        Show();
        WindowState = WindowState.Normal;
        Activate();
    }

    private void MainWindow_Closing(object? sender, CancelEventArgs e)
    {
        if (!_isExiting)
        {
            e.Cancel = true;
            Hide();
        }
    }

    private void RequestExit()
    {
        _isExiting = true;
        ExitRequested?.Invoke(this, EventArgs.Empty);
    }

    private void Overlay_ActiveProfileChanged(object? sender, string? profile)
    {
        Dispatcher.BeginInvoke(() =>
        {
            _activeProfile = profile;
            ActiveProfileText.Text = profile is null ? "No matching profile" : $"Active · {profile}";
            if (_trayIcon is not null)
            {
                _trayIcon.Text = profile is null ? "HoloMouse — no matching profile" : $"HoloMouse — {profile}";
            }
            RebuildTrayMenu();
        });
    }

    private void NavigationList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (ProfilesPage is null || NavigationList.SelectedItem is not ListBoxItem item)
        {
            return;
        }
        var selected = item.Tag?.ToString();
        ProfilesPage.Visibility = selected == "Profiles" ? Visibility.Visible : Visibility.Collapsed;
        DesignerPage.Visibility = selected == "Designer" ? Visibility.Visible : Visibility.Collapsed;
        LibraryPage.Visibility = selected == "Library" ? Visibility.Visible : Visibility.Collapsed;
        SettingsPage.Visibility = selected == "Settings" ? Visibility.Visible : Visibility.Collapsed;
        SafetyPage.Visibility = selected == "Safety" ? Visibility.Visible : Visibility.Collapsed;
    }

    private void PauseButton_Click(object sender, RoutedEventArgs e) => TogglePause();

    private void TogglePause()
    {
        _overlay.TogglePaused();
        PauseButton.Content = _overlay.IsPaused ? "Resume" : "Pause";
        SaveStatusText.Text = _overlay.IsPaused ? "Overlay paused" : "Overlay active";
        RebuildTrayMenu();
    }

    private void ProfilesList_SelectionChanged(object sender, SelectionChangedEventArgs e) => LoadSelectedProfile();

    private void LoadSelectedProfile()
    {
        _loadingControls = true;
        var profile = ProfilesList.SelectedItem as CursorProfile;
        ProfileEditor.IsEnabled = profile is not null;
        ProfileNameBox.Text = profile?.Name ?? string.Empty;
        ProfileEnabledCheck.IsChecked = profile?.Enabled ?? false;
        ProfileModeCombo.SelectedItem = profile is null
            ? null
            : DisplayModeOptions.First(x => x.Mode == profile.DisplayMode);
        ProfileThemeCombo.SelectedItem = profile is null
            ? null
            : _configuration.Themes.FirstOrDefault(x => x.Id == profile.ThemeId);
        TargetsList.ItemsSource = null;
        TargetsList.ItemsSource = profile?.Targets;
        _loadingControls = false;
        UpdateDisplayModeHelp();
    }

    private void ProfileControl_Changed(object sender, RoutedEventArgs e)
    {
        if (_loadingControls || ProfilesList.SelectedItem is not CursorProfile profile)
        {
            return;
        }
        ApplyProfileControls(profile);
        UpdateDisplayModeHelp();
        SaveConfiguration("Profile saved");
        ProfilesList.Items.Refresh();
    }

    private void ApplyProfileControls(CursorProfile profile)
    {
        profile.Name = string.IsNullOrWhiteSpace(ProfileNameBox.Text) ? "Unnamed profile" : ProfileNameBox.Text.Trim();
        profile.Enabled = ProfileEnabledCheck.IsChecked == true;
        if (ProfileModeCombo.SelectedItem is DisplayModeOption option)
        {
            profile.DisplayMode = option.Mode;
        }
        if (ProfileThemeCombo.SelectedItem is CursorTheme theme)
        {
            profile.ThemeId = theme.Id;
        }
    }

    private void SaveProfile_Click(object sender, RoutedEventArgs e)
    {
        if (ProfilesList.SelectedItem is not CursorProfile profile)
        {
            return;
        }
        ApplyProfileControls(profile);
        ProfilesList.Items.Refresh();
        SaveConfiguration("Profile saved");
    }

    private void AddProfile_Click(object sender, RoutedEventArgs e)
    {
        var theme = _configuration.Themes.FirstOrDefault(candidate =>
            string.Equals(candidate.Name, "Aurora Glow Circle", StringComparison.OrdinalIgnoreCase) &&
            string.Equals(candidate.Author, "HoloMouse", StringComparison.OrdinalIgnoreCase))
            ?? _configuration.Themes.First();
        var profile = new CursorProfile
        {
            Name = "New profile",
            ThemeId = theme.Id,
            DisplayMode = CursorDisplayMode.HaloAssist
        };
        _configuration.Profiles.Add(profile);
        RefreshCollections();
        ProfilesList.SelectedItem = profile;
        SaveConfiguration("Profile added");
    }

    private void DeleteProfile_Click(object sender, RoutedEventArgs e)
    {
        if (ProfilesList.SelectedItem is not CursorProfile profile)
        {
            return;
        }
        if (MessageBox.Show($"Delete profile '{profile.Name}'?", "HoloMouse", MessageBoxButton.YesNo,
                MessageBoxImage.Question) != MessageBoxResult.Yes)
        {
            return;
        }
        _configuration.Profiles.Remove(profile);
        RefreshCollections();
        ProfilesList.SelectedIndex = _configuration.Profiles.Count > 0 ? 0 : -1;
        SaveConfiguration("Profile deleted");
    }

    private async void CaptureTarget_Click(object sender, RoutedEventArgs e)
    {
        if (ProfilesList.SelectedItem is not CursorProfile profile)
        {
            return;
        }
        SaveStatusText.Text = "Switch to the target app now…";
        Hide();
        await Task.Delay(3000);
        var app = NativeMethods.GetForegroundApplication();
        ShowFromTray();
        if (app is null)
        {
            MessageBox.Show("No foreground application could be captured.", "HoloMouse", MessageBoxButton.OK,
                MessageBoxImage.Warning);
            return;
        }
        AssignTarget(profile, new TargetRule { ExecutableName = app.ExecutableName, FullPath = app.FullPath });
    }

    private void BrowseTarget_Click(object sender, RoutedEventArgs e)
    {
        if (ProfilesList.SelectedItem is not CursorProfile profile)
        {
            return;
        }
        var dialog = new OpenFileDialog { Filter = "Windows applications (*.exe)|*.exe", CheckFileExists = true };
        if (dialog.ShowDialog(this) == true)
        {
            AssignTarget(profile, new TargetRule
            {
                ExecutableName = Path.GetFileName(dialog.FileName),
                FullPath = dialog.FileName
            });
        }
    }

    private void AssignTarget(CursorProfile profile, TargetRule target)
    {
        var owner = ProfileMatcher.FindOwner(_configuration, target);
        if (owner is not null && owner.Id != profile.Id &&
            MessageBox.Show($"{target.ExecutableName} belongs to '{owner.Name}'. Move it to '{profile.Name}'?",
                "Reassign application", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
        {
            return;
        }
        ProfileMatcher.AssignTarget(_configuration, profile.Id, target);
        TargetsList.ItemsSource = null;
        TargetsList.ItemsSource = profile.Targets;
        SaveConfiguration($"Assigned {target.ExecutableName}");
    }

    private void RemoveTarget_Click(object sender, RoutedEventArgs e)
    {
        if (ProfilesList.SelectedItem is CursorProfile profile && TargetsList.SelectedItem is TargetRule target)
        {
            profile.Targets.Remove(target);
            TargetsList.ItemsSource = null;
            TargetsList.ItemsSource = profile.Targets;
            SaveConfiguration("Application removed from profile");
        }
    }

    private void ThemesList_SelectionChanged(object sender, SelectionChangedEventArgs e) => LoadSelectedTheme();

    private void LoadSelectedTheme()
    {
        _loadingControls = true;
        var theme = ThemesList.SelectedItem as CursorTheme;
        ThemeEditor.IsEnabled = theme is not null;
        ThemeNameBox.Text = theme?.Name ?? string.Empty;
        ThemeShapeCombo.SelectedItem = theme?.Shape;
        SizeSlider.Value = theme?.Size ?? 52;
        HotspotXSlider.Value = theme?.HotspotX ?? 0.5;
        HotspotYSlider.Value = theme?.HotspotY ?? 0.5;
        FillColorBox.Text = theme?.FillColor ?? "#FFFFFFFF";
        OutlineColorBox.Text = theme?.OutlineColor ?? "#FF030712";
        OutlineSlider.Value = theme?.OutlineWidth ?? 3;
        OutlineEnabledCheck.IsChecked = (theme?.OutlineWidth ?? 3) > 0;
        OutlineSlider.IsEnabled = OutlineEnabledCheck.IsChecked == true;
        UpdateOutlineWidthLabel();
        GlowColorBox.Text = theme?.GlowColor ?? "#FF00E5FF";
        UpdateColorSwatches();
        GlowRadiusSlider.Value = theme?.GlowRadius ?? 10;
        GlowIntensitySlider.Value = theme?.GlowIntensity ?? 0.8;
        HueCycleCheck.IsChecked = theme?.HueCycleEnabled ?? false;
        HueSpeedSlider.Value = theme?.HueSpeed ?? 0.15;
        PulseCheck.IsChecked = theme?.PulseEnabled ?? false;
        PulseSpeedSlider.Value = theme?.PulseSpeed ?? 1.5;
        TrailLengthSlider.Value = theme?.TrailLength ?? 0;
        TrailDurationSlider.Value = theme?.TrailDurationMs ?? 0;
        DesignerPreview.Theme = theme;
        _loadingControls = false;
        UpdateLiveMousePreview();
    }

    private void ThemeControl_Changed(object sender, RoutedEventArgs e)
    {
        if (_loadingControls || ThemesList.SelectedItem is not CursorTheme theme)
        {
            return;
        }
        ApplyThemeControls(theme);
        UpdateOutlineWidthLabel();
        DesignerPreview.Theme = null;
        DesignerPreview.Theme = theme;
        ThemesList.Items.Refresh();
        if (LiveMousePreviewToggle.IsChecked == true)
        {
            UpdateLiveMousePreview();
            SaveStatusText.Text = "Previewing design changes on the live mouse; save the design to keep them.";
        }
        else
        {
            SaveStatusText.Text = "Design changed; save it to update the live mouse.";
        }
    }

    private void LiveMousePreviewToggle_Click(object sender, RoutedEventArgs e)
    {
        if (LiveMousePreviewToggle.IsChecked == true)
        {
            UpdateLiveMousePreview();
            SaveStatusText.Text = "Live mouse preview is on; the selected design will follow the mouse while you edit.";
        }
        else
        {
            _overlay.SetDesignerPreview(null, CursorDisplayMode.Replacement);
            _overlay.UpdateConfiguration(_store.Clone(_savedConfiguration));
            SaveStatusText.Text = "Live mouse preview is off; restored the latest saved design.";
        }
    }

    private void UpdateLiveMousePreview()
    {
        if (LiveMousePreviewToggle.IsChecked != true || ThemesList.SelectedItem is not CursorTheme theme)
        {
            return;
        }

        var mode = PreviewModeCombo.SelectedItem is DisplayModeOption option
            ? option.Mode
            : CursorDisplayMode.Replacement;
        _overlay.SetDesignerPreview(theme, mode);
    }

    private void HotspotSlider_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (ReferenceEquals(sender, HotspotXSlider))
        {
            HotspotXSlider.Value = 0.5;
        }
        else if (ReferenceEquals(sender, HotspotYSlider))
        {
            HotspotYSlider.Value = 0.5;
        }

        e.Handled = true;
    }

    private void ApplyThemeControls(CursorTheme theme)
    {
        theme.Name = string.IsNullOrWhiteSpace(ThemeNameBox.Text) ? "Unnamed design" : ThemeNameBox.Text.Trim();
        if (ThemeShapeCombo.SelectedItem is CursorShape shape)
        {
            theme.Shape = shape;
        }
        theme.Size = SizeSlider.Value;
        theme.HotspotX = HotspotXSlider.Value;
        theme.HotspotY = HotspotYSlider.Value;
        theme.FillColor = FillColorBox.Text.Trim();
        theme.OutlineColor = OutlineColorBox.Text.Trim();
        theme.OutlineWidth = OutlineEnabledCheck.IsChecked == true ? OutlineSlider.Value : 0;
        theme.GlowColor = GlowColorBox.Text.Trim();
        theme.GlowRadius = GlowRadiusSlider.Value;
        theme.GlowIntensity = GlowIntensitySlider.Value;
        theme.HueCycleEnabled = HueCycleCheck.IsChecked == true;
        theme.HueSpeed = HueSpeedSlider.Value;
        theme.PulseEnabled = PulseCheck.IsChecked == true;
        theme.PulseSpeed = PulseSpeedSlider.Value;
        theme.TrailLength = (int)Math.Round(TrailLengthSlider.Value);
        theme.TrailDurationMs = (int)Math.Round(TrailDurationSlider.Value);
        theme.Clamp();
    }

    private void OutlineEnabledCheck_Click(object sender, RoutedEventArgs e)
    {
        if (_loadingControls)
        {
            return;
        }

        OutlineSlider.IsEnabled = OutlineEnabledCheck.IsChecked == true;
        if (OutlineEnabledCheck.IsChecked == true && OutlineSlider.Value <= 0)
        {
            OutlineSlider.Value = 3;
        }
        else if (OutlineEnabledCheck.IsChecked != true)
        {
            OutlineSlider.Value = 0;
        }
        ThemeControl_Changed(sender, e);
    }

    private void UpdateOutlineWidthLabel()
    {
        if (OutlineWidthValueText is null)
        {
            return;
        }
        OutlineWidthValueText.Text = OutlineEnabledCheck.IsChecked == true
            ? $"{OutlineSlider.Value:0.0} px"
            : "Off";
    }

    private void ChooseColor_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not System.Windows.Controls.Button { Tag: string target })
        {
            return;
        }

        using var dialog = new System.Windows.Forms.ColorDialog
        {
            AnyColor = true,
            FullOpen = true
        };
        try
        {
            var current = (System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(GetColorBox(target).Text)!;
            dialog.Color = System.Drawing.Color.FromArgb(current.A, current.R, current.G, current.B);
        }
        catch (Exception ex) when (ex is FormatException or NotSupportedException)
        {
            dialog.Color = System.Drawing.Color.White;
        }
        var owner = new DialogOwner(new WindowInteropHelper(this).Handle);
        if (dialog.ShowDialog(owner) == System.Windows.Forms.DialogResult.OK)
        {
            SetColor(target, $"#FF{dialog.Color.R:X2}{dialog.Color.G:X2}{dialog.Color.B:X2}");
        }
    }

    private void SetColor(string target, string color)
    {
        GetColorBox(target).Text = color;
        UpdateColorSwatches();
        ThemeControl_Changed(this, new RoutedEventArgs());
    }

    private void UpdateColorSwatches()
    {
        UpdateColorSwatch(FillColorSwatch, FillColorBox.Text);
        UpdateColorSwatch(OutlineColorSwatch, OutlineColorBox.Text);
        UpdateColorSwatch(GlowColorSwatch, GlowColorBox.Text);
    }

    private static void UpdateColorSwatch(Border swatch, string color)
    {
        try
        {
            var value = (System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(color)!;
            swatch.Background = new System.Windows.Media.SolidColorBrush(value);
            swatch.ToolTip = color;
        }
        catch (Exception ex) when (ex is FormatException or NotSupportedException)
        {
            swatch.Background = System.Windows.Media.Brushes.Transparent;
            swatch.ToolTip = "Invalid color";
        }
    }

    private void UpdateDisplayModeHelp()
    {
        ProfileModeHelpText.Text = ProfileModeCombo.SelectedItem is DisplayModeOption { Mode: CursorDisplayMode.Replacement }
            ? "League's original cursor may remain visible."
            : "Recommended for League: adds a contrast ring to its cursor.";
    }

    private System.Windows.Controls.TextBox GetColorBox(string target) => target switch
    {
        "Fill" => FillColorBox,
        "Outline" => OutlineColorBox,
        _ => GlowColorBox
    };

    private void SaveTheme_Click(object sender, RoutedEventArgs e)
    {
        if (ThemesList.SelectedItem is CursorTheme theme)
        {
            ApplyThemeControls(theme);
            SaveConfiguration("Cursor design saved");
            RefreshCollections();
            ThemesList.SelectedItem = theme;
        }
    }

    private void DuplicateTheme_Click(object sender, RoutedEventArgs e)
    {
        if (ThemesList.SelectedItem is not CursorTheme selected)
        {
            return;
        }
        var copy = selected.Clone();
        copy.Id = Guid.NewGuid();
        copy.Name += " Copy";
        _configuration.Themes.Add(copy);
        RefreshCollections();
        ThemesList.SelectedItem = copy;
        SaveConfiguration("Cursor design duplicated");
    }

    private void DeleteTheme_Click(object sender, RoutedEventArgs e)
    {
        if (ThemesList.SelectedItem is not CursorTheme theme)
        {
            return;
        }
        if (_configuration.Themes.Count == 1)
        {
            MessageBox.Show("HoloMouse needs at least one cursor design.", "HoloMouse");
            return;
        }
        var usedBy = _configuration.Profiles.Where(x => x.ThemeId == theme.Id).ToList();
        if (usedBy.Count > 0)
        {
            MessageBox.Show("This design is assigned to a profile. Choose another design there first.", "HoloMouse",
                MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }
        _configuration.Themes.Remove(theme);
        RefreshCollections();
        ThemesList.SelectedIndex = 0;
        SaveConfiguration("Cursor design deleted");
    }

    private void PreviewModeCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (PreviewModeCombo.SelectedItem is DisplayModeOption option)
        {
            DesignerPreview.DisplayMode = option.Mode;
            UpdateLiveMousePreview();
        }
    }

    private void ImportCursor_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Filter = "Cursor files|*.png;*.cur;*.ani;*.osk;*.zip;*.holocursor|All files|*.*",
            CheckFileExists = true
        };
        if (dialog.ShowDialog(this) != true)
        {
            return;
        }
        try
        {
            var theme = _importService.Import(dialog.FileName);
            _configuration.Themes.Add(theme);
            RefreshCollections();
            ThemesList.SelectedItem = theme;
            LibraryThemeCombo.SelectedItem = theme;
            SaveConfiguration($"Imported {theme.Name}");
            NavigationList.SelectedIndex = 1;
        }
        catch (Exception ex) when (ex is InvalidDataException or IOException or UnauthorizedAccessException)
        {
            MessageBox.Show(ex.Message, "Cursor import failed", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void ExportCursor_Click(object sender, RoutedEventArgs e)
    {
        if (LibraryThemeCombo.SelectedItem is not CursorTheme theme)
        {
            return;
        }
        var dialog = new SaveFileDialog
        {
            Filter = "HoloMouse cursor pack (*.holocursor)|*.holocursor",
            FileName = theme.Name + ".holocursor"
        };
        if (dialog.ShowDialog(this) != true)
        {
            return;
        }
        try
        {
            _importService.Export(theme, dialog.FileName);
            SaveStatusText.Text = $"Exported {theme.Name}";
        }
        catch (Exception ex) when (ex is InvalidOperationException or IOException)
        {
            MessageBox.Show(ex.Message, "Cursor export failed", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void SettingsControl_Changed(object sender, RoutedEventArgs e)
    {
        if (_loadingControls)
        {
            return;
        }
        _configuration.Settings.StartMinimized = StartMinimizedCheck.IsChecked == true;
        _configuration.Settings.HideWhenSystemCursorHidden = HideCursorHiddenCheck.IsChecked == true;
        _configuration.Settings.LowLatencyTracking = LowLatencyTrackingCheck.IsChecked == true;
        SetStartup(StartWithWindowsCheck.IsChecked == true);
        SaveConfiguration("Settings saved");
    }

    private void SetStartup(bool enabled)
    {
        try
        {
            StartupManager.SetEnabled(enabled);
            _configuration.Settings.StartWithWindows = enabled;
            StartWithWindowsCheck.IsChecked = enabled;
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or InvalidOperationException)
        {
            StartWithWindowsCheck.IsChecked = StartupManager.IsEnabled();
            MessageBox.Show(ex.Message, "Could not update startup", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void HotkeyBox_PreviewKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        e.Handled = true;
        var key = e.Key == Key.System ? e.SystemKey : e.Key;
        if (key is Key.LeftAlt or Key.RightAlt or Key.LeftCtrl or Key.RightCtrl or Key.LeftShift or Key.RightShift or Key.LWin or Key.RWin)
        {
            return;
        }
        uint modifiers = 0;
        if ((Keyboard.Modifiers & ModifierKeys.Alt) != 0) modifiers |= 0x0001;
        if ((Keyboard.Modifiers & ModifierKeys.Control) != 0) modifiers |= 0x0002;
        if ((Keyboard.Modifiers & ModifierKeys.Shift) != 0) modifiers |= 0x0004;
        if ((Keyboard.Modifiers & ModifierKeys.Windows) != 0) modifiers |= 0x0008;
        if (modifiers == 0 || key == Key.None)
        {
            HotkeyStatusText.Text = "Hold at least one modifier while pressing the key.";
            return;
        }

        var gesture = new HotkeyGesture
        {
            VirtualKey = KeyInterop.VirtualKeyFromKey(key),
            Modifiers = modifiers
        };
        if (_hotkey?.Register(gesture) != true)
        {
            HotkeyStatusText.Text = "That hotkey is already registered by another application.";
            _hotkey?.Register(_configuration.Settings.PauseHotkey);
            return;
        }
        _configuration.Settings.PauseHotkey = gesture;
        HotkeyBox.Text = FormatHotkey(gesture);
        HotkeyStatusText.Text = "Hotkey registered.";
        SaveConfiguration("Pause hotkey saved");
    }

    private static string FormatHotkey(HotkeyGesture gesture)
    {
        var parts = new List<string>();
        if ((gesture.Modifiers & 0x0002) != 0) parts.Add("Ctrl");
        if ((gesture.Modifiers & 0x0001) != 0) parts.Add("Alt");
        if ((gesture.Modifiers & 0x0004) != 0) parts.Add("Shift");
        if ((gesture.Modifiers & 0x0008) != 0) parts.Add("Win");
        parts.Add(KeyInterop.KeyFromVirtualKey(gesture.VirtualKey).ToString());
        return string.Join(" + ", parts);
    }

    private void SaveConfiguration(string status)
    {
        try
        {
            _store.Save(_configuration);
            _savedConfiguration = _store.Clone(_configuration);
            _overlay.UpdateConfiguration(_store.Clone(_savedConfiguration));
            SaveStatusText.Text = status;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            SaveStatusText.Text = "Could not save configuration";
            MessageBox.Show(ex.Message, "HoloMouse", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }
        _disposed = true;
        _hotkey?.Dispose();
        _overlay.Dispose();
        if (_trayIcon is not null)
        {
            _trayIcon.Visible = false;
            _trayIcon.Dispose();
        }
        _trayIconImage?.Dispose();
    }

    private sealed class DialogOwner(nint handle) : System.Windows.Forms.IWin32Window
    {
        public nint Handle { get; } = handle;
    }

    private sealed record DisplayModeOption(CursorDisplayMode Mode, string Label);
}
