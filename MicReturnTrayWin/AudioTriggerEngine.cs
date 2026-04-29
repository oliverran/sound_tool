using NAudio.Wave;

internal sealed class AudioTriggerEngine : IDisposable
{
    public event Action<double>? LevelDbChanged;
    public event Action? Triggered;
    public event Action<string>? StatusChanged;

    public bool Enabled { get; private set; }
    public double ThresholdDb { get; set; } = -25;
    public int CooldownMs { get; set; } = 500;
    public int DeviceNumber
    {
        get => deviceNumber;
        set
        {
            if (deviceNumber == value)
                return;
            deviceNumber = value;
            if (Enabled)
            {
                Stop();
                Start();
            }
        }
    }

    private WaveInEvent? waveIn;
    private long lastFireTick;
    private int deviceNumber = -1;
    private long lastNonZeroAudioTick;

    public void Start()
    {
        if (Enabled)
            return;

        try
        {
            waveIn = new WaveInEvent
            {
                DeviceNumber = DeviceNumber,
                WaveFormat = new WaveFormat(44100, 1),
                BufferMilliseconds = 30
            };
            waveIn.DataAvailable += OnDataAvailable;
            waveIn.RecordingStopped += OnRecordingStopped;
            waveIn.StartRecording();
            Enabled = true;
            lastNonZeroAudioTick = Environment.TickCount64;
            StatusChanged?.Invoke($"采集中（设备 {DeviceNumber}）");
        }
        catch (Exception ex)
        {
            Stop();
            StatusChanged?.Invoke($"启动失败：{ex.Message}");
            throw;
        }
    }

    public void Stop()
    {
        Enabled = false;
        if (waveIn != null)
        {
            waveIn.DataAvailable -= OnDataAvailable;
            waveIn.RecordingStopped -= OnRecordingStopped;
            try { waveIn.StopRecording(); } catch { }
            waveIn.Dispose();
            waveIn = null;
        }
        LevelDbChanged?.Invoke(-100);
        StatusChanged?.Invoke("未监听");
    }

    private void OnRecordingStopped(object? sender, StoppedEventArgs e)
    {
        Enabled = false;
        if (e.Exception != null)
            StatusChanged?.Invoke($"采集停止：{e.Exception.Message}");
        else
            StatusChanged?.Invoke("采集停止");
    }

    private void OnDataAvailable(object? sender, WaveInEventArgs e)
    {
        if (!Enabled)
            return;

        try
        {
            var peak = PeakFromPcm16(e.Buffer, e.BytesRecorded);
            var db = DbFromPeak(peak);
            LevelDbChanged?.Invoke(db);

            var now = Environment.TickCount64;
            if (peak > 0.0001)
                lastNonZeroAudioTick = now;
            else if ((now - lastNonZeroAudioTick) > 2000)
                StatusChanged?.Invoke("采集中（音量始终为 0：可能选错麦克风或被系统隐私阻止）");

            if (db > ThresholdDb && (now - lastFireTick) >= CooldownMs)
            {
                lastFireTick = now;
                Triggered?.Invoke();
            }
        }
        catch (Exception ex)
        {
            Logger.Error(ex);
            StatusChanged?.Invoke($"采集异常：{ex.Message}");
        }
    }

    private static double PeakFromPcm16(byte[] buffer, int bytesRecorded)
    {
        int samples = bytesRecorded / 2;
        short sample;
        double peak = 0;

        for (int i = 0; i < samples; i++)
        {
            sample = (short)(buffer[2 * i] | (buffer[2 * i + 1] << 8));
            var v = Math.Abs(sample) / 32768.0;
            if (v > peak)
                peak = v;
        }

        return peak;
    }

    private static double DbFromPeak(double peak)
    {
        const double minAmp = 0.000001;
        var clamped = Math.Max(peak, minAmp);
        var db = 20.0 * Math.Log10(clamped);
        if (db < -100) db = -100;
        if (db > 0) db = 0;
        return db;
    }

    public void Dispose()
    {
        Stop();
    }
}

