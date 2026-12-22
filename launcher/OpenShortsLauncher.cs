using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Win32;

namespace OpenShortsLauncher
{
    public class MainForm : Form
    {
        private const string RepoZipUrl = "https://github.com/Wwb-Daniel/openshorts-windows-easy/archive/refs/heads/main.zip";
        private const string AppUrl = "http://127.0.0.1:8000/#app";
        private const string HealthUrl = "http://127.0.0.1:8000/health/ready";
        private const string NvidiaKeyUrl = "https://build.nvidia.com/settings/api-keys";
        private const string NvidiaBaseUrl = "https://integrate.api.nvidia.com/v1";

        // Optional local-only embedded default key(s), comma-separated (leave empty for public GitHub builds!)
        private const string DefaultEmbeddedNvidiaKeys = "";

        private static readonly string[] NvidiaModels = new[]
        {
            "nvidia/nemotron-3.5-super-vl-120b-a12b",
            "qwen/qwen4-35b-a3b",
            "nvidia/nemotron-3.5-lightning-30b-a3b",
            "moonshotai/kimi-k3.1-pro",
            "minimaxai/minimax-m3.1-flash",
            "z-ai/glm-5.3-flash"
        };

        private readonly string _appDir;
        private Process _serverProc;
        private bool _busy;

        private Label _lblTitle;
        private Label _lblSubtitle;
        private Label _lblStatus;
        private ComboBox _cmbModel;
        private TextBox _txtApiKey;
        private ProgressBar _progress;
        private RichTextBox _logBox;
        private Button _btnPrimary;
        private Button _btnStop;
        private Button _btnOpenWeb;
        private Button _btnOpenClips;
        private Button _btnApiKey;

        public MainForm()
        {
            ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072 | SecurityProtocolType.Tls12;

            string exeDir = AppDomain.CurrentDomain.BaseDirectory;
            if (File.Exists(Path.Combine(exeDir, "app.py")))
            {
                _appDir = exeDir.TrimEnd('\\');
            }
            else
            {
                _appDir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "OpenShorts"
                );
            }

            InitUi();
            LoadSavedSettings();
            RefreshUiState();
            AppendLog("Directorio de trabajo: " + _appDir);
            AppendLog("Proveedor por defecto: NVIDIA NIM (6 modelos con fallback automatico).");
            if (!IsInstalled())
            {
                AppendLog("Primera vez detectada. Haz clic en 'Instalar e Iniciar OpenShorts' para configurarlo automaticamente.");
            }
            else
            {
                AppendLog("OpenShorts ya esta instalado. Haz clic en 'Iniciar OpenShorts' para abrirlo.");
            }
        }

        private void InitUi()
        {
            Text = "OpenShorts — Creador de Clips Virales (NVIDIA NIM Edition)";
            Size = new Size(760, 600);
            MinimumSize = new Size(700, 520);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(14, 14, 18);
            ForeColor = Color.FromArgb(242, 242, 246);
            Font = new Font("Segoe UI", 9.5f);

            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

            var header = new Panel
            {
                Dock = DockStyle.Top,
                Height = 82,
                BackColor = Color.FromArgb(20, 20, 26),
                Padding = new Padding(20, 12, 20, 10)
            };

            _lblTitle = new Label
            {
                Text = "OpenShorts Windows",
                Font = new Font("Segoe UI", 16f, FontStyle.Bold),
                ForeColor = Color.White,
                AutoSize = true,
                Location = new Point(20, 12)
            };

            _lblSubtitle = new Label
            {
                Text = "Clips verticales 9:16 con subtitulos e IA (NVIDIA NIM multi-modelo con fallback automatico)",
                Font = new Font("Segoe UI", 9.0f),
                ForeColor = Color.FromArgb(165, 168, 182),
                AutoSize = true,
                Location = new Point(22, 44)
            };

            _lblStatus = new Label
            {
                Text = "● Comprobando...",
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                ForeColor = Color.FromArgb(251, 146, 60),
                AutoSize = true,
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Location = new Point(540, 18)
            };

            header.Controls.Add(_lblTitle);
            header.Controls.Add(_lblSubtitle);
            header.Controls.Add(_lblStatus);

            var configPanel = new Panel
            {
                Dock = DockStyle.Top,
                Height = 86,
                BackColor = Color.FromArgb(18, 19, 25),
                Padding = new Padding(20, 8, 20, 8)
            };

            var lblModel = new Label
            {
                Text = "Modelo IA principal (NVIDIA NIM — rota automaticamente si uno falla):",
                ForeColor = Color.FromArgb(190, 196, 210),
                Font = new Font("Segoe UI", 8.6f),
                AutoSize = true,
                Location = new Point(20, 8)
            };

            _cmbModel = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                BackColor = Color.FromArgb(28, 30, 38),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Location = new Point(20, 28),
                Size = new Size(340, 26),
                Font = new Font("Consolas", 9.0f)
            };
            foreach (var m in NvidiaModels) _cmbModel.Items.Add(m);
            _cmbModel.SelectedIndex = 0;

