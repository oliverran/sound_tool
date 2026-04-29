using NAudio.Wave;

internal sealed record WaveInDeviceItem(int DeviceNumber, string Name)
{
    public override string ToString() => Name;
}

internal static class AudioDevices
{
    public static List<WaveInDeviceItem> GetWaveInDevices()
    {
        var list = new List<WaveInDeviceItem>
        {
            new WaveInDeviceItem(-1, "默认设备（系统默认麦克风）")
        };

        for (int i = 0; i < WaveIn.DeviceCount; i++)
        {
            var caps = WaveIn.GetCapabilities(i);
            var name = string.IsNullOrWhiteSpace(caps.ProductName) ? $"设备 {i}" : caps.ProductName;
            list.Add(new WaveInDeviceItem(i, $"{i}: {name}"));
        }

        return list;
    }
}

