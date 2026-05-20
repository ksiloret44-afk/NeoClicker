using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using Microsoft.Win32;
using MessageBox = System.Windows.MessageBox;

namespace NeoClickerInstaller
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            // Analyze command line arguments for uninstall mode
            string[] args = Environment.GetCommandLineArgs();
            if (args.Contains("/uninstall") || args.Contains("-uninstall"))
            {
                TxtTitle.Text = "Désinstallation de NeoClicker";
                PanelStep1.Visibility = Visibility.Collapsed;
                PanelUninstall.Visibility = Visibility.Visible;
            }
            else
            {
                // Default installation folder: AppData/Local/Programs/NeoClicker
                string defaultPath = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "Programs",
                    "NeoClicker"
                );
                TxtDestPath.Text = defaultPath;
            }
        }

        private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton == MouseButton.Left)
            {
                DragMove();
            }
        }

        private void BtnClose_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void BtnBrowse_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new System.Windows.Forms.FolderBrowserDialog();
            dialog.Description = "Sélectionnez le dossier d'installation de NeoClicker";
            dialog.SelectedPath = TxtDestPath.Text;
            if (dialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
            {
                TxtDestPath.Text = dialog.SelectedPath;
            }
        }

        private async void BtnInstall_Click(object sender, RoutedEventArgs e)
        {
            string installDir = TxtDestPath.Text.Trim();
            if (string.IsNullOrEmpty(installDir))
            {
                MessageBox.Show("Le chemin de destination ne peut pas être vide.", "Erreur", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            // Transition UI to Step 2 (Progress)
            PanelStep1.Visibility = Visibility.Collapsed;
            PanelStep2.Visibility = Visibility.Visible;
            BtnClose.IsEnabled = false; // Disable close during install

            try
            {
                // 1. Create directory
                UpdateStatus("Création du répertoire d'installation...", 15);
                await Task.Delay(400);
                if (!Directory.Exists(installDir))
                {
                    Directory.CreateDirectory(installDir);
                }

                // 2. Extract embedded executable
                UpdateStatus("Extraction des fichiers de NeoClicker...", 40);
                await Task.Delay(400);
                string exeDestPath = Path.Combine(installDir, "NeoClicker.exe");
                string icoDestPath = Path.Combine(installDir, "logo.ico");

                ExtractResource("NeoClickerInstaller.NeoClicker.exe", exeDestPath);
                ExtractResource("NeoClickerInstaller.logo.ico", icoDestPath);

                // 3. Create shortcuts
                UpdateStatus("Création des raccourcis système...", 70);
                await Task.Delay(400);

                if (ChkShortcutDesktop.IsChecked == true)
                {
                    string desktopDir = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
                    string shortcutPath = Path.Combine(desktopDir, "NeoClicker.lnk");
                    CreateShortcut(shortcutPath, exeDestPath, icoDestPath);
                }

                if (ChkShortcutStart.IsChecked == true)
                {
                    string startMenuDir = Path.Combine(
                        Environment.GetFolderPath(Environment.SpecialFolder.StartMenu),
                        "Programs"
                    );
                    if (!Directory.Exists(startMenuDir))
                    {
                        Directory.CreateDirectory(startMenuDir);
                    }
                    string shortcutPath = Path.Combine(startMenuDir, "NeoClicker.lnk");
                    CreateShortcut(shortcutPath, exeDestPath, icoDestPath);
                }

                // 4. Register uninstaller & Copy Uninstall.exe
                UpdateStatus("Enregistrement dans le Registre Windows...", 90);
                await Task.Delay(400);

                // Copy current installer to the destination directory as Uninstall.exe
                string currentExe = Process.GetCurrentProcess().MainModule?.FileName ?? "";
                if (!string.IsNullOrEmpty(currentExe) && File.Exists(currentExe))
                {
                    string uninstallDestPath = Path.Combine(installDir, "Uninstall.exe");
                    File.Copy(currentExe, uninstallDestPath, true);
                }

                // Write registry keys for Windows Add/Remove Programs
                WriteUninstallerRegistry(installDir);

                // 5. Complete
                UpdateStatus("Installation terminée !", 100);
                await Task.Delay(300);

                // Transition to Step 3 (Success)
                PanelStep2.Visibility = Visibility.Collapsed;
                PanelStep3.Visibility = Visibility.Visible;
                BtnClose.IsEnabled = true;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Une erreur est survenue lors de l'installation :\n\n{ex.Message}", "Erreur d'installation", MessageBoxButton.OK, MessageBoxImage.Error);
                // Return to step 1
                PanelStep2.Visibility = Visibility.Collapsed;
                PanelStep1.Visibility = Visibility.Visible;
                BtnClose.IsEnabled = true;
            }
        }

        private void UpdateStatus(string status, double progress)
        {
            TxtStatus.Text = status;
            ProgInstall.Value = progress;
        }

        private void ExtractResource(string resourceName, string outputPath)
        {
            var assembly = Assembly.GetExecutingAssembly();
            using (var stream = assembly.GetManifestResourceStream(resourceName))
            {
                if (stream == null)
                {
                    throw new Exception($"La ressource interne '{resourceName}' est manquante.");
                }
                using (var fileStream = new FileStream(outputPath, FileMode.Create, FileAccess.Write))
                {
                    stream.CopyTo(fileStream);
                }
            }
        }

        private void CreateShortcut(string shortcutPath, string targetPath, string iconPath)
        {
            try
            {
                string escapedShortcut = shortcutPath.Replace("'", "''");
                string escapedTarget = targetPath.Replace("'", "''");
                string escapedIcon = iconPath.Replace("'", "''");

                // PowerShell command to create a shell shortcut (explicitly setting icon index 0)
                string psCommand = $"$s=(New-Object -COM WScript.Shell).CreateShortcut('{escapedShortcut}');$s.TargetPath='{escapedTarget}';$s.IconLocation='{escapedIcon},0';$s.Save()";

                var startInfo = new ProcessStartInfo
                {
                    FileName = "powershell.exe",
                    Arguments = $"-NoProfile -WindowStyle Hidden -Command \"{psCommand}\"",
                    UseShellExecute = false,
                    CreateNoWindow = true
                };

                using (var proc = Process.Start(startInfo))
                {
                    proc?.WaitForExit();
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Failed to create shortcut: {ex.Message}");
            }
        }

        private void WriteUninstallerRegistry(string installDir)
        {
            try
            {
                string uninstallString = $"\"{Path.Combine(installDir, "Uninstall.exe")}\" /uninstall";
                string iconPath = Path.Combine(installDir, "logo.ico");

                using (var key = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Uninstall\NeoClicker"))
                {
                    if (key != null)
                    {
                        key.SetValue("DisplayName", "NeoClicker");
                        key.SetValue("UninstallString", uninstallString);
                        key.SetValue("DisplayIcon", iconPath);
                        key.SetValue("DisplayVersion", "1.0.0");
                        key.SetValue("Publisher", "NeoClicker");
                        key.SetValue("InstallLocation", installDir);
                        key.SetValue("NoModify", 1);
                        key.SetValue("NoRepair", 1);
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Failed to write registry: {ex.Message}");
            }
        }

        private void BtnFinish_Click(object sender, RoutedEventArgs e)
        {
            if (ChkLaunchNow.IsChecked == true)
            {
                string installDir = TxtDestPath.Text;
                string exePath = Path.Combine(installDir, "NeoClicker.exe");
                if (File.Exists(exePath))
                {
                    Process.Start(new ProcessStartInfo
                    {
                        FileName = exePath,
                        UseShellExecute = true
                    });
                }
            }
            Close();
        }

        private async void BtnUninstall_Click(object sender, RoutedEventArgs e)
        {
            // Transition UI to Step 2 (Progress)
            PanelUninstall.Visibility = Visibility.Collapsed;
            PanelStep2.Visibility = Visibility.Visible;
            BtnClose.IsEnabled = false;

            // Default install directory path for current user
            string installDir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Programs",
                "NeoClicker"
            );

            try
            {
                // 1. Delete shortcuts
                UpdateStatus("Suppression des raccourcis...", 30);
                await Task.Delay(400);

                string desktopShortcut = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
                    "NeoClicker.lnk"
                );
                if (File.Exists(desktopShortcut))
                {
                    File.Delete(desktopShortcut);
                }

                string startMenuShortcut = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.StartMenu),
                    "Programs",
                    "NeoClicker.lnk"
                );
                if (File.Exists(startMenuShortcut))
                {
                    File.Delete(startMenuShortcut);
                }

                // 2. Clean Registry
                UpdateStatus("Nettoyage du Registre Windows...", 60);
                await Task.Delay(400);

                Registry.CurrentUser.DeleteSubKeyTree(@"Software\Microsoft\Windows\CurrentVersion\Uninstall\NeoClicker", false);

                // 3. Delete files (except Uninstall.exe itself which is running)
                UpdateStatus("Suppression des fichiers de NeoClicker...", 90);
                await Task.Delay(400);

                string exePath = Path.Combine(installDir, "NeoClicker.exe");
                if (File.Exists(exePath))
                {
                    File.Delete(exePath);
                }

                string icoPath = Path.Combine(installDir, "logo.ico");
                if (File.Exists(icoPath))
                {
                    File.Delete(icoPath);
                }

                // 4. Detach PowerShell to delete Uninstall.exe and folder after this process exits
                UpdateStatus("Finalisation de la désinstallation...", 100);
                await Task.Delay(300);

                SelfDeleteAndCleanup(installDir);

                MessageBox.Show("NeoClicker a été désinstallé avec succès de votre ordinateur.", "Désinstallation réussie", MessageBoxButton.OK, MessageBoxImage.Information);
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Une erreur est survenue lors de la désinstallation :\n\n{ex.Message}", "Erreur", MessageBoxButton.OK, MessageBoxImage.Error);
                Close();
            }
        }

        private void SelfDeleteAndCleanup(string installDir)
        {
            try
            {
                // Run background PowerShell to wait 1.5 seconds, then delete the installer folder completely
                string psCommand = $"Start-Sleep -Milliseconds 1500; Remove-Item -Path '{installDir}' -Recurse -Force -ErrorAction SilentlyContinue";
                
                var startInfo = new ProcessStartInfo
                {
                    FileName = "powershell.exe",
                    Arguments = $"-NoProfile -WindowStyle Hidden -Command \"{psCommand}\"",
                    UseShellExecute = false,
                    CreateNoWindow = true
                };

                Process.Start(startInfo);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Failed to trigger self deletion: {ex.Message}");
            }
        }
    }
}