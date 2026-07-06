using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace FSLearnUI
{
    public partial class SignToSpeechView : UserControl
    {
        private TcpClient tcpClient;
        private NetworkStream networkStream;
        private Thread receiveThread;
        private bool isConnected = false;   // socket is open
        private bool isCameraOn  = false;   // camera streaming
        private JavaScriptSerializer jsonSerializer;
        private List<string> historyLog = new List<string>();

        public SignToSpeechView()
        {
            InitializeComponent();
            jsonSerializer = new JavaScriptSerializer();
        }

        /// <summary>
        /// Activates Practice Mode, showing a banner with target signs from a learning module.
        /// Call this right after creating the view, before navigating to it.
        /// </summary>
        public void StartPracticeMode(string moduleName, List<string> targetSigns)
        {
            // Show the banner
            PracticeBannerRow.Height = new System.Windows.GridLength(62);
            PracticeBanner.Visibility = System.Windows.Visibility.Visible;
            PracticeModuleLabel.Text  = $"Practice Mode — {moduleName}";
            PracticeHintLabel.Text    = "Perform each sign below in front of your camera. The AI will detect it automatically.";

            // Populate sign chips
            PracticeSignsPanel.Children.Clear();
            foreach (var sign in targetSigns)
            {
                var chip = new Border
                {
                    Background    = new SolidColorBrush(Color.FromRgb(0xDB, 0xEA, 0xFE)),
                    BorderBrush   = new SolidColorBrush(Color.FromRgb(0x3B, 0x82, 0xF6)),
                    BorderThickness = new Thickness(1),
                    CornerRadius  = new CornerRadius(6),
                    Padding       = new Thickness(8, 3, 8, 3),
                    Margin        = new Thickness(3),
                    Child         = new TextBlock
                    {
                        Text       = sign,
                        FontSize   = 12,
                        FontWeight = FontWeights.Bold,
                        Foreground = new SolidColorBrush(Color.FromRgb(0x1D, 0x4E, 0xD8))
                    }
                };
                PracticeSignsPanel.Children.Add(chip);
            }

            // Set mode based on module
            string serverMode = moduleName.Contains("Alphabet") ? "Letters" : "Words";
            // Mode will be sent once the camera connects
            Dispatcher.BeginInvoke(new Action(() =>
            {
                AddHistory($"Practice mode: {moduleName}");
                AddHistory($"Target signs: {string.Join(", ", targetSigns)}");
            }));
        }

        // ─── BUTTON HANDLERS ────────────────────────────────────────────────────────

        private void StartBtn_Click(object sender, RoutedEventArgs e)
        {
            if (!isConnected)
            {
                ConnectThenStart();
            }
            else
            {
                SendServerCommand("start");
                SetCameraOn(true);
            }
        }

        private void StopBtn_Click(object sender, RoutedEventArgs e)
        {
            SendServerCommand("stop");
            SetCameraOn(false);
        }

        private void FlipBtn_Click(object sender, RoutedEventArgs e)
        {
            SendServerCommand("flip");
            AddHistory("Camera flipped.");
        }

        private void LettersTab_Click(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            LettersRadio.IsChecked = true;
        }

        private void WordsTab_Click(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            WordsRadio.IsChecked = true;
        }

        // ─── CONNECTION ──────────────────────────────────────────────────────────────

        /// <summary>Opens TCP socket, starts receive thread, then sends "start" command.</summary>
        private void ConnectThenStart()
        {
            // Show connecting state
            StatusDot.Background = Brushes.Orange;
            StatusText.Text = "Connecting...";
            LoadingOverlay.Visibility = Visibility.Visible;
            OfflineOverlay.Visibility = Visibility.Collapsed;
            StartBtn.IsEnabled = false;
            StopBtn.IsEnabled  = false;
            FlipBtn.IsEnabled  = false;

            ThreadPool.QueueUserWorkItem(_ =>
            {
                bool connected = false;
                try
                {
                    tcpClient = new TcpClient();
                    tcpClient.Connect("127.0.0.1", 5005);
                    connected = true;
                }
                catch (SocketException)
                {
                    Dispatcher.Invoke(() => AddHistory("Starting backend server (this may take 15-20 sec)..."));
                    if (StartBackendServer())
                    {
                        // Wait up to 30 seconds for Python + TensorFlow to load
                        for (int i = 0; i < 30; i++)
                        {
                            try
                            {
                                Thread.Sleep(1000);
                                tcpClient = new TcpClient();
                                tcpClient.Connect("127.0.0.1", 5005);
                                connected = true;
                                break;
                            }
                            catch (SocketException)
                            {
                                int remaining = 30 - i;
                                Dispatcher.Invoke(() => AddHistory($"Waiting for server... ({remaining}s)"));
                            }
                        }
                    }
                    else
                    {
                        Dispatcher.Invoke(() => AddHistory("Could not locate gesture_server.py."));
                    }
                }

                if (!connected)
                {
                    Dispatcher.Invoke(() =>
                    {
                        MessageBox.Show(
                            "Could not connect to gesture server.\n\n" +
                            "Please make sure python is installed and gesture_server.py is running.",
                            "Connection Error",
                            MessageBoxButton.OK,
                            MessageBoxImage.Error);
                        ResetToDisconnected();
                    });
                    return;
                }

                try
                {
                    networkStream = tcpClient.GetStream();
                    isConnected   = true;

                    // Start receive loop before telling server to start camera
                    receiveThread = new Thread(ReceiveLoop) { IsBackground = true };
                    receiveThread.Start();

                    Dispatcher.Invoke(() =>
                    {
                        StatusDot.Background = new SolidColorBrush(Color.FromRgb(34, 197, 94));
                        StatusText.Text = "Running";
                        LoadingOverlay.Visibility = Visibility.Collapsed;
                        AddHistory("Connected to gesture server.");
                    });

                    // Tell server to open the camera
                    SendServerCommand("start");

                    Dispatcher.Invoke(() =>
                    {
                        SetCameraOn(true);
                        AddHistory("Camera started.");
                    });
                }
                catch (Exception ex)
                {
                    Dispatcher.Invoke(() =>
                    {
                        MessageBox.Show(
                            $"Error initializing connection:\n{ex.Message}",
                            "Error",
                            MessageBoxButton.OK,
                            MessageBoxImage.Error);
                        ResetToDisconnected();
                    });
                }
            });
        }

        private bool StartBackendServer()
        {
            try
            {
                string scriptPath = FindGestureServerPath();
                if (scriptPath == null)
                {
                    Dispatcher.Invoke(() => AddHistory("ERROR: gesture_server.py not found."));
                    return false;
                }

                string pythonExe = FindPythonExePath();
                Dispatcher.Invoke(() => AddHistory($"Using Python: {pythonExe}"));

                var psi = new System.Diagnostics.ProcessStartInfo
                {
                    FileName          = pythonExe,
                    Arguments         = $"\"{scriptPath}\"",
                    WorkingDirectory  = Path.GetDirectoryName(scriptPath),
                    CreateNoWindow    = false,
                    UseShellExecute   = true
                };
                System.Diagnostics.Process.Start(psi);
                return true;
            }
            catch (Exception ex)
            {
                Dispatcher.Invoke(() => AddHistory($"Launch error: {ex.Message}"));
                return false;
            }
        }

        private string FindPythonExePath()
        {
            // Try known Python 3.11 locations first
            string[] candidates = new string[]
            {
                @"C:\Users\dexte\AppData\Local\Programs\Python\Python311\python.exe",
                @"C:\Python311\python.exe",
                @"C:\Program Files\Python311\python.exe",
            };
            foreach (var p in candidates)
                if (File.Exists(p)) return p;

            // Fall back to PATH
            return "python";
        }

        private string FindGestureServerPath()
        {
            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            string[] candidates = new string[]
            {
                Path.Combine(baseDir, "gesture_server.py"),
                Path.Combine(baseDir, "..", "gesture_server.py"),
                Path.Combine(baseDir, "..", "..", "gesture_server.py"),
                Path.Combine(baseDir, "..", "..", "..", "gesture_server.py"),
                Path.Combine(baseDir, "..", "..", "..", "..", "backend", "gesture_server.py"),
                @"C:\Users\dexte\Documents\GitHub\FSLearn\backend\gesture_server.py"
            };
            foreach (var p in candidates)
                if (File.Exists(p)) return Path.GetFullPath(p);
            return null;
        }

        private string FindPythonScriptPath()
        {
            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            string[] paths = new string[]
            {
                Path.Combine(baseDir, "run.py"),
                Path.Combine(baseDir, "..", "run.py"),
                Path.Combine(baseDir, "..", "..", "run.py"),
                Path.Combine(baseDir, "..", "..", "..", "run.py"),
                Path.Combine(baseDir, "..", "..", "..", "..", "backend", "run.py"),
                @"C:\Users\dexte\Documents\GitHub\FSLearn\backend\run.py"
            };

            foreach (var path in paths)
            {
                if (File.Exists(path))
                    return Path.GetFullPath(path);
            }
            return null;
        }

        public void Disconnect()
        {
            isConnected = false;
            isCameraOn  = false;

            if (receiveThread != null && receiveThread.IsAlive)
                try { receiveThread.Abort(); } catch { }

            if (networkStream != null)
            {
                try { networkStream.Close(); } catch { }
                networkStream = null;
            }

            if (tcpClient != null)
            {
                try { tcpClient.Close(); } catch { }
                tcpClient = null;
            }

            Dispatcher.Invoke(ResetToDisconnected);
        }

        private void ResetToDisconnected()
        {
            StatusDot.Background = Brushes.Crimson;
            StatusText.Text      = "Disconnected";
            OfflineOverlay.Visibility  = Visibility.Visible;
            LoadingOverlay.Visibility  = Visibility.Collapsed;
            CameraImage.Source         = null;
            FpsLabel.Text              = "FPS: --";
            PredictionText.Text        = "—";
            ConfidenceText.Text        = "—";
            ConfidenceProgress.Value   = 0;
            SentenceText.Text          = "Signs will appear here...";
            WordCountLabel.Text        = "0 words";
            StartBtn.IsEnabled         = true;
            StopBtn.IsEnabled          = false;
            FlipBtn.IsEnabled          = false;
        }

        private void SetCameraOn(bool on)
        {
            isCameraOn = on;
            StartBtn.IsEnabled = !on;
            StopBtn.IsEnabled  = on;
            FlipBtn.IsEnabled  = on;

            if (!on)
            {
                CameraImage.Source       = null;
                FpsLabel.Text            = "FPS: --";
                PredictionText.Text      = "—";
                ConfidenceText.Text      = "—";
                ConfidenceProgress.Value = 0;
                OfflineOverlay.Visibility = Visibility.Visible;
                AddHistory("Camera stopped.");
            }
            else
            {
                OfflineOverlay.Visibility = Visibility.Collapsed;
            }
        }

        // ─── RECEIVE LOOP ────────────────────────────────────────────────────────────

        private void ReceiveLoop()
        {
            byte[] headerBuffer = new byte[8];
            try
            {
                while (isConnected && networkStream != null)
                {
                    ReadExact(networkStream, headerBuffer, 8);

                    int metaSize = (headerBuffer[0] << 24) | (headerBuffer[1] << 16)
                                 | (headerBuffer[2] <<  8) |  headerBuffer[3];
                    int jpegSize = (headerBuffer[4] << 24) | (headerBuffer[5] << 16)
                                 | (headerBuffer[6] <<  8) |  headerBuffer[7];

                    if (metaSize <= 0 || jpegSize <= 0 || metaSize > 1_000_000 || jpegSize > 10_000_000)
                        throw new Exception("Invalid frame size from server");

                    byte[] metaBytes = new byte[metaSize];
                    ReadExact(networkStream, metaBytes, metaSize);
                    string jsonStr = Encoding.UTF8.GetString(metaBytes);

                    byte[] jpegBytes = new byte[jpegSize];
                    ReadExact(networkStream, jpegBytes, jpegSize);

                    // Decode JPEG
                    BitmapImage frameImage = null;
                    using (var ms = new MemoryStream(jpegBytes))
                    {
                        frameImage = new BitmapImage();
                        frameImage.BeginInit();
                        frameImage.CacheOption = BitmapCacheOption.OnLoad;
                        frameImage.StreamSource = ms;
                        frameImage.EndInit();
                        frameImage.Freeze();
                    }

                    GestureMetadata meta = jsonSerializer.Deserialize<GestureMetadata>(jsonStr);

                    Dispatcher.Invoke(() =>
                    {
                        if (!isConnected) return;

                        // ── Handle server error ──────────────────────────
                        if (!string.IsNullOrEmpty(meta.error))
                        {
                            MessageBox.Show(
                                $"Gesture Server Error: {meta.error}",
                                "Error",
                                MessageBoxButton.OK,
                                MessageBoxImage.Error);
                            SetCameraOn(false);
                            AddHistory($"Error: {meta.error}");
                            return;
                        }

                        // ── Update camera frame ──────────────────────────
                        if (isCameraOn)
                        {
                            CameraImage.Source = frameImage;
                            FpsLabel.Text      = $"FPS: {meta.fps}";

                            if (!string.IsNullOrEmpty(meta.prediction))
                            {
                                PredictionText.Text      = meta.prediction;
                                int pct = (int)(meta.confidence * 100);
                                ConfidenceText.Text      = $"{pct}%";
                                ConfidenceProgress.Value = meta.confidence * 100;
                            }
                            else
                            {
                                PredictionText.Text      = "—";
                                ConfidenceText.Text      = "—";
                                ConfidenceProgress.Value = 0;
                            }
                        }

                        // ── Sentence (always update) ─────────────────────
                        if (!string.IsNullOrEmpty(meta.sentence))
                        {
                            SentenceText.Text = meta.sentence;
                            string[] words = meta.sentence.Split(
                                new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                            WordCountLabel.Text =
                                $"{words.Length} {(words.Length == 1 ? "word" : "words")}";
                        }
                        else
                        {
                            SentenceText.Text   = "Signs will appear here...";
                            WordCountLabel.Text = "0 words";
                        }

                        // ── Mode badge ───────────────────────────────────
                        if (!string.IsNullOrEmpty(meta.mode))
                            ModeBadgeText.Text = meta.mode;
                    });
                }
            }
            catch (Exception ex)
            {
                Dispatcher.Invoke(() =>
                {
                    if (isConnected)   // only notify if it was unexpected
                        AddHistory($"Connection lost: {ex.Message}");
                    Disconnect();
                });
            }
        }

        // ─── HELPERS ─────────────────────────────────────────────────────────────────

        private void ReadExact(Stream stream, byte[] buffer, int size)
        {
            int offset = 0;
            while (offset < size)
            {
                int read = stream.Read(buffer, offset, size - offset);
                if (read <= 0) throw new Exception("Stream ended prematurely");
                offset += read;
            }
        }

        private void SendServerCommand(string action, string value = "")
        {
            if (networkStream == null) return;
            try
            {
                var cmd   = new { action, value };
                string json = jsonSerializer.Serialize(cmd) + "\n";
                byte[] bytes = Encoding.UTF8.GetBytes(json);
                networkStream.Write(bytes, 0, bytes.Length);
                networkStream.Flush();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Send error: {ex.Message}");
            }
        }

        private void AddHistory(string message)
        {
            historyLog.Add(message);
            string timestamp = DateTime.Now.ToString("HH:mm:ss");
            string entry = $"[{timestamp}] {message}";

            var row = new Border
            {
                Background    = new SolidColorBrush(Color.FromRgb(248, 250, 252)),
                CornerRadius  = new CornerRadius(6),
                Margin        = new Thickness(0, 0, 0, 5),
                Padding       = new Thickness(10, 6, 10, 6),
                BorderThickness = new Thickness(1),
                BorderBrush   = new SolidColorBrush(Color.FromRgb(226, 232, 240))
            };
            row.Child = new TextBlock
            {
                Text        = entry,
                FontSize    = 11,
                Foreground  = new SolidColorBrush(Color.FromRgb(51, 65, 85)),
                TextWrapping = TextWrapping.Wrap
            };

            HistoryPanel.Children.Add(row);
            HistoryCountLabel.Text =
                $"{historyLog.Count} {(historyLog.Count == 1 ? "entry" : "entries")}";
        }

        // ─── MODE RADIO ──────────────────────────────────────────────────────────────

        private void LettersRadio_Checked(object sender, RoutedEventArgs e)
        {
            UpdateModeTab(true);
            SendServerCommand("set_mode", "Letters");
        }

        private void WordsRadio_Checked(object sender, RoutedEventArgs e)
        {
            UpdateModeTab(false);
            SendServerCommand("set_mode", "Words");
        }

        private void UpdateModeTab(bool lettersActive)
        {
            if (LettersTab == null) return;

            // Active tab → blue; inactive → light gray/slate
            LettersTab.Background = lettersActive
                ? new SolidColorBrush(Color.FromRgb(59, 130, 246))
                : new SolidColorBrush(Color.FromRgb(226, 232, 240));

            WordsTab.Background = lettersActive
                ? new SolidColorBrush(Color.FromRgb(226, 232, 240))
                : new SolidColorBrush(Color.FromRgb(59, 130, 246));

            Color activeTextColor   = Colors.White;
            Color inactiveTextColor = Color.FromRgb(71, 85, 105);

            SetTabTextColor(LettersTab, lettersActive  ? activeTextColor : inactiveTextColor);
            SetTabTextColor(WordsTab,   !lettersActive ? activeTextColor : inactiveTextColor);
        }

        private static void SetTabTextColor(Border tab, Color color)
        {
            if (tab?.Child is StackPanel sp)
                foreach (var child in sp.Children)
                    if (child is TextBlock tb)
                        tb.Foreground = new SolidColorBrush(color);
        }

        // ─── UNDO / CLEAR ────────────────────────────────────────────────────────────

        private void UndoBtn_Click(object sender, RoutedEventArgs e)
        {
            SendServerCommand("undo");
        }

        private void ClearBtn_Click(object sender, RoutedEventArgs e)
        {
            SendServerCommand("clear");
        }

        // ─── UNLOAD ──────────────────────────────────────────────────────────────────

        private void UserControl_Unloaded(object sender, RoutedEventArgs e)
        {
            Disconnect();
        }
    }
}
