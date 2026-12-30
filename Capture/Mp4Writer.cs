using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

internal sealed class Mp4Writer : IDisposable
{
    private static readonly Guid MajorType = new Guid("48eba18e-f8c9-4687-bf11-0a74c9f96a8f");
    private static readonly Guid Subtype = new Guid("f7e34c9a-42e8-4714-b74b-cb29d72c35e5");
    private static readonly Guid FrameSize = new Guid("1652c33d-d6b2-4012-b834-72030849a37d");
    private static readonly Guid FrameRate = new Guid("c459a2e8-3d2c-4e44-b132-fee5156c7bb0");
    private static readonly Guid PixelAspect = new Guid("c6376a1e-8d0a-4027-be45-6d9a0ad39bb6");
    private static readonly Guid Interlace = new Guid("e2724bb8-e676-4806-b4b2-a8d6efb44ccd");
    private static readonly Guid Bitrate = new Guid("20332624-fb0d-4d9e-bd0d-cbf6786c102e");
    private static readonly Guid VideoProfile = new Guid("ad76a80b-2d5c-4e0b-b375-64e520137036");
    private static readonly Guid Stride = new Guid("644b4e48-1e02-4516-b0eb-c01ca9d49ac6");
    private static readonly Guid AudioChannels = new Guid("37e48bf5-645e-4c5b-89de-ada9e29b696a");
    private static readonly Guid AudioRate = new Guid("5faeeae7-0290-4c31-9e8a-c534f68d9dba");
    private static readonly Guid AudioBits = new Guid("f2deb57f-40fa-4764-aa33-ed4f2d1ff669");
    private static readonly Guid AudioBytes = new Guid("1aab75c8-cfef-451c-ab95-ac034b8e1731");
    private static readonly Guid AudioAlignment = new Guid("322de230-9eeb-43bd-ab7a-ff412251541d");
    private static readonly Guid Video = MediaGuid(0x73646976);
    private static readonly Guid H264 = MediaGuid(0x34363248);
    private static readonly Guid Rgb32 = MediaGuid(22);
    private readonly Size size;
    private ISinkWriter writer;
    private int stream;
    private int audioStream;
    private bool initialized;

    internal Mp4Writer(string path, Size size, int fps) : this(path, size, fps, false) { }

    internal Mp4Writer(string path, Size size, int fps, bool audio) : this(path, size, fps, audio, 1, 192) { }

    internal Mp4Writer(string path, Size size, int fps, bool audio, int videoQuality, int audioKbps)
    {
        this.size = size;
        Check(MFStartup(0x00020070, 0));
        initialized = true;
        try
        {
            Check(MFCreateSinkWriterFromURL(path, IntPtr.Zero, IntPtr.Zero, out writer));
            IntPtr output = CreateType(H264, fps, TargetBitrate(fps, videoQuality));
            try { Check(writer.AddStream(output, out stream)); }
            finally { Marshal.Release(output); }
            IntPtr input = CreateType(Rgb32, fps, 0);
            try { Check(writer.SetInputMediaType(stream, input, IntPtr.Zero)); }
            finally { Marshal.Release(input); }
            if (audio)
            {
                output = CreateAudioType(audioKbps * 125);
                try { Check(writer.AddStream(output, out audioStream)); }
                finally { Marshal.Release(output); }
                input = CreateAudioType(0);
                try { Check(writer.SetInputMediaType(audioStream, input, IntPtr.Zero)); }
                finally { Marshal.Release(input); }
            }
            Check(writer.BeginWriting());
        }
        catch
        {
            Dispose();
            throw;
        }
    }

