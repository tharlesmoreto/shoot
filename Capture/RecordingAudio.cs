using System;
using System.Diagnostics;
using System.Runtime.InteropServices;

internal enum RecordingAudioMode { None, Computer, Microphone, Both }

internal sealed class RecordingAudio : IDisposable
{
    internal const int SampleRate = 48000;
    internal const int Channels = 2;
    internal const int BytesPerFrame = Channels * 2;
    private const int ChunkFrames = SampleRate / 50;
    private const int CaptureLag = SampleRate / 4;
    private readonly int[] mix;
    private readonly short[] chunk = new short[ChunkFrames * Channels];
    private readonly WasapiInput computer;
    private readonly WasapiInput microphone;
    private readonly int gainDivisor;
    private long origin;
    private int written;

    internal RecordingAudio(RecordingAudioMode mode, TimeSpan limit)
    {
        mix = new int[(int)(limit.TotalSeconds * SampleRate) * Channels];
        gainDivisor = mode == RecordingAudioMode.Both ? 2 : 1;
        try
        {
            if (mode == RecordingAudioMode.Computer || mode == RecordingAudioMode.Both) computer = OpenInput(true);
            if (mode == RecordingAudioMode.Microphone || mode == RecordingAudioMode.Both) microphone = OpenInput(false);
        }
        catch
        {
            Dispose();
            throw;
        }
    }

    private static WasapiInput OpenInput(bool loopback)
    {
        try { return new WasapiInput(loopback); }
        catch (COMException error) { throw InputError(loopback, error); }
        catch (UnauthorizedAccessException error) { throw InputError(loopback, error); }
    }

    private static InvalidOperationException InputError(bool loopback, Exception error)
    {
        string key = loopback ? "Não foi possível abrir a saída de áudio padrão do Windows." :
            "Não foi possível usar o microfone padrão. Confira o dispositivo e a permissão de microfone para aplicativos da área de trabalho no Windows.";
        return new InvalidOperationException(AppLanguage.Get(key), error);
    }

    internal void Start()
    {
        origin = ClockTicks();
        if (computer != null) computer.Start();
        if (microphone != null) microphone.Start();
    }

    internal void WriteAvailable(Mp4Writer writer, long videoEnd, bool final = false)
    {
        if (computer != null) computer.Drain(mix, origin, written);
        if (microphone != null) microphone.Drain(mix, origin, written);
        int end = (int)Math.Min(mix.Length / Channels, videoEnd * SampleRate / TimeSpan.TicksPerSecond);
        if (!final) end = Math.Max(0, end - CaptureLag);
        while (written < end && (final || end - written >= ChunkFrames))
        {
            int frames = Math.Min(ChunkFrames, end - written);
            for (int i = 0; i < frames * Channels; i++)
                chunk[i] = (short)(mix[written * Channels + i] / gainDivisor);
            writer.WriteAudio(chunk, written, frames);
            written += frames;
        }
    }

    private static long ClockTicks()
    {
        return (long)(Stopwatch.GetTimestamp() * ((double)TimeSpan.TicksPerSecond / Stopwatch.Frequency));
    }

    public void Dispose()
    {
        if (microphone != null) microphone.Dispose();
        if (computer != null) computer.Dispose();
    }

    private sealed class WasapiInput : IDisposable
    {
        private readonly IAudioClient client;
        private readonly IAudioCaptureClient capture;
        private short[] packet = new short[ChunkFrames * Channels];
        private int nextFrame;
        private bool started;

        internal WasapiInput(bool loopback)
        {
            var type = Type.GetTypeFromCLSID(new Guid("bcde0395-e52f-467c-8e3d-c4579291692e"), true);
            var enumerator = (IDeviceEnumerator)Activator.CreateInstance(type);
            try
            {
                IDevice device;
                enumerator.GetDefaultAudioEndpoint(loopback ? 0 : 1, 1, out device);
                try
                {
                    Guid clientId = typeof(IAudioClient).GUID;
                    device.Activate(ref clientId, 23, IntPtr.Zero, out client);
                }
                finally { Marshal.ReleaseComObject(device); }
                var format = new WaveFormat
                {
                    Tag = 1, ChannelCount = Channels, Rate = SampleRate, BytesPerSecond = SampleRate * BytesPerFrame,
                    Alignment = BytesPerFrame, BitsPerSample = 16
                };
                const uint convertPcm = 0x80000000;
                const uint highQualityResampling = 0x08000000;
                const uint loopbackFlag = 0x00020000;
                uint flags = convertPcm | highQualityResampling | (loopback ? loopbackFlag : 0);
                client.Initialize(0, flags, TimeSpan.TicksPerSecond / 2, 0, ref format, IntPtr.Zero);
                Guid captureId = typeof(IAudioCaptureClient).GUID;
                client.GetService(ref captureId, out capture);
            }
            catch
            {
                Dispose();
                throw;
            }
            finally { Marshal.ReleaseComObject(enumerator); }
        }

