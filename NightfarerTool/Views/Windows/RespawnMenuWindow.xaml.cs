using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using NightfarerTool.Utilities;

namespace NightfarerTool.Views.Windows
{
    public enum RespawnChoice
    {
        None,
        RestartBossfight,
        RoundtableHold
    }

    public partial class RespawnMenuWindow : Window
    {
        private const int WhKeyboardLl = 13;
        private const int WmKeydown = 0x0100;
        private const int WmSyskeydown = 0x0104;

        private delegate IntPtr LowLevelKeyboardProc(int nCode, IntPtr wParam, IntPtr lParam);

        [StructLayout(LayoutKind.Sequential)]
        private struct KbdLlHookStruct
        {
            public uint VkCode;
            public uint ScanCode;
            public uint Flags;
            public uint Time;
            public IntPtr DwExtraInfo;
        }

        [DllImport("user32.dll", SetLastError = true)]
        private static extern IntPtr SetWindowsHookEx(int idHook, LowLevelKeyboardProc lpfn, IntPtr hMod, uint dwThreadId);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool UnhookWindowsHookEx(IntPtr hhk);

        [DllImport("user32.dll")]
        private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

        private static readonly Brush SelectedBg = new SolidColorBrush(Color.FromRgb(0x28, 0x1F, 0x16));
        private static readonly Brush UnselectedBg = new SolidColorBrush(Color.FromRgb(0x1A, 0x1A, 0x1E));
        private static readonly Brush SelectedBorder = new SolidColorBrush(Color.FromRgb(0xD4, 0xB4, 0x6A));
        private static readonly Brush UnselectedBorder = new SolidColorBrush(Color.FromRgb(0x55, 0x4B, 0x38));

        private readonly LowLevelKeyboardProc _kbProc;
        private IntPtr _kbHook = IntPtr.Zero;
        private int _selectedIndex;
        public RespawnChoice Choice { get; private set; } = RespawnChoice.None;

        public RespawnMenuWindow()
        {
            InitializeComponent();
            _kbProc = KeyboardHookCallback;
            UpdateSelection();
            Loaded += OnLoaded;
            Closed += OnClosed;
        }

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            // Release game cursor lock and force foreground focus onto the overlay
            User32.ClipCursor(IntPtr.Zero);
            var hwnd = new WindowInteropHelper(this).Handle;
            var fgHwnd = User32.GetForegroundWindow();
            uint fgThread = (uint)User32.GetWindowThreadProcessId(fgHwnd, out _);
            uint curThread = User32.GetCurrentThreadId();
            if (fgThread != 0 && fgThread != curThread)
            {
                User32.AttachThreadInput(curThread, fgThread, true);
                User32.SetForegroundWindow(hwnd);
                Activate();
                User32.AttachThreadInput(curThread, fgThread, false);
            }
            else
            {
                User32.SetForegroundWindow(hwnd);
                Activate();
            }

            _kbHook = SetWindowsHookEx(WhKeyboardLl, _kbProc, IntPtr.Zero, 0);
        }

        private void OnClosed(object? sender, EventArgs e)
        {
            if (_kbHook != IntPtr.Zero)
            {
                UnhookWindowsHookEx(_kbHook);
                _kbHook = IntPtr.Zero;
            }
        }

        private IntPtr KeyboardHookCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0)
            {
                int msg = wParam.ToInt32();
                if (msg == WmKeydown || msg == WmSyskeydown)
                {
                    var kb = Marshal.PtrToStructure<KbdLlHookStruct>(lParam);
                    uint vk = kb.VkCode;
                    switch (vk)
                    {
                        case 0x25: // Left
                        case 0x41: // A
                            Dispatcher.BeginInvoke(() => { _selectedIndex = 0; UpdateSelection(); });
                            return (IntPtr)1;
                        case 0x27: // Right
                        case 0x44: // D
                            Dispatcher.BeginInvoke(() => { _selectedIndex = 1; UpdateSelection(); });
                            return (IntPtr)1;
                        case 0x0D: // Enter
                        case 0x20: // Space
                        case 0x45: // E
                            Dispatcher.BeginInvoke(() =>
                                Confirm(_selectedIndex == 0 ? RespawnChoice.RestartBossfight : RespawnChoice.RoundtableHold));
                            return (IntPtr)1;
                    }
                }
            }

            return CallNextHookEx(_kbHook, nCode, wParam, lParam);
        }

        private void UpdateSelection()
        {
            bool restartSelected = _selectedIndex == 0;

            RestartOption.Background = restartSelected ? SelectedBg : UnselectedBg;
            RestartOption.BorderBrush = restartSelected ? SelectedBorder : UnselectedBorder;
            RestartOption.BorderThickness = new Thickness(restartSelected ? 1.5 : 1);

            RoundtableOption.Background = !restartSelected ? SelectedBg : UnselectedBg;
            RoundtableOption.BorderBrush = !restartSelected ? SelectedBorder : UnselectedBorder;
            RoundtableOption.BorderThickness = new Thickness(!restartSelected ? 1.5 : 1);
        }

        private void Confirm(RespawnChoice choice)
        {
            Choice = choice;
            Close();
        }

        private void RestartOption_MouseEnter(object sender, MouseEventArgs e)
        {
            _selectedIndex = 0;
            UpdateSelection();
        }

        private void RoundtableOption_MouseEnter(object sender, MouseEventArgs e)
        {
            _selectedIndex = 1;
            UpdateSelection();
        }

        private void RestartOption_Click(object sender, MouseButtonEventArgs e) =>
            Confirm(RespawnChoice.RestartBossfight);

        private void RoundtableOption_Click(object sender, MouseButtonEventArgs e) =>
            Confirm(RespawnChoice.RoundtableHold);

        private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            switch (e.Key)
            {
                case Key.Left:
                case Key.A:
                    _selectedIndex = 0;
                    UpdateSelection();
                    e.Handled = true;
                    break;
                case Key.Right:
                case Key.D:
                    _selectedIndex = 1;
                    UpdateSelection();
                    e.Handled = true;
                    break;
                case Key.Enter:
                case Key.Space:
                case Key.E:
                    Confirm(_selectedIndex == 0 ? RespawnChoice.RestartBossfight : RespawnChoice.RoundtableHold);
                    e.Handled = true;
                    break;
            }
        }
    }
}