    private static IntPtr CreateAudioType(int encodedBytesPerSecond)
    {
        bool encoded = encodedBytesPerSecond > 0;
        IntPtr type;
        Check(MFCreateMediaType(out type));
        try
        {
            var guid = Method<SetGuid>(type, 24);
            var number = Method<SetNumber>(type, 21);
            Check(guid(type, MajorType, MediaGuid(0x73647561)));
            Check(guid(type, Subtype, MediaGuid(encoded ? 0x1610 : 1)));
            Check(number(type, AudioChannels, RecordingAudio.Channels));
            Check(number(type, AudioRate, RecordingAudio.SampleRate));
            Check(number(type, AudioBits, 16));
            Check(number(type, AudioBytes, encoded ? encodedBytesPerSecond : RecordingAudio.SampleRate * RecordingAudio.BytesPerFrame));
            if (!encoded) Check(number(type, AudioAlignment, RecordingAudio.BytesPerFrame));
            return type;
        }
        catch
        {
            Marshal.Release(type);
            throw;
        }
    }

    private IntPtr CreateType(Guid format, int fps, int bitrate)
    {
        IntPtr type;
        Check(MFCreateMediaType(out type));
        try
        {
            var setGuid = Method<SetGuid>(type, 24);
            var setNumber = Method<SetNumber>(type, 21);
            var setRatio = Method<SetRatio>(type, 22);
            Check(setGuid(type, MajorType, Video));
            Check(setGuid(type, Subtype, format));
            Check(setRatio(type, FrameSize, Pair(size.Width, size.Height)));
            Check(setRatio(type, FrameRate, Pair(fps, 1)));
            Check(setRatio(type, PixelAspect, Pair(1, 1)));
            Check(setNumber(type, Interlace, 2));
            if (bitrate > 0)
            {
                const int h264HighProfile = 100;
                Check(setNumber(type, VideoProfile, h264HighProfile));
                Check(setNumber(type, Bitrate, bitrate));
            }
            else
                Check(setNumber(type, Stride, size.Width * 4));
            return type;
        }
        catch
        {
            Marshal.Release(type);
            throw;
        }
    }

    private int TargetBitrate(int fps, int quality)
    {
        long target = (long)size.Width * size.Height * fps * (quality + 2) / 4;
        return (int)Math.Max(4000000, Math.Min(quality == 2 ? 125000000 : 96000000, target));
    }

    internal void Write(Bitmap frame, long timestamp, long duration)
    {
        int rowSize = size.Width * 4;
        int length = rowSize * size.Height;
        IMediaBuffer buffer;
        Check(MFCreateMemoryBuffer(length, out buffer));
        try
        {
            BitmapData data = frame.LockBits(new Rectangle(Point.Empty, size), ImageLockMode.ReadOnly, PixelFormat.Format32bppRgb);
            try
            {
                IntPtr destination;
                int ignoredMaximum, ignoredLength;
                Check(buffer.Lock(out destination, out ignoredMaximum, out ignoredLength));
                try { Check(MFCopyImage(destination, rowSize, data.Scan0, data.Stride, rowSize, size.Height)); }
                finally { Check(buffer.Unlock()); }
            }
            finally { frame.UnlockBits(data); }
            WriteSample(stream, buffer, length, timestamp, duration);
        }
        finally { Marshal.ReleaseComObject(buffer); }
    }

    internal void WriteAudio(short[] pcm, int startFrame, int frames)
    {
        int length = frames * RecordingAudio.BytesPerFrame;
        IMediaBuffer buffer;
        Check(MFCreateMemoryBuffer(length, out buffer));
        try
        {
            IntPtr destination;
            int capacity, used;
            Check(buffer.Lock(out destination, out capacity, out used));
            try { Marshal.Copy(pcm, 0, destination, frames * RecordingAudio.Channels); }
            finally { Check(buffer.Unlock()); }
            long start = (long)startFrame * TimeSpan.TicksPerSecond / RecordingAudio.SampleRate;
            long end = (long)(startFrame + frames) * TimeSpan.TicksPerSecond / RecordingAudio.SampleRate;
            WriteSample(audioStream, buffer, length, start, end - start);
        }
        finally { Marshal.ReleaseComObject(buffer); }
    }

