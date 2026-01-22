namespace NoUpdater;

public partial class MainForm : Form
{
    private RadioButton disableRadioButton = null!;
    private RadioButton enableRadioButton = null!;
    private Button applyButton = null!;
    private Label statusLabel = null!;
    private Label descriptionLabel = null!;
    private Label infoLabel = null!;
    private bool isWindowsUpdateDisabled;

    public MainForm()
    {
        try
        {
            InitializeComponent();
            InitializeCustomComponents();
            LoadCurrentStatus();
            CheckAdminPrivileges();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error initializing form: {ex.Message}\n\nStack trace:\n{ex.StackTrace}", 
                "Initialization Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            throw;
        }
    }

    private void CheckAdminPrivileges()
    {
        bool isAdmin = new System.Security.Principal.WindowsPrincipal(
            System.Security.Principal.WindowsIdentity.GetCurrent())
            .IsInRole(System.Security.Principal.WindowsBuiltInRole.Administrator);

        if (!isAdmin)
        {
            MessageBox.Show(
                "This application is not running with Administrator privileges.\n\n" +
                "To modify Windows Update settings, please run this application as Administrator.",
                "Administrator Required",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
        }
    }

    private void InitializeCustomComponents()
    {
        // Form settings
        this.Text = "NoUpdater";
        this.Size = new Size(340, 280);
        this.FormBorderStyle = FormBorderStyle.FixedSingle;
        this.MaximizeBox = false;
        this.StartPosition = FormStartPosition.CenterScreen;

        // Load icon
        try
        {
            this.Icon = new Icon("icon.ico");
        }
        catch
        {
            // Icon file not found, continue without it
        }

        // Title label
        var titleLabel = new Label
        {
            Text = "NoUpdater",
            Font = new Font("Segoe UI", 14, FontStyle.Bold),
            Location = new Point(20, 20),
            AutoSize = true
        };
        this.Controls.Add(titleLabel);

        // Status label
        statusLabel = new Label
        {
            Location = new Point(20, 50),
            AutoSize = true,
            Font = new Font("Segoe UI", 9, FontStyle.Bold)
        };
        this.Controls.Add(statusLabel);

        // Radio buttons group
        var radioGroupBox = new GroupBox
        {
            Text = "Windows Update Control",
            Location = new Point(20, 75),
            Size = new Size(280, 60),
            Font = new Font("Segoe UI", 9)
        };
        this.Controls.Add(radioGroupBox);

        disableRadioButton = new RadioButton
        {
            Text = "Disable Windows Update",
            Location = new Point(10, 20),
            AutoSize = true,
            Font = new Font("Segoe UI", 9)
        };
        radioGroupBox.Controls.Add(disableRadioButton);

        enableRadioButton = new RadioButton
        {
            Text = "Enable Windows Update",
            Location = new Point(10, 38),
            AutoSize = true,
            Font = new Font("Segoe UI", 9)
        };
        radioGroupBox.Controls.Add(enableRadioButton);

        // Apply button
        applyButton = new Button
        {
            Text = "Apply",
            Location = new Point(220, 145),
            Size = new Size(80, 28),
            Font = new Font("Segoe UI", 9),
            BackColor = Color.FromArgb(0, 120, 215),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat
        };
        applyButton.FlatAppearance.BorderSize = 0;
        applyButton.Click += ApplyButton_Click;
        this.Controls.Add(applyButton);

        // Separator
        var separator = new Label
        {
            BorderStyle = BorderStyle.Fixed3D,
            Location = new Point(20, 185),
            Size = new Size(280, 2)
        };
        this.Controls.Add(separator);

        // Description label
        descriptionLabel = new Label
        {
            Text = "This software does:",
            Location = new Point(20, 195),
            AutoSize = true,
            Font = new Font("Segoe UI", 9)
        };
        this.Controls.Add(descriptionLabel);

        // Info label
        infoLabel = new Label
        {
            Location = new Point(20, 215),
            Size = new Size(280, 50),
            Font = new Font("Segoe UI", 8),
            Text = "- Service disable (wuauserv, UsoSvc, WaaSMedicSvc, BITS, DoSvc)\n" +
                   "- Policies: NoAutoUpdate, WSUS redirection, block WU internet\n" +
                   "- Disable Update Orchestrator and WaaS Medic tasks"
        };
        this.Controls.Add(infoLabel);
    }

    private void LoadCurrentStatus()
    {
        isWindowsUpdateDisabled = ReadWindowsUpdateStatus();
        UpdateUI();
    }

    private void UpdateUI()
    {
        // Update radio buttons based on current status
        if (isWindowsUpdateDisabled)
        {
            disableRadioButton.Checked = true;
            statusLabel.Text = "Current Status: Windows Update is Disabled";
            statusLabel.ForeColor = Color.FromArgb(0, 99, 177);
        }
        else
        {
            enableRadioButton.Checked = true;
            statusLabel.Text = "Current Status: Windows Update is Running";
            statusLabel.ForeColor = Color.FromArgb(220, 53, 69);
        }
    }

    private void ApplyButton_Click(object? sender, EventArgs e)
    {
        // Determine what action to take based on radio button selection
        bool wantsDisabled = disableRadioButton.Checked;

        // If already in desired state, do nothing
        if (wantsDisabled == isWindowsUpdateDisabled)
        {
            MessageBox.Show("Windows Update is already in the desired state.", "No Change Needed",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        // Disable the apply button during operation
        applyButton.Enabled = false;
        this.Cursor = Cursors.WaitCursor;

        try
        {
            bool success;
            if (wantsDisabled)
            {
                // Disable Windows Update
                success = ExecuteDisableScript();
                if (success)
                {
                    isWindowsUpdateDisabled = true;
                    UpdateUI();
                    MessageBox.Show("Windows Update has been disabled successfully.", "Success",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                else
                {
                    MessageBox.Show("Failed to disable Windows Update.\n\nPlease ensure you are running as Administrator.",
                        "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            else
            {
                // Enable Windows Update
                success = ExecuteEnableScript();
                if (success)
                {
                    isWindowsUpdateDisabled = false;
                    UpdateUI();
                    MessageBox.Show("Windows Update has been restored successfully.", "Success",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                else
                {
                    MessageBox.Show("Failed to restore Windows Update.\n\nPlease ensure you are running as Administrator.",
                        "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }
        finally
        {
            applyButton.Enabled = true;
            this.Cursor = Cursors.Default;
        }
    }

    private bool ReadWindowsUpdateStatus()
    {
        try
        {
            using var key = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(
                @"SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate\AU");
            
            if (key != null)
            {
                var value = key.GetValue("NoAutoUpdate");
                if (value is int intValue)
                {
                    return intValue == 1;
                }
            }
        }
        catch
        {
            // If we can't read the registry, assume it's not disabled
        }

        return false;
    }

    private bool ExecuteDisableScript()
    {
        string script = GetEmbeddedResource("NoUpdater.disable.ps1");
        return RunPowerShellScript(script);
    }

    private bool ExecuteEnableScript()
    {
        string script = GetEmbeddedResource("NoUpdater.enable.ps1");
        return RunPowerShellScript(script);
    }

    private string GetEmbeddedResource(string resourceName)
    {
        var assembly = System.Reflection.Assembly.GetExecutingAssembly();
        using var stream = assembly.GetManifestResourceStream(resourceName);
        if (stream == null)
            throw new Exception($"Resource {resourceName} not found");
        
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }

    private bool RunPowerShellScript(string script)
    {
        string tempScriptPath = "";
        try
        {
            // Write script to a temporary file
            tempScriptPath = Path.Combine(Path.GetTempPath(), $"noupdater_{Guid.NewGuid()}.ps1");
            File.WriteAllText(tempScriptPath, script);

            var startInfo = new System.Diagnostics.ProcessStartInfo
            {
                FileName = "powershell.exe",
                Arguments = $"-ExecutionPolicy Bypass -NoProfile -File \"{tempScriptPath}\"",
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };

            using var process = System.Diagnostics.Process.Start(startInfo);
            if (process == null)
                return false;

            process.WaitForExit();
            
            // Read output for debugging
            string output = process.StandardOutput.ReadToEnd();
            string error = process.StandardError.ReadToEnd();
            
            if (process.ExitCode != 0 && !string.IsNullOrEmpty(error))
            {
                MessageBox.Show($"PowerShell error:\n{error}", "Script Error", 
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            
            return process.ExitCode == 0;
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error executing PowerShell: {ex.Message}", "Error", 
                MessageBoxButtons.OK, MessageBoxIcon.Error);
            return false;
        }
        finally
        {
            // Clean up temp file
            try
            {
                if (!string.IsNullOrEmpty(tempScriptPath) && File.Exists(tempScriptPath))
                {
                    File.Delete(tempScriptPath);
                }
            }
            catch
            {
                // Ignore cleanup errors
            }
        }
    }
}
