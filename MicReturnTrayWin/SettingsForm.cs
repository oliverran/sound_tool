using System.Globalization;
using NAudio.Wave;

internal sealed class SettingsForm : Form
{
    private readonly CheckBox enabledCheck = new();
    private readonly ComboBox deviceCombo = new();
    private readonly TrackBar thresholdTrack = new();
    private readonly TrackBar cooldownTrack = new();
    private readonly Label thresholdLabel = new();
    private readonly Label cooldownLabel = new();
    private readonly ProgressBar levelBar = new();
    private readonly Label levelLabel = new();
    private readonly Label statusLabel = new();
    private readonly Label triggerCountLabel = new();
    private readonly Button testButton = new();

    public event Action<bool>? ListeningEnabledChanged;
    public event Action<int>? DeviceNumberChanged;
    public event Action<double>? ThresholdChanged;
    public event Action<int>? CooldownChanged;

    public SettingsForm()
    {
        Text = "MicReturnTrayWin";
        Font = new Font("Segoe UI", 10F);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(480, 420);

        enabledCheck.Text = "开启监听（敲击/动作声触发 Enter）";
        enabledCheck.AutoSize = true;
        enabledCheck.CheckedChanged += (_, _) => ListeningEnabledChanged?.Invoke(enabledCheck.Checked);

        testButton.Text = "测试：发送一次 Enter";
        testButton.AutoSize = true;
        testButton.Click += (_, _) =>
        {
            if (KeyInjector.TrySendEnter(out var error))
            {
                MessageBox.Show(this, "已发送 Enter（回车）。", "测试成功", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            MessageBox.Show(
                this,
                $"发送失败（Win32Error={error}）。\r\n\r\n如果你正在把焦点放在“以管理员身份运行”的窗口（例如管理员 PowerShell/管理员程序），普通权限程序无法注入按键。\r\n请切换到普通窗口再点测试；如果必须对管理员窗口生效，请以管理员运行本工具。",
                "测试失败",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning
            );
        };

        var deviceTitle = new Label { AutoSize = true, Text = "输入设备" };
        deviceCombo.DropDownStyle = ComboBoxStyle.DropDownList;
        deviceCombo.Width = 320;
        deviceCombo.SelectedIndexChanged += (_, _) =>
        {
            if (deviceCombo.SelectedItem is WaveInDeviceItem item)
                DeviceNumberChanged?.Invoke(item.DeviceNumber);
        };

        var thresholdTitle = new Label { AutoSize = true, Text = "灵敏度阈值" };
        thresholdLabel.AutoSize = true;
        thresholdLabel.TextAlign = ContentAlignment.MiddleRight;

        thresholdTrack.Dock = DockStyle.Fill;
        thresholdTrack.Minimum = -60;
        thresholdTrack.Maximum = -10;
        thresholdTrack.TickFrequency = 5;
        thresholdTrack.SmallChange = 1;
        thresholdTrack.LargeChange = 5;
        thresholdTrack.ValueChanged += (_, _) =>
        {
            ThresholdChanged?.Invoke(thresholdTrack.Value);
            RefreshThresholdLabel(thresholdTrack.Value);
        };

        var thresholdHelp = new Label
        {
            AutoSize = true,
            ForeColor = SystemColors.GrayText,
            Text = "阈值越低越灵敏；阈值越高越不容易触发（建议先敲桌子观察“当前音量”）"
        };

        var cooldownTitle = new Label { AutoSize = true, Text = "冷却时间" };
        cooldownLabel.AutoSize = true;
        cooldownLabel.TextAlign = ContentAlignment.MiddleRight;

        cooldownTrack.Dock = DockStyle.Fill;
        cooldownTrack.Minimum = 100;
        cooldownTrack.Maximum = 1500;
        cooldownTrack.TickFrequency = 100;
        cooldownTrack.SmallChange = 50;
        cooldownTrack.LargeChange = 100;
        cooldownTrack.ValueChanged += (_, _) =>
        {
            CooldownChanged?.Invoke(cooldownTrack.Value);
            RefreshCooldownLabel(cooldownTrack.Value);
        };

        var cooldownHelp = new Label
        {
            AutoSize = true,
            ForeColor = SystemColors.GrayText,
            Text = "触发后在冷却时间内不会再次触发，避免连续回车"
        };

        var levelTitle = new Label { AutoSize = true, Text = "当前音量" };
        levelLabel.AutoSize = true;
        levelLabel.TextAlign = ContentAlignment.MiddleRight;

        statusLabel.AutoSize = true;
        statusLabel.ForeColor = SystemColors.GrayText;
        statusLabel.Text = "未监听";

        triggerCountLabel.AutoSize = true;
        triggerCountLabel.ForeColor = SystemColors.GrayText;
        triggerCountLabel.Text = "触发次数：0";

        levelBar.Dock = DockStyle.Fill;
        levelBar.Height = 18;
        levelBar.Minimum = 0;
        levelBar.Maximum = 100;

        var header = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            ColumnCount = 2,
            RowCount = 1,
            Padding = new Padding(16, 16, 16, 8)
        };
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        header.Controls.Add(enabledCheck, 0, 0);
        header.Controls.Add(testButton, 1, 0);

        var grid = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            ColumnCount = 2,
            Padding = new Padding(16, 8, 16, 16)
        };
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

        grid.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        grid.Controls.Add(deviceTitle, 0, 0);
        grid.Controls.Add(deviceCombo, 1, 0);

        grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 10));
        grid.Controls.Add(new Panel { Height = 10, Dock = DockStyle.Top }, 0, 1);
        grid.SetColumnSpan(grid.GetControlFromPosition(0, 1)!, 2);

        grid.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        grid.Controls.Add(thresholdTitle, 0, 2);
        grid.Controls.Add(thresholdLabel, 1, 2);

        grid.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        grid.SetColumnSpan(thresholdTrack, 2);
        grid.Controls.Add(thresholdTrack, 0, 3);

        grid.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        grid.SetColumnSpan(thresholdHelp, 2);
        grid.Controls.Add(thresholdHelp, 0, 4);

        grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 12));
        grid.Controls.Add(new Panel { Height = 12, Dock = DockStyle.Top }, 0, 5);
        grid.SetColumnSpan(grid.GetControlFromPosition(0, 5)!, 2);

        grid.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        grid.Controls.Add(cooldownTitle, 0, 6);
        grid.Controls.Add(cooldownLabel, 1, 6);

        grid.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        grid.SetColumnSpan(cooldownTrack, 2);
        grid.Controls.Add(cooldownTrack, 0, 7);

        grid.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        grid.SetColumnSpan(cooldownHelp, 2);
        grid.Controls.Add(cooldownHelp, 0, 8);

        grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 12));
        grid.Controls.Add(new Panel { Height = 12, Dock = DockStyle.Top }, 0, 9);
        grid.SetColumnSpan(grid.GetControlFromPosition(0, 9)!, 2);

        grid.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        grid.Controls.Add(levelTitle, 0, 10);
        grid.Controls.Add(levelLabel, 1, 10);

        grid.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        grid.SetColumnSpan(levelBar, 2);
        grid.Controls.Add(levelBar, 0, 11);

        grid.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        grid.SetColumnSpan(statusLabel, 2);
        grid.Controls.Add(statusLabel, 0, 12);

        grid.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        grid.SetColumnSpan(triggerCountLabel, 2);
        grid.Controls.Add(triggerCountLabel, 0, 13);

        Controls.Add(grid);
        Controls.Add(header);
    }

    public void SetEnabledState(bool enabled)
    {
        enabledCheck.Checked = enabled;
    }

    public void SetDevices(List<WaveInDeviceItem> devices, int selectedDeviceNumber)
    {
        deviceCombo.BeginUpdate();
        deviceCombo.Items.Clear();
        foreach (var d in devices)
            deviceCombo.Items.Add(d);
        deviceCombo.EndUpdate();

        for (int i = 0; i < deviceCombo.Items.Count; i++)
        {
            if (deviceCombo.Items[i] is WaveInDeviceItem item && item.DeviceNumber == selectedDeviceNumber)
            {
                deviceCombo.SelectedIndex = i;
                return;
            }
        }
        deviceCombo.SelectedIndex = 0;
    }

    public void SetStatus(string status)
    {
        if (InvokeRequired)
        {
            BeginInvoke(() => SetStatus(status));
            return;
        }
        if (IsDisposed || Disposing)
            return;
        statusLabel.Text = status;
    }

    public void SetTriggerCount(int count)
    {
        if (InvokeRequired)
        {
            BeginInvoke(() => SetTriggerCount(count));
            return;
        }
        if (IsDisposed || Disposing)
            return;
        triggerCountLabel.Text = $"触发次数：{count}";
    }

    public void SetInitialValues(double thresholdDb, int cooldownMs)
    {
        thresholdTrack.Value = (int)Math.Round(thresholdDb);
        cooldownTrack.Value = cooldownMs;
        RefreshThresholdLabel(thresholdTrack.Value);
        RefreshCooldownLabel(cooldownTrack.Value);
    }

    public void UpdateLevel(double db)
    {
        if (InvokeRequired)
        {
            BeginInvoke(() => UpdateLevel(db));
            return;
        }

        if (IsDisposed || Disposing)
            return;

        var norm = Normalize(db, -60, -10);
        var v = (int)Math.Round(norm * 100);
        if (v < levelBar.Minimum) v = levelBar.Minimum;
        if (v > levelBar.Maximum) v = levelBar.Maximum;
        levelBar.Value = v;
        levelLabel.Text = $"{((int)Math.Round(db, MidpointRounding.AwayFromZero)).ToString(CultureInfo.InvariantCulture)} dB";
    }

    private static double Normalize(double v, double min, double max)
    {
        var x = (v - min) / (max - min);
        if (x < 0) x = 0;
        if (x > 1) x = 1;
        return x;
    }

    private void RefreshThresholdLabel(int db)
    {
        thresholdLabel.Text = $"{db} dB";
    }

    private void RefreshCooldownLabel(int ms)
    {
        cooldownLabel.Text = $"{ms} ms";
    }
}

