internal sealed class TrayAppContext : ApplicationContext
{
    private readonly NotifyIcon trayIcon;
    private readonly ToolStripMenuItem enabledItem;
    private readonly ToolStripMenuItem settingsItem;
    private readonly ToolStripMenuItem openLogItem;
    private readonly ToolStripMenuItem exitItem;

    private readonly AudioTriggerEngine audio = new();
    private readonly Config config;
    private readonly SettingsForm settingsForm = new();
    private bool isExiting;
    private bool syncingEnabled;
    private int triggerCount;
    private long lastInjectErrorTick;

    public TrayAppContext()
    {
        config = ConfigStore.Load();

        enabledItem = new ToolStripMenuItem("开启监听") { CheckOnClick = true };
        settingsItem = new ToolStripMenuItem("设置…");
        openLogItem = new ToolStripMenuItem("打开日志");
        exitItem = new ToolStripMenuItem("退出");

        enabledItem.CheckedChanged += (_, _) =>
        {
            if (syncingEnabled)
                return;
            syncingEnabled = true;
            settingsForm.SetEnabledState(enabledItem.Checked);
            syncingEnabled = false;

            config.Enabled = enabledItem.Checked;
            ApplyEnabledState();
            ConfigStore.Save(config);
        };

        settingsItem.Click += (_, _) => ShowSettings();
        openLogItem.Click += (_, _) => OpenLog();
        exitItem.Click += (_, _) => Exit();

        var menu = new ContextMenuStrip();
        menu.Items.Add(enabledItem);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(settingsItem);
        menu.Items.Add(openLogItem);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(exitItem);

        trayIcon = new NotifyIcon
        {
            Text = "MicReturnTrayWin",
            Icon = SystemIcons.Application,
            Visible = true,
            ContextMenuStrip = menu
        };
        trayIcon.DoubleClick += (_, _) => ShowSettings();

        Logger.Info("App started");

        audio.LevelDbChanged += db => settingsForm.UpdateLevel(db);
        audio.StatusChanged += s => settingsForm.SetStatus(s);
        audio.Triggered += () =>
        {
            triggerCount++;
            settingsForm.SetTriggerCount(triggerCount);
            if (!KeyInjector.TrySendEnter(out var error))
            {
                settingsForm.SetStatus($"按键注入失败（Win32Error={error}）");
                var now = Environment.TickCount64;
                if ((now - lastInjectErrorTick) > 3000)
                {
                    lastInjectErrorTick = now;
                    trayIcon.ShowBalloonTip(
                        3000,
                        "回车注入失败",
                        $"Win32Error={error}。如果当前前台窗口是“以管理员身份运行”，需要以管理员运行本工具才能注入。",
                        ToolTipIcon.Warning
                    );
                }
                Logger.Error($"SendInput failed: {error}");
            }
        };

        settingsForm.FormClosing += (_, e) =>
        {
            if (isExiting)
                return;
            e.Cancel = true;
            settingsForm.Hide();
        };
        settingsForm.ListeningEnabledChanged += enabled =>
        {
            if (syncingEnabled)
                return;
            syncingEnabled = true;
            enabledItem.Checked = enabled;
            syncingEnabled = false;

            config.Enabled = enabled;
            ApplyEnabledState();
            ConfigStore.Save(config);
        };
        settingsForm.DeviceNumberChanged += deviceNumber =>
        {
            config.DeviceNumber = deviceNumber;
            audio.DeviceNumber = deviceNumber;
            ConfigStore.Save(config);
        };
        settingsForm.ThresholdChanged += v =>
        {
            config.ThresholdDb = v;
            audio.ThresholdDb = v;
            ConfigStore.Save(config);
        };
        settingsForm.CooldownChanged += v =>
        {
            config.CooldownMs = v;
            audio.CooldownMs = v;
            ConfigStore.Save(config);
        };

        config.Enabled = false;
        ConfigStore.Save(config);
        enabledItem.Checked = false;
        var devices = AudioDevices.GetWaveInDevices();
        settingsForm.SetDevices(devices, config.DeviceNumber);
        audio.DeviceNumber = config.DeviceNumber;
        audio.ThresholdDb = config.ThresholdDb;
        audio.CooldownMs = config.CooldownMs;
        settingsForm.SetEnabledState(false);
        settingsForm.SetInitialValues(config.ThresholdDb, config.CooldownMs);
        settingsForm.SetTriggerCount(triggerCount);

        ApplyEnabledState();
    }

    private void ApplyEnabledState()
    {
        if (config.Enabled)
        {
            try
            {
                audio.Start();
                trayIcon.Text = "MicReturnTrayWin（监听中）";
            }
            catch (Exception ex)
            {
                config.Enabled = false;
                enabledItem.Checked = false;
                trayIcon.Text = "MicReturnTrayWin";
                trayIcon.ShowBalloonTip(3000, "无法启动麦克风采集", ex.Message, ToolTipIcon.Error);
            }
        }
        else
        {
            audio.Stop();
            trayIcon.Text = "MicReturnTrayWin";
        }
    }

    private void ShowSettings()
    {
        if (!settingsForm.Visible)
            settingsForm.Show();
        settingsForm.Activate();
    }

    private void Exit()
    {
        isExiting = true;
        Logger.Info("App exiting");
        trayIcon.Visible = false;
        trayIcon.Dispose();
        audio.Dispose();
        settingsForm.Close();
        ExitThread();
    }

    private void OpenLog()
    {
        try
        {
            var path = Logger.LogPath;
            if (!File.Exists(path))
                File.WriteAllText(path, "");
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
            {
                FileName = path,
                UseShellExecute = true
            });
        }
        catch (Exception ex)
        {
            trayIcon.ShowBalloonTip(3000, "无法打开日志", ex.Message, ToolTipIcon.Error);
        }
    }
}

