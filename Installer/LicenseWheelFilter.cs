using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

internal sealed class LicenseWheelFilter : IMessageFilter
{
    private const int MouseWheel = 0x020A;
    private const int LineScroll = 0x00B6;
    private const int VerticalScroll = 0x0115;
    private const int GetScrollPosition = 0x04DD;
    private const int SetScrollPosition = 0x04DE;
    private const int WheelStep = 120;
    private readonly RichTextBox reader;
    private int remainder;

    [DllImport("user32.dll")]
    private static extern IntPtr SendMessage(IntPtr window, int message, IntPtr wparam, IntPtr lparam);

    [DllImport("user32.dll")]
    private static extern IntPtr SendMessage(IntPtr window, int message, IntPtr wparam, ref Point position);

    public LicenseWheelFilter(RichTextBox reader) { this.reader = reader; }

    public bool PreFilterMessage(ref Message message)
    {
        if (message.Msg != MouseWheel || !reader.Visible || !reader.IsHandleCreated) return false;
        long position = message.LParam.ToInt64();
        var pointer = new Point(unchecked((short)position), unchecked((short)(position >> 16)));
        if (!reader.RectangleToScreen(reader.ClientRectangle).Contains(pointer)) return false;

        remainder += unchecked((short)(message.WParam.ToInt64() >> 16));
        int steps = remainder / WheelStep;
        remainder %= WheelStep;
        if (steps == 0) return true;
        int lines = SystemInformation.MouseWheelScrollLines;
        if (lines >= 0)
            SendMessage(reader.Handle, LineScroll, IntPtr.Zero, new IntPtr(-steps * lines));
        else
        {
            int direction = steps > 0 ? 2 : 3; // SB_PAGEUP / SB_PAGEDOWN
            for (int i = 0; i < Math.Abs(steps); i++)
                SendMessage(reader.Handle, VerticalScroll, new IntPtr(direction), IntPtr.Zero);
        }

        if (steps < 0 && reader.TextLength > 0) LimitScrollToEnd();
        return true;
    }

    private void LimitScrollToEnd()
    {
        Point lastCharacter = reader.GetPositionFromCharIndex(reader.TextLength - 1);
        int emptySpace = reader.ClientSize.Height - lastCharacter.Y - reader.Font.Height - 4;
        if (emptySpace <= 0) return;

        Point scroll = Point.Empty;
        SendMessage(reader.Handle, GetScrollPosition, IntPtr.Zero, ref scroll);
        scroll.Y = Math.Max(0, scroll.Y - emptySpace);
        SendMessage(reader.Handle, SetScrollPosition, IntPtr.Zero, ref scroll);
    }
}