            var lblKey = new Label
            {
                Text = "NVIDIA API Key (nvapi-...):",
                ForeColor = Color.FromArgb(190, 196, 210),
                Font = new Font("Segoe UI", 8.6f),
                AutoSize = true,
                Location = new Point(375, 8)
            };

            _txtApiKey = new TextBox
            {
                BackColor = Color.FromArgb(28, 30, 38),
                ForeColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                UseSystemPasswordChar = true,
                Location = new Point(375, 29),
                Size = new Size(345, 24),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                Font = new Font("Consolas", 9.0f)
            };

            _btnApiKey = MakeButton("Obtener API Key Gratis en NVIDIA Build", Color.FromArgb(26, 40, 30), Color.FromArgb(134, 239, 172), 280, 24, new Point(375, 57), false);
            _btnApiKey.Font = new Font("Segoe UI", 8.2f);
            _btnApiKey.Click += (s, e) => OpenUrl(NvidiaKeyUrl);

            var lblHint = new Label
            {
                Text = "Fallback: Nemotron 120B → Qwen4 35B → Lightning 30B → Kimi → MiniMax → GLM",
                ForeColor = Color.FromArgb(128, 134, 150),
                Font = new Font("Segoe UI", 7.8f),
                AutoSize = true,
                Location = new Point(20, 60)
            };

            configPanel.Controls.Add(lblModel);
            configPanel.Controls.Add(_cmbModel);
            configPanel.Controls.Add(lblKey);
            configPanel.Controls.Add(_txtApiKey);
            configPanel.Controls.Add(_btnApiKey);
            configPanel.Controls.Add(lblHint);

            var controlsPanel = new Panel
            {
                Dock = DockStyle.Top,
                Height = 82,
                BackColor = Color.FromArgb(14, 14, 18),
                Padding = new Padding(20, 10, 20, 8)
            };

            _btnPrimary = MakeButton("Instalar e Iniciar OpenShorts", Color.FromArgb(249, 115, 22), Color.White, 240, 38, new Point(20, 10), true);
            _btnPrimary.Click += async (s, e) => await StartOrInstallAsync();

            _btnStop = MakeButton("Detener", Color.FromArgb(55, 32, 36), Color.FromArgb(252, 165, 165), 100, 38, new Point(270, 10), false);
            _btnStop.Click += (s, e) => StopServer();

            _btnOpenWeb = MakeButton("Abrir App", Color.FromArgb(34, 36, 46), Color.White, 110, 38, new Point(380, 10), false);
            _btnOpenWeb.Click += (s, e) => OpenUrl(AppUrl);

            _btnOpenClips = MakeButton("Carpeta Clips", Color.FromArgb(34, 36, 46), Color.White, 120, 38, new Point(500, 10), false);
            _btnOpenClips.Click += (s, e) => OpenClipsFolder();

            _progress = new ProgressBar
            {
                Location = new Point(20, 56),
                Size = new Size(700, 16),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                Style = ProgressBarStyle.Continuous,
                Minimum = 0,
                Maximum = 100,
                Value = 0
            };

            controlsPanel.Controls.Add(_btnPrimary);
            controlsPanel.Controls.Add(_btnStop);
            controlsPanel.Controls.Add(_btnOpenWeb);
            controlsPanel.Controls.Add(_btnOpenClips);
            controlsPanel.Controls.Add(_progress);

