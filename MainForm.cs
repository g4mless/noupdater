namespace NoUpdater;

public partial class MainForm : Form
{
    private CheckBox toggleCheckBox = null!;
    private Label statusLabel = null!;
    private Label descriptionLabel = null!;
    private Label infoLabel = null!;
    private bool isWindowsUpdateDisabled;

    public MainForm()
    {
        InitializeComponent();
        InitializeCustomComponents();
        LoadCurrentStatus();
    }

    private void InitializeCustomComponents()
    {
        // Form settings
        this.Text = "NoUpdater";
        this.Size = new Size(340, 260);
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

        // Toggle checkbox (styled as toggle)
        toggleCheckBox = new CheckBox
        {
            Location = new Point(20, 60),
            Size = new Size(120, 24),
            Appearance = Appearance.Button,
            FlatStyle = FlatStyle.Flat,
            TextAlign = ContentAlignment.MiddleCenter,
            Font = new Font("Segoe UI", 9)
        };
        toggleCheckBox.FlatAppearance.BorderSize = 0;
        toggleCheckBox.CheckedChanged += ToggleCheckBox_CheckedChanged;
        this.Controls.Add(toggleCheckBox);

        // Status label
        statusLabel = new Label
        {
            Location = new Point(150, 63),
            AutoSize = true,
            Font = new Font("Segoe UI", 9, FontStyle.Bold)
        };
        this.Controls.Add(statusLabel);

        // Separator
        var separator = new Label
        {
            BorderStyle = BorderStyle.Fixed3D,
            Location = new Point(20, 100),
            Size = new Size(280, 2)
        };
        this.Controls.Add(separator);

        // Description label
        descriptionLabel = new Label
        {
            Text = "This software does:",
            Location = new Point(20, 115),
            AutoSize = true,
            Font = new Font("Segoe UI", 9)
        };
        this.Controls.Add(descriptionLabel);

        // Info label
        infoLabel = new Label
        {
            Location = new Point(20, 135),
            Size = new Size(280, 80),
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
        toggleCheckBox.Checked = isWindowsUpdateDisabled;
        
        if (isWindowsUpdateDisabled)
        {
            toggleCheckBox.Text = "Disabled";
            toggleCheckBox.BackColor = Color.FromArgb(0, 99, 177); // Blue
            toggleCheckBox.ForeColor = Color.White;
            statusLabel.Text = "Disabled";
            statusLabel.ForeColor = Color.FromArgb(0, 99, 177);
        }
        else
        {
            toggleCheckBox.Text = "Running";
            toggleCheckBox.BackColor = Color.FromArgb(220, 53, 69); // Red
            toggleCheckBox.ForeColor = Color.White;
            statusLabel.Text = "Running";
            statusLabel.ForeColor = Color.FromArgb(220, 53, 69);
        }
    }

    private void ToggleCheckBox_CheckedChanged(object? sender, EventArgs e)
    {
        bool targetState = toggleCheckBox.Checked;

        if (targetState)
        {
            // Disable Windows Update
            if (ExecuteDisableScript())
            {
                isWindowsUpdateDisabled = true;
                MessageBox.Show("Windows Update disabled successfully.", "Success", 
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            else
            {
                toggleCheckBox.CheckedChanged -= ToggleCheckBox_CheckedChanged;
                toggleCheckBox.Checked = false;
                toggleCheckBox.CheckedChanged += ToggleCheckBox_CheckedChanged;
                MessageBox.Show("Failed to disable Windows Update. Please run as Administrator.", 
                    "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
        }
        else
        {
            // Enable Windows Update
            if (ExecuteEnableScript())
            {
                isWindowsUpdateDisabled = false;
                MessageBox.Show("Windows Update restored successfully.", "Success", 
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            else
            {
                toggleCheckBox.CheckedChanged -= ToggleCheckBox_CheckedChanged;
                toggleCheckBox.Checked = true;
                toggleCheckBox.CheckedChanged += ToggleCheckBox_CheckedChanged;
                MessageBox.Show("Failed to restore Windows Update. Please run as Administrator.", 
                    "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
        }

        UpdateUI();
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
        try
        {
            var startInfo = new System.Diagnostics.ProcessStartInfo
            {
                FileName = "powershell.exe",
                Arguments = $"-ExecutionPolicy Bypass -Command \"{script.Replace("\"", "`\"")}\"",
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                Verb = "runas" // This ensures it runs with admin privileges
            };

            using var process = System.Diagnostics.Process.Start(startInfo);
            if (process == null)
                return false;

            process.WaitForExit();
            return process.ExitCode == 0;
        }
        catch
        {
            return false;
        }
    }
}
