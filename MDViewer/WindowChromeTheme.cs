using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;

namespace it.carpanese.utilities.MDViewer
{
    internal static class WindowChromeTheme
    {
        private const int UseImmersiveDarkMode = 20;
        private const int UseImmersiveDarkModeLegacy = 19;
        private const int DwmBorderColor = 34;
        private const int DwmCaptionColor = 35;
        private const int DwmTextColor = 36;
        private const int DwmDefaultColor = -1;

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr window, int attribute, ref int value, int size);

        internal static void Attach(Window window)
        {
            window.SourceInitialized += (sender, e) => Apply(window, ThemeManager.Instance.IsDarkTheme);
        }

        internal static void Apply(Window window, bool isDarkTheme)
        {
            IntPtr handle = new WindowInteropHelper(window).Handle;
            if (handle == IntPtr.Zero)
                return;

            bool useAppColors = !SystemParameters.HighContrast;
            int darkMode = useAppColors && isDarkTheme ? 1 : 0;
            if (DwmSetWindowAttribute(handle, UseImmersiveDarkMode, ref darkMode, sizeof(int)) < 0)
                DwmSetWindowAttribute(handle, UseImmersiveDarkModeLegacy, ref darkMode, sizeof(int));

            // Older Windows builds leave these attributes at their native defaults.
            SetColor(handle, DwmCaptionColor, useAppColors ? window.TryFindResource("ToolbarBackground") : null);
            SetColor(handle, DwmBorderColor, useAppColors ? window.TryFindResource("BorderColor") : null);
            SetColor(handle, DwmTextColor, useAppColors ? window.TryFindResource("TextForeground") : null);
        }

        private static void SetColor(IntPtr handle, int attribute, object resource)
        {
            int colorRef = DwmDefaultColor;
            if (resource is SolidColorBrush brush)
            {
                var color = brush.Color;
                colorRef = color.R | (color.G << 8) | (color.B << 16);
            }

            DwmSetWindowAttribute(handle, attribute, ref colorRef, sizeof(int));
        }
    }
}
