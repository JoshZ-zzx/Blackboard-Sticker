using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Runtime.InteropServices;
using ZongziTEK_Blackboard_Sticker.Helpers;
using ZongziTEK_Blackboard_Sticker.Models;
using MessageBox = iNKORE.UI.WPF.Modern.Controls.MessageBox;

namespace ZongziTEK_Blackboard_Sticker.Pages.SettingsPages
{
    /// <summary>
    /// LookSettingsPage.xaml 的交互逻辑
    /// </summary>
    public partial class LookSettingsPage : Page
    {
        private readonly MainWindow mainWindow;
        private readonly Look look;
        private ComboBox ThemePicker => (ComboBox)ThemeCard.CardContent;
        private ComboBox ModePicker => (ComboBox)ModeCard.CardContent;
        private ComboBox MonitorPicker => (ComboBox)MonitorCard.CardContent;

        public LookSettingsPage()
        {
            InitializeComponent();

            mainWindow = (MainWindow)Application.Current.MainWindow;
            look = MainWindow.Settings.Look;
            var monitors = LoadMonitors();

            ScaleSlider.Value = look.WindowScaleMultiplier;
            ThemePicker.SelectedIndex = look.Theme;
            ModePicker.SelectedValue = look.LookMode;
            MonitorPicker.ItemsSource = monitors;
            MonitorPicker.SelectedIndex = monitors.Count == 0 ? -1 :
                look.TargetMonitor >= 0 && look.TargetMonitor < monitors.Count ? look.TargetMonitor : 0;
            LauncherSwitch.IsOn = look.ShowLauncher;
            ToggleSwitchIsWindowChromeDisabled.IsOn = look.IsWindowChromeDisabled;

            // Setting the initial selections also raises change events in WPF.
            ScaleSlider.ValueChanged += SliderWindowScaleMultiplier_ValueChanged;
            ThemePicker.SelectionChanged += ComboBoxTheme_SelectionChanged;
            ModePicker.SelectionChanged += ComboBoxLookMode_SelectionChanged;
            MonitorPicker.SelectionChanged += ComboBoxMonitor_SelectionChanged;
            LauncherSwitch.Toggled += LauncherSwitch_Toggled;
            ToggleSwitchIsWindowChromeDisabled.Toggled += ToggleSwitchIsWindowChromeDisabled_Toggled;
        }

        private void LauncherSwitch_Toggled(object sender, RoutedEventArgs e)
        {
            bool previous = look.ShowLauncher;
            if (LauncherSwitch.IsOn == previous) return;
            look.ShowLauncher = LauncherSwitch.IsOn;
            if (!MainWindow.TrySaveSettings())
            {
                look.ShowLauncher = previous;
                LauncherSwitch.IsOn = previous;
            }
            mainWindow.ApplyLauncherVisibility();
        }

        private static List<MonitorItem> LoadMonitors()
        {
            List<MonitorItem> monitors = new();
            List<WindowsHelper.RECT> monitorRects = new();
            WindowsHelper.EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, (IntPtr hMonitor, IntPtr hdcMonitor, ref WindowsHelper.RECT lprcMonitor, IntPtr dwData) =>
            {
                monitorRects.Add(lprcMonitor);
                return true;
            }, IntPtr.Zero);

            uint pathCount, modeCount;
            WindowsHelper.GetDisplayConfigBufferSizes(WindowsHelper.QDC_ONLY_ACTIVE_PATHS, out pathCount, out modeCount);
            var paths = new WindowsHelper.DISPLAYCONFIG_PATH_INFO[pathCount];
            var modes = new WindowsHelper.DISPLAYCONFIG_MODE_INFO[modeCount];
            if (WindowsHelper.QueryDisplayConfig(WindowsHelper.QDC_ONLY_ACTIVE_PATHS, ref pathCount, paths, ref modeCount, modes, IntPtr.Zero) != 0)
                pathCount = 0;

            for (int i = 0; i < monitorRects.Count; i++)
            {
                string name = $"屏幕 {i + 1}：";
                if (i < pathCount)
                {
                    var targetName = new WindowsHelper.DISPLAYCONFIG_TARGET_DEVICE_NAME();
                    targetName.header.size = (uint)Marshal.SizeOf(typeof(WindowsHelper.DISPLAYCONFIG_TARGET_DEVICE_NAME));
                    targetName.header.adapterId = paths[i].targetInfo.adapterId;
                    targetName.header.id = paths[i].targetInfo.id;
                    targetName.header.type = WindowsHelper.DISPLAYCONFIG_DEVICE_INFO_GET_TARGET_NAME;
                    if (WindowsHelper.DisplayConfigGetDeviceInfo(ref targetName) == 0)
                    {
                        name += targetName.monitorFriendlyDeviceName;
                    }
                }
                var rect = monitorRects[i];
                monitors.Add(new MonitorItem { Name = $"{name} ({rect.Right - rect.Left}*{rect.Bottom - rect.Top})" });
            }
            return monitors;
        }

        private sealed class MonitorItem
        {
            public string Name { get; set; }
        }

        private void ComboBoxMonitor_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            int index = MonitorPicker.SelectedIndex;
            if (index < 0 || index == look.TargetMonitor) return;
            look.TargetMonitor = index;
            MainWindow.SaveSettings();
            mainWindow.UpdateWindowBounds();
        }

        private void ComboBoxTheme_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            int theme = ThemePicker.SelectedIndex;
            if (theme < 0 || theme == look.Theme) return;
            look.Theme = theme;
            MainWindow.SaveSettings();
            mainWindow.SetTheme();
        }

        private void ComboBoxLookMode_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!(ModePicker.SelectedValue is int mode) || mode == look.LookMode) return;
            look.LookMode = mode;
            MainWindow.SaveSettings();
            mainWindow.SwitchLookMode(mode);
        }

        private void SliderWindowScaleMultiplier_ValueChanged(object sender, RoutedEventArgs e)
        {
            double scale = ScaleSlider.Value;
            if (scale == look.WindowScaleMultiplier) return;
            look.WindowScaleMultiplier = scale;
            MainWindow.SaveSettings();
            mainWindow.SetWindowScaleTransform(scale);
        }

        private void ToggleSwitchIsWindowChromeDisabled_Toggled(object sender, RoutedEventArgs e)
        {
            bool disabled = ToggleSwitchIsWindowChromeDisabled.IsOn;
            if (disabled == look.IsWindowChromeDisabled) return;
            look.IsWindowChromeDisabled = disabled;
            MainWindow.SaveSettings();
            if (disabled != mainWindow.AllowsTransparency)
                MessageBox.Show("此更改需重启黑板贴后生效", "ZongziTEK 黑板贴", MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }
}
