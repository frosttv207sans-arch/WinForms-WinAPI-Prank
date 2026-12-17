using System;
using System.Diagnostics;
using System.IO;
using System.Media;
using System.Reflection; 
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace WindowsFormsApp5
{
    public partial class Prank_WinForm : Form
    {
        private SoundPlayer player;

        public Prank_WinForm()
        {
            InitializeComponent();
        }

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        private static extern int SystemParametersInfo(int uAction, int uParam, string lpvParam, int fuWinIni);

        // Для скрытия иконок рабочего стола
        [DllImport("user32.dll", SetLastError = true)]
        private static extern IntPtr FindWindow(string lpClassName, string lpWindowName);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern IntPtr FindWindowEx(IntPtr hwndParent, IntPtr hwndChildAfter, string lpszClass, string lpszWindow);

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        private static extern IntPtr SendMessage(IntPtr hWnd, uint Msg, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool IsWindowVisible(IntPtr hWnd);

        // Для зацикленного звука (работает и для mp3, и для любых wav)
        [DllImport("winmm.dll")]
        private static extern long mciSendString(string strCommand, StringBuilder strReturn, int iReturnLength, IntPtr hwndCallback);

        private const uint WM_COMMAND = 0x0111;
        private const int TOGGLE_DESKTOP_ICONS = 0x7402;

        private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

        [DllImport("user32.dll")]
        private static extern bool EnumWindows(EnumWindowsProc enumProc, IntPtr lParam);

        private void HideDesktopIcons()
        {
            IntPtr hShellViewWin = IntPtr.Zero;

            // Перебираем абсолютно все окна в системе, чтобы гарантированно найти рабочий стол
            EnumWindows((hwnd, lParam) =>
            {
                IntPtr view = FindWindowEx(hwnd, IntPtr.Zero, "SHELLDLL_DefView", null);
                if (view != IntPtr.Zero)
                {
                    hShellViewWin = view;
                    return false; // Нашли, останавливаем поиск
                }
                return true; // Ищем дальше
            }, IntPtr.Zero);

            if (hShellViewWin != IntPtr.Zero)
            {
                IntPtr hListView = FindWindowEx(hShellViewWin, IntPtr.Zero, "SysListView32", "FolderView");

                // Проверяем, что иконки сейчас видны, и скрываем их
                if (hListView != IntPtr.Zero && IsWindowVisible(hListView))
                {
                    SendMessage(hShellViewWin, WM_COMMAND, (IntPtr)TOGGLE_DESKTOP_ICONS, IntPtr.Zero);
                }
            }
        }

        private string ExtractResourceByExtension(string extension, string outFileName)
        {
            string tempPath = Path.Combine(Path.GetTempPath(), outFileName);
            Assembly assembly = Assembly.GetExecutingAssembly();

            // Ищем любой вшитый файл с нужным расширением (.jpg или .wav)
            string resourceName = Array.Find(
                assembly.GetManifestResourceNames(),
                r => r.EndsWith(extension, StringComparison.OrdinalIgnoreCase));

            if (resourceName != null)
            {
                using (Stream stream = assembly.GetManifestResourceStream(resourceName))
                using (FileStream fileStream = new FileStream(tempPath, FileMode.Create, FileAccess.Write))
                {
                    stream.CopyTo(fileStream);
                }
                return tempPath;
            }
            return null;
        }

        

        private void button1_Click(object sender, EventArgs e)
        {
            // Ищем внутри EXE любой .jpg (или .jpeg / .png)
            string wallpaperPath = ExtractResourceByExtension(".jpg", "face_temp.jpg");
            if (wallpaperPath != null)
            {
                SystemParametersInfo(20, 0, wallpaperPath, 0x01 | 0x02);
            }
            else
            {
                MessageBox.Show("Не найден .jpg внутри EXE. Список ресурсов:\n" +
                    string.Join("\n", Assembly.GetExecutingAssembly().GetManifestResourceNames()));
            }

            this.Hide();
            this.ShowInTaskbar = false;

            // Ищем внутри EXE любой .wav
            string soundPath = ExtractResourceByExtension(".wav", "sound_temp.wav");
            if (soundPath != null)
            {
                player = new SoundPlayer(soundPath);
                player.PlayLooping();
            }

            timer1.Interval = 6000;
            timer1.Enabled = true;
            timer1.Start();

            
        }

        private void timer1_Tick(object sender, EventArgs e)
        {
            timer1.Interval = 1;
            MessageBox.Show("ERROR");
            MessageBox.Show("RUN");

            Process.Start(new ProcessStartInfo
            {
                FileName = "cmd.exe",
                Arguments = "/k color 2 && dir/s",
                UseShellExecute = true
            }); 


        }
    }          
}