        internal void Start()
        {
            client.Start();
            started = true;
        }

        internal void Drain(int[] mix, long origin, int written)
        {
            const int silent = 2;
            const int invalidTimestamp = 4;
            int pending;
            capture.GetNextPacketSize(out pending);
            while (pending > 0)
            {
                IntPtr data;
                int frames, flags;
                long device, timestamp;
                capture.GetBuffer(out data, out frames, out flags, out device, out timestamp);
                try
                {
                    if ((flags & invalidTimestamp) != 0 || timestamp == 0)
                        timestamp = ClockTicks() - frames * (long)TimeSpan.TicksPerSecond / SampleRate;
                    int begin = (int)Math.Round((timestamp - origin) * (double)SampleRate / TimeSpan.TicksPerSecond);
                    if (nextFrame != 0 && Math.Abs(begin - nextFrame) <= SampleRate / 200) begin = nextFrame;
                    int first = Math.Max(Math.Max(written, nextFrame), begin);
                    int end = Math.Min(begin + frames, mix.Length / Channels);
                    if (end > first && (flags & silent) == 0 && data != IntPtr.Zero)
                    {
                        int samples = (end - first) * Channels;
                        if (packet.Length < samples) packet = new short[samples];
                        Marshal.Copy(IntPtr.Add(data, (first - begin) * BytesPerFrame), packet, 0, samples);
                        for (int i = 0; i < samples; i++) mix[first * Channels + i] += packet[i];
                    }
                    nextFrame = Math.Max(nextFrame, end);
                }
                finally { capture.ReleaseBuffer(frames); }
                capture.GetNextPacketSize(out pending);
            }
        }

        public void Dispose()
        {
            if (started)
            {
                try { client.Stop(); }
                catch (COMException) { }
                started = false;
            }
            if (capture != null) Marshal.ReleaseComObject(capture);
            if (client != null) Marshal.ReleaseComObject(client);
        }
    }

    [StructLayout(LayoutKind.Sequential, Pack = 2)]
    private struct WaveFormat
    {
        public short Tag, ChannelCount;
        public int Rate, BytesPerSecond;
        public short Alignment, BitsPerSample, ExtraSize;
    }

    [ComImport, InterfaceType(ComInterfaceType.InterfaceIsIUnknown), Guid("a95664d2-9614-4f35-a746-de8db63617e6")]
    private interface IDeviceEnumerator
    {
        void EnumAudioEndpoints(int flow, int state, out IntPtr devices);
        void GetDefaultAudioEndpoint(int flow, int role, out IDevice device);
    }

    [ComImport, InterfaceType(ComInterfaceType.InterfaceIsIUnknown), Guid("d666063f-1587-4e43-81f1-b948e807363f")]
    private interface IDevice
    {
        void Activate(ref Guid id, int context, IntPtr parameters, out IAudioClient client);
    }

    [ComImport, InterfaceType(ComInterfaceType.InterfaceIsIUnknown), Guid("1cb9ad4c-dbfa-4c32-b178-c2f568a703b2")]
    private interface IAudioClient
    {
        void Initialize(int shareMode, uint flags, long bufferDuration, long periodicity, ref WaveFormat format, IntPtr session);
        void GetBufferSize(out int frames);
        void GetStreamLatency(out long latency);
        void GetCurrentPadding(out int frames);
        void IsFormatSupported(int shareMode, ref WaveFormat format, out IntPtr closestMatch);
        void GetMixFormat(out IntPtr format);
        void GetDevicePeriod(out long defaultPeriod, out long minimumPeriod);
        void Start();
        void Stop();
        void Reset();
        void SetEventHandle(IntPtr handle);
        void GetService(ref Guid id, out IAudioCaptureClient capture);
    }

    [ComImport, InterfaceType(ComInterfaceType.InterfaceIsIUnknown), Guid("c8adbd64-e71e-48a0-a4de-185c395cd317")]
    private interface IAudioCaptureClient
    {
        void GetBuffer(out IntPtr data, out int frames, out int flags, out long devicePosition, out long qpcPosition);
        void ReleaseBuffer(int frames);
        void GetNextPacketSize(out int frames);
    }
}