    private void WriteSample(int index, IMediaBuffer buffer, int length, long timestamp, long duration)
    {
        Check(buffer.SetCurrentLength(length));
        IntPtr sample;
        Check(MFCreateSample(out sample));
        try
        {
            // IMFSample extends the IMFAttributes vtable.
            Check(Method<SetTime>(sample, 36)(sample, timestamp));
            Check(Method<SetTime>(sample, 38)(sample, duration));
            Check(Method<AddBuffer>(sample, 42)(sample, buffer));
            Check(writer.WriteSample(index, sample));
        }
        finally { Marshal.Release(sample); }
    }

    internal void Complete() { Check(writer.FinalizeWriter()); }

    public void Dispose()
    {
        if (writer != null)
        {
            Marshal.ReleaseComObject(writer);
            writer = null;
        }
        if (initialized)
        {
            MFShutdown();
            initialized = false;
        }
    }

    private static Guid MediaGuid(int value) { return new Guid(value, 0, 0x0010, 0x80, 0, 0, 0xaa, 0, 0x38, 0x9b, 0x71); }
    private static long Pair(int high, int low) { return ((long)high << 32) | (uint)low; }
    private static void Check(int result) { if (result < 0) Marshal.ThrowExceptionForHR(result); }
    private static T Method<T>(IntPtr instance, int slot) where T : class
    {
        IntPtr pointer = Marshal.ReadIntPtr(Marshal.ReadIntPtr(instance), slot * IntPtr.Size);
        return (T)(object)Marshal.GetDelegateForFunctionPointer(pointer, typeof(T));
    }

    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int SetGuid(IntPtr instance, [MarshalAs(UnmanagedType.LPStruct)] Guid key, [MarshalAs(UnmanagedType.LPStruct)] Guid value);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int SetNumber(IntPtr instance, [MarshalAs(UnmanagedType.LPStruct)] Guid key, int value);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int SetRatio(IntPtr instance, [MarshalAs(UnmanagedType.LPStruct)] Guid key, long value);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int SetTime(IntPtr instance, long value);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int AddBuffer(IntPtr instance, IMediaBuffer buffer);

    [DllImport("mfplat.dll")] private static extern int MFStartup(int version, int flags);
    [DllImport("mfplat.dll")] private static extern int MFShutdown();
    [DllImport("mfplat.dll")] private static extern int MFCreateMediaType(out IntPtr type);
    [DllImport("mfplat.dll")] private static extern int MFCreateSample(out IntPtr sample);
    [DllImport("mfplat.dll")] private static extern int MFCreateMemoryBuffer(int size, out IMediaBuffer buffer);
    [DllImport("mfplat.dll")] private static extern int MFCopyImage(IntPtr destination, int destinationStride, IntPtr source, int sourceStride, int rowSize, int rows);
    [DllImport("mfreadwrite.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern int MFCreateSinkWriterFromURL(string path, IntPtr byteStream, IntPtr attributes, out ISinkWriter writer);

    [ComImport, InterfaceType(ComInterfaceType.InterfaceIsIUnknown), Guid("3137f1cd-fe5e-4805-a5d8-fb477448cb3d")]
    private interface ISinkWriter
    {
        [PreserveSig] int AddStream(IntPtr targetType, out int stream);
        [PreserveSig] int SetInputMediaType(int stream, IntPtr inputType, IntPtr parameters);
        [PreserveSig] int BeginWriting();
        [PreserveSig] int WriteSample(int stream, IntPtr sample);
        [PreserveSig] int SendStreamTick(int stream, long timestamp);
        [PreserveSig] int PlaceMarker(int stream, IntPtr context);
        [PreserveSig] int NotifyEndOfSegment(int stream);
        [PreserveSig] int Flush(int stream);
        [PreserveSig] int FinalizeWriter();
    }

    [ComImport, InterfaceType(ComInterfaceType.InterfaceIsIUnknown), Guid("045fa593-8799-42b8-bc8d-8968c6453507")]
    private interface IMediaBuffer
    {
        [PreserveSig] int Lock(out IntPtr data, out int maximum, out int current);
        [PreserveSig] int Unlock();
        [PreserveSig] int GetCurrentLength(out int length);
        [PreserveSig] int SetCurrentLength(int length);
    }
}