            var logContainer = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(20, 2, 20, 16),
                BackColor = Color.FromArgb(14, 14, 18)
            };

            _logBox = new RichTextBox
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                BackColor = Color.FromArgb(9, 9, 13),
                ForeColor = Color.FromArgb(215, 222, 232),
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Consolas", 8.8f),
                WordWrap = true
            };

            logContainer.Controls.Add(_logBox);

            Controls.Add(logContainer);
            Controls.Add(controlsPanel);
            Controls.Add(configPanel);
            Controls.Add(header);

            FormClosing += (s, e) => StopServer(silent: true);
        }

        private Button MakeButton(string text, Color bg, Color fg, int w, int h, Point loc, bool bold)
        {
            var btn = new Button
            {
                Text = text,
                BackColor = bg,
                ForeColor = fg,
                FlatStyle = FlatStyle.Flat,
                Size = new Size(w, h),
                Location = loc,
                Cursor = Cursors.Hand,
                Font = new Font("Segoe UI", 9.2f, bold ? FontStyle.Bold : FontStyle.Regular)
            };
            btn.FlatAppearance.BorderColor = Color.FromArgb(56, 58, 72);
            btn.FlatAppearance.BorderSize = 1;
            return btn;
        }

        private void LoadSavedSettings()
        {
            string savedKey = DefaultEmbeddedNvidiaKeys;
            string savedModel = NvidiaModels[0];
            string envPath = Path.Combine(_appDir, ".env");
            if (File.Exists(envPath))
            {
                try
                {
                    foreach (var raw in File.ReadAllLines(envPath))
                    {
                        var line = raw.Trim();
                        if (line.StartsWith("LLM_API_KEYS="))
                        {
                            var val = line.Substring("LLM_API_KEYS=".Length).Trim();
                            if (!string.IsNullOrEmpty(val)) savedKey = val;
                        }
                        else if (line.StartsWith("LLM_API_KEY=") && string.IsNullOrEmpty(savedKey))
                        {
                            var val = line.Substring("LLM_API_KEY=".Length).Trim();
                            if (!string.IsNullOrEmpty(val) && val != "antigravity-local") savedKey = val;
                        }
                        else if (line.StartsWith("LLM_MODEL="))
                        {
                            var val = line.Substring("LLM_MODEL=".Length).Trim();
                            if (!string.IsNullOrEmpty(val)) savedModel = val;
                        }
                    }
                }
                catch { }
            }
            _txtApiKey.Text = savedKey;
            int idx = Array.IndexOf(NvidiaModels, savedModel);
            _cmbModel.SelectedIndex = idx >= 0 ? idx : 0;
        }

        private void SaveEnvWithNvidiaConfig()
        {
            Directory.CreateDirectory(_appDir);
            string selectedModel = (_cmbModel.SelectedItem as string) ?? NvidiaModels[0];
            var fallbacks = NvidiaModels.Where(m => m != selectedModel).ToArray();
            string apiKeys = (_txtApiKey.Text ?? "").Trim();
            if (string.IsNullOrEmpty(apiKeys)) apiKeys = DefaultEmbeddedNvidiaKeys;

            var sb = new StringBuilder();
            sb.AppendLine("# Configuracion generada por OpenShorts.exe (NVIDIA NIM multi-modelo)");
            sb.AppendLine("BIND_ADDRESS=127.0.0.1");
            sb.AppendLine("WHISPER_MODEL=base");
            sb.AppendLine("WHISPER_DEVICE=cpu");
            sb.AppendLine("WHISPER_COMPUTE=int8");
            sb.AppendLine("FFMPEG_ENCODER=x264");
            if (!string.IsNullOrEmpty(apiKeys))
            {
                string firstKey = apiKeys.Split(',')[0].Trim();
                sb.AppendLine("LLM_PROVIDER=openai");
                sb.AppendLine("LLM_BASE_URL=" + NvidiaBaseUrl);
                sb.AppendLine("LLM_MODEL=" + selectedModel);
                sb.AppendLine("LLM_FALLBACK_MODELS=" + string.Join(",", fallbacks));
                sb.AppendLine("LLM_API_KEY=" + firstKey);
                sb.AppendLine("LLM_API_KEYS=" + apiKeys);
                sb.AppendLine("LLM_TIMEOUT=120");
            }
            File.WriteAllText(Path.Combine(_appDir, ".env"), sb.ToString(), new UTF8Encoding(false));
        }

        private bool IsInstalled()
        {
            return File.Exists(Path.Combine(_appDir, "app.py"))
                && File.Exists(Path.Combine(_appDir, ".venv", "Scripts", "python.exe"));
        }

        private bool IsServerRunning()
        {
            return _serverProc != null && !_serverProc.HasExited;
        }

        private void RefreshUiState()
        {
            if (InvokeRequired)
            {
                BeginInvoke(new Action(RefreshUiState));
                return;
            }

            bool installed = IsInstalled();
            bool running = IsServerRunning();

            _btnPrimary.Enabled = !_busy && !running;
            _btnPrimary.Text = installed ? "Iniciar OpenShorts" : "Instalar e Iniciar OpenShorts";
            _btnStop.Enabled = running && !_busy;
            _btnOpenWeb.Enabled = running;
            _btnOpenClips.Enabled = Directory.Exists(_appDir);
            _cmbModel.Enabled = !_busy && !running;
            _txtApiKey.Enabled = !_busy && !running;

            if (_busy)
            {
                _lblStatus.Text = "● Trabajando...";
                _lblStatus.ForeColor = Color.FromArgb(251, 191, 36);
            }
            else if (running)
            {
                _lblStatus.Text = "● En linea (:8000)";
                _lblStatus.ForeColor = Color.FromArgb(74, 222, 128);
            }
            else if (installed)
            {
                _lblStatus.Text = "● Instalado (detenido)";
                _lblStatus.ForeColor = Color.FromArgb(148, 163, 184);
            }
            else
            {
                _lblStatus.Text = "● Pendiente de instalar";
                _lblStatus.ForeColor = Color.FromArgb(251, 146, 60);
            }
            _lblStatus.Left = ClientSize.Width - _lblStatus.Width - 22;
        }

        private void SetProgress(int pct)
        {
            if (InvokeRequired)
            {
                BeginInvoke(new Action(() => SetProgress(pct)));
                return;
            }
            _progress.Value = Math.Max(0, Math.Min(100, pct));
        }

        private void AppendLog(string line)
        {
            if (string.IsNullOrWhiteSpace(line)) return;
            if (InvokeRequired)
            {
                BeginInvoke(new Action(() => AppendLog(line)));
                return;
            }
            _logBox.AppendText("[" + DateTime.Now.ToString("HH:mm:ss") + "] " + line + Environment.NewLine);
            _logBox.SelectionStart = _logBox.TextLength;
            _logBox.ScrollToCaret();
        }

        private async Task StartOrInstallAsync()
        {
            if (_busy) return;
            _busy = true;
            RefreshUiState();

            try
            {
                if (!IsInstalled())
                {
                    bool ok = await InstallAllAsync();
                    if (!ok)
                    {
                        SetProgress(0);
                        return;
                    }
                }

                SaveEnvWithNvidiaConfig();
                await StartServerAsync();
            }
            catch (Exception ex)
            {
                AppendLog("ERROR: " + ex.Message);
                MessageBox.Show("Ocurrio un error:\n" + ex.Message, "OpenShorts", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                _busy = false;
                RefreshUiState();
            }
        }

        private async Task<bool> InstallAllAsync()
        {
            Directory.CreateDirectory(_appDir);

            if (!File.Exists(Path.Combine(_appDir, "app.py")))
            {
                SetProgress(10);
                AppendLog("[1/5] Descargando OpenShorts Windows desde GitHub...");
                string zipPath = Path.Combine(Path.GetTempPath(), "openshorts-easy-" + Guid.NewGuid().ToString("N") + ".zip");
                string extractTmp = Path.Combine(Path.GetTempPath(), "openshorts-extract-" + Guid.NewGuid().ToString("N"));
                try
                {
                    await DownloadFileAsync(RepoZipUrl, zipPath);
                    AppendLog("Extrayendo archivos en " + _appDir + " ...");
                    ZipFile.ExtractToDirectory(zipPath, extractTmp);
                    string inner = Directory.GetDirectories(extractTmp).FirstOrDefault() ?? extractTmp;
                    CopyDirectory(inner, _appDir);
                    AppendLog("Codigo descargado correctamente.");
                }
                finally
                {
                    try { if (File.Exists(zipPath)) File.Delete(zipPath); } catch { }
                    try { if (Directory.Exists(extractTmp)) Directory.Delete(extractTmp, true); } catch { }
                }
            }

            SetProgress(25);
            AppendLog("[2/5] Verificando herramientas base (uv y FFmpeg)...");
            string uvExe = FindTool("uv.exe");
            if (uvExe == null)
            {
                AppendLog("Instalando uv via winget...");
                await RunCommandAsync("winget", "install --id astral-sh.uv -e --accept-source-agreements --accept-package-agreements", _appDir, null);
                uvExe = FindTool("uv.exe");
            }
            if (uvExe == null)
            {
                AppendLog("ERROR: No se pudo encontrar uv.exe. Instala 'astral-sh.uv' o reinicia la app.");
                return false;
            }
            AppendLog("uv listo: " + uvExe);

            string ffmpegExe = FindTool("ffmpeg.exe");
            if (ffmpegExe == null)
            {
                AppendLog("Instalando FFmpeg via winget...");
                await RunCommandAsync("winget", "install --id Gyan.FFmpeg -e --accept-source-agreements --accept-package-agreements", _appDir, null);
                ffmpegExe = FindTool("ffmpeg.exe");
            }
            if (ffmpegExe != null) AppendLog("FFmpeg listo: " + ffmpegExe);

            string denoExe = FindTool("deno.exe");
            if (denoExe == null)
            {
                AppendLog("Instalando Deno via winget (para descargas de YouTube sin error 403)...");
                await RunCommandAsync("winget", "install --id DenoLand.Deno -e --accept-source-agreements --accept-package-agreements", _appDir, null);
                denoExe = FindTool("deno.exe");
            }
            if (denoExe != null) AppendLog("Deno listo: " + denoExe);

            var extraPath = BuildEnhancedPath(uvExe, ffmpegExe, denoExe);

            SetProgress(42);
            AppendLog("[3/5] Instalando Python 3.11 y creando entorno virtual (.venv)...");
            if (await RunCommandAsync(uvExe, "python install 3.11", _appDir, extraPath) != 0) return false;
            if (await RunCommandAsync(uvExe, "venv --python 3.11 .venv", _appDir, extraPath) != 0) return false;

            SetProgress(60);
            string pyExe = Path.Combine(_appDir, ".venv", "Scripts", "python.exe");
            AppendLog("[4/5] Instalando PyTorch CPU y dependencias de IA (Whisper, MediaPipe, FastAPI)...");
            if (await RunCommandAsync(uvExe, "pip install --python \"" + pyExe + "\" --index-url https://download.pytorch.org/whl/cpu torch==2.11.0 torchvision==0.26.0", _appDir, extraPath) != 0) return false;

            SetProgress(78);
            string reqFile = File.Exists(Path.Combine(_appDir, "requirements-windows.txt")) ? "requirements-windows.txt" : "requirements.txt";
            if (await RunCommandAsync(uvExe, "pip install --python \"" + pyExe + "\" --extra-index-url https://download.pytorch.org/whl/cpu --index-strategy unsafe-best-match -r " + reqFile, _appDir, extraPath) != 0) return false;

            SetProgress(92);
            AppendLog("[5/5] Descargando modelo ligero de seguimiento facial (yolov8n.pt)...");
            await RunCommandAsync(pyExe, "-c \"from ultralytics import YOLO; YOLO('yolov8n.pt')\"", _appDir, extraPath);

            SetProgress(100);
            AppendLog("Instalacion completada con exito!");
            return true;
        }

        private async Task StartServerAsync()
        {
            if (await CheckHealthAsync())
            {
                AppendLog("OpenShorts ya estaba respondiendo en " + AppUrl + ". Abriendo navegador...");
                OpenUrl(AppUrl);
                return;
            }

            string pyExe = Path.Combine(_appDir, ".venv", "Scripts", "python.exe");
            string uvExe = FindTool("uv.exe");
            string ffmpegExe = FindTool("ffmpeg.exe");
            string denoExe = FindTool("deno.exe");
            string extraPath = BuildEnhancedPath(uvExe, ffmpegExe, denoExe);

            string activeModel = (_cmbModel.SelectedItem as string) ?? NvidiaModels[0];
            bool hasKey = !string.IsNullOrWhiteSpace(_txtApiKey.Text) || !string.IsNullOrWhiteSpace(DefaultEmbeddedNvidiaKeys);
            AppendLog(hasKey
                ? "Usando NVIDIA NIM (" + activeModel + ") con 5 modelos de respaldo automatico."
                : "Sin NVIDIA API Key configurada aun: puedes pegarla arriba o usar una Gemini Key en Settings.");

            AppendLog("Iniciando servidor OpenShorts en http://127.0.0.1:8000 ...");
            SetProgress(30);

            var psi = new ProcessStartInfo
            {
                FileName = pyExe,
                Arguments = "-m uvicorn app:app --host 127.0.0.1 --port 8000",
                WorkingDirectory = _appDir,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                StandardOutputEncoding = Encoding.UTF8,
                StandardErrorEncoding = Encoding.UTF8
            };
            psi.EnvironmentVariables["PATH"] = extraPath;
            psi.EnvironmentVariables["PYTHONIOENCODING"] = "utf-8";

            _serverProc = new Process { StartInfo = psi, EnableRaisingEvents = true };
            _serverProc.OutputDataReceived += (s, e) => { if (e.Data != null) AppendLog(e.Data); };
            _serverProc.ErrorDataReceived += (s, e) => { if (e.Data != null) AppendLog(e.Data); };
            _serverProc.Exited += (s, e) =>
            {
                AppendLog("Servidor OpenShorts detenido.");
                RefreshUiState();
            };

            _serverProc.Start();
            _serverProc.BeginOutputReadLine();
            _serverProc.BeginErrorReadLine();

            bool ready = false;
            for (int i = 0; i < 40; i++)
            {
                if (_serverProc.HasExited) break;
                if (await CheckHealthAsync())
                {
                    ready = true;
                    break;
                }
                SetProgress(Math.Min(95, 30 + i * 2));
                await Task.Delay(500);
            }

            if (ready)
            {
                SetProgress(100);
                AppendLog("OpenShorts listo! Abriendo " + AppUrl + " ...");
                OpenUrl(AppUrl);
            }
            else
            {
                SetProgress(0);
                AppendLog("No se recibio respuesta de /health/ready. Revisa los logs arriba.");
            }
        }

        private void StopServer(bool silent = false)
        {
            if (_serverProc != null)
            {
                try
                {
                    if (!_serverProc.HasExited)
                    {
                        var kill = Process.Start(new ProcessStartInfo
                        {
                            FileName = "taskkill",
                            Arguments = "/T /F /PID " + _serverProc.Id,
                            CreateNoWindow = true,
                            UseShellExecute = false
                        });
                        if (kill != null) kill.WaitForExit(3000);
                    }
                }
                catch { }
                _serverProc = null;
                if (!silent)
                {
                    SetProgress(0);
                    AppendLog("Servidor detenido.");
                    RefreshUiState();
                }
            }
        }

        private async Task<bool> CheckHealthAsync()
        {
            try
            {
                var req = (HttpWebRequest)WebRequest.Create(HealthUrl);
                req.Timeout = 1500;
                using (var resp = (HttpWebResponse)await req.GetResponseAsync())
                {
                    return resp.StatusCode == HttpStatusCode.OK;
                }
            }
            catch { return false; }
        }

        private async Task DownloadFileAsync(string url, string dest)
        {
            using (var wc = new WebClient())
            {
                wc.Headers.Add("User-Agent", "OpenShorts-Windows-Launcher");
                await wc.DownloadFileTaskAsync(new Uri(url), dest);
            }
        }

        private Task<int> RunCommandAsync(string fileName, string args, string workDir, string customPath)
        {
            var tcs = new TaskCompletionSource<int>();
            var psi = new ProcessStartInfo
            {
                FileName = fileName,
                Arguments = args,
                WorkingDirectory = workDir,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                StandardOutputEncoding = Encoding.UTF8,
                StandardErrorEncoding = Encoding.UTF8
            };
            if (!string.IsNullOrEmpty(customPath)) psi.EnvironmentVariables["PATH"] = customPath;
            psi.EnvironmentVariables["PYTHONIOENCODING"] = "utf-8";

            var proc = new Process { StartInfo = psi, EnableRaisingEvents = true };
            proc.OutputDataReceived += (s, e) => { if (e.Data != null) AppendLog(e.Data); };
            proc.ErrorDataReceived += (s, e) => { if (e.Data != null) AppendLog(e.Data); };
            proc.Exited += (s, e) =>
            {
                int code = proc.ExitCode;
                proc.Dispose();
                tcs.TrySetResult(code);
            };
            proc.Start();
            proc.BeginOutputReadLine();
            proc.BeginErrorReadLine();
            return tcs.Task;
        }

        private string FindTool(string exeName)
        {
            string combinedPath = BuildRegistryPath();
            foreach (string dir in combinedPath.Split(';'))
            {
                if (string.IsNullOrWhiteSpace(dir)) continue;
                try
                {
                    string candidate = Path.Combine(dir.Trim(), exeName);
                    if (File.Exists(candidate)) return candidate;
                }
                catch { }
            }

            string localApp = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            string[] extraRoots = new[]
            {
                Path.Combine(localApp, "Microsoft", "WinGet", "Links"),
                Path.Combine(localApp, "Microsoft", "WinGet", "Packages"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".local", "bin"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".cargo", "bin")
            };

            foreach (string root in extraRoots)
            {
                if (!Directory.Exists(root)) continue;
                try
                {
                    string found = Directory.EnumerateFiles(root, exeName, SearchOption.AllDirectories).FirstOrDefault();
                    if (found != null) return found;
                }
                catch { }
            }
            return null;
        }

        private string BuildRegistryPath()
        {
            var parts = new List<string>();
            string cur = Environment.GetEnvironmentVariable("PATH") ?? "";
            if (!string.IsNullOrEmpty(cur)) parts.Add(cur);
            try
            {
                using (var k = Registry.CurrentUser.OpenSubKey("Environment"))
                {
                    var v = k != null ? k.GetValue("Path") as string : null;
                    if (!string.IsNullOrEmpty(v)) parts.Add(v);
                }
                using (var k = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\Session Manager\Environment"))
                {
                    var v = k != null ? k.GetValue("Path") as string : null;
                    if (!string.IsNullOrEmpty(v)) parts.Add(v);
                }
            }
            catch { }
            return string.Join(";", parts);
        }

        private string BuildEnhancedPath(params string[] toolExes)
        {
            var dirs = new List<string>();
            if (toolExes != null)
            {
                foreach (var exe in toolExes)
                {
                    if (!string.IsNullOrEmpty(exe)) dirs.Add(Path.GetDirectoryName(exe));
                }
            }
            dirs.Add(BuildRegistryPath());
            return string.Join(";", dirs.Where(d => !string.IsNullOrEmpty(d)));
        }

        private static void CopyDirectory(string sourceDir, string targetDir)
        {
            Directory.CreateDirectory(targetDir);
            foreach (string file in Directory.GetFiles(sourceDir))
            {
                File.Copy(file, Path.Combine(targetDir, Path.GetFileName(file)), true);
            }
            foreach (string sub in Directory.GetDirectories(sourceDir))
            {
                string name = Path.GetFileName(sub);
                if (name.Equals(".git", StringComparison.OrdinalIgnoreCase)) continue;
                CopyDirectory(sub, Path.Combine(targetDir, name));
            }
        }

        private void OpenUrl(string url)
        {
            try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); }
            catch (Exception ex) { AppendLog("No se pudo abrir URL: " + ex.Message); }
        }

        private void OpenClipsFolder()
        {
            string outDir = Path.Combine(_appDir, "output");
            Directory.CreateDirectory(outDir);
            try { Process.Start(new ProcessStartInfo("explorer.exe", outDir) { UseShellExecute = true }); }
            catch (Exception ex) { AppendLog("No se pudo abrir carpeta: " + ex.Message); }
        }

        [STAThread]
        public static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }
    }
}
