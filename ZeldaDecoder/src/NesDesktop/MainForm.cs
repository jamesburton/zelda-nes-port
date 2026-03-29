using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using NesEmulator;

namespace NesDesktop;

public sealed class MainForm : Form
{
    private const int NesWidth = 256;
    private const int NesHeight = 240;
    private const int DisplayScale = 2;

    private readonly NesGameEngine _engine;
    private readonly PictureBox _picture;
    private readonly System.Windows.Forms.Timer _timer;

    // FPS tracking
    private int _frameCount;
    private long _lastFpsTick = Environment.TickCount64;
    private int _fps;

    // Reusable bitmap and BGRA conversion buffer
    private readonly Bitmap _frameBitmap = new(NesWidth, NesHeight, PixelFormat.Format32bppArgb);
    private readonly Rectangle _fullRect = new(0, 0, NesWidth, NesHeight);
    private readonly byte[] _bgraBuffer = new byte[NesWidth * NesHeight * 4];

    public MainForm() : this(Array.Empty<string>()) { }

    public MainForm(string[] args)
    {
        string romPath = FindRom(args);
        _engine = new NesGameEngine(File.ReadAllBytes(romPath));

        Text = $"NES - {Path.GetFileName(romPath)}";
        ClientSize = new Size(NesWidth * DisplayScale, NesHeight * DisplayScale);
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        BackColor = Color.Black;

        _picture = new PictureBox
        {
            Dock = DockStyle.Fill,
            SizeMode = PictureBoxSizeMode.StretchImage,
        };
        Controls.Add(_picture);

        KeyPreview = true;
        KeyDown += OnKeyDown;
        KeyUp += OnKeyUp;

        _timer = new System.Windows.Forms.Timer { Interval = 16 };
        _timer.Tick += OnTick;
        _timer.Start();
    }

    private static string FindRom(string[] args)
    {
        // 1. Command-line argument
        if (args.Length > 0 && File.Exists(args[0]))
            return args[0];

        // 2. Open file dialog
        using var ofd = new OpenFileDialog
        {
            Title = "Select NES ROM",
            Filter = "NES ROMs (*.nes)|*.nes|All files (*.*)|*.*",
            FilterIndex = 1,
        };
        if (ofd.ShowDialog() == DialogResult.OK && File.Exists(ofd.FileName))
            return ofd.FileName;

        // 3. Fall back to zelda.nes search
        string? dir = AppContext.BaseDirectory;
        for (int i = 0; i < 10 && dir != null; i++)
        {
            string candidate = Path.Combine(dir, "zelda.nes");
            if (File.Exists(candidate)) return candidate;
            dir = Path.GetDirectoryName(dir);
        }
        throw new FileNotFoundException(
            "No ROM file found. Pass a .nes path as argument or select one in the file dialog.");
    }

    private void OnTick(object? sender, EventArgs e)
    {
        _engine.ControllerState = _ctrlState;

        byte[] fb = _engine.RunFrame();

        // Convert RGBA → BGRA for GDI+
        for (int i = 0; i < fb.Length; i += 4)
        {
            _bgraBuffer[i + 0] = fb[i + 2]; // B
            _bgraBuffer[i + 1] = fb[i + 1]; // G
            _bgraBuffer[i + 2] = fb[i + 0]; // R
            _bgraBuffer[i + 3] = fb[i + 3]; // A
        }

        BitmapData bd = _frameBitmap.LockBits(_fullRect, ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
        Marshal.Copy(_bgraBuffer, 0, bd.Scan0, _bgraBuffer.Length);
        _frameBitmap.UnlockBits(bd);

        // Swap the displayed image
        var old = _picture.Image;
        _picture.Image = (Bitmap)_frameBitmap.Clone();
        old?.Dispose();

        // FPS counter — recalculate every 30 frames
        _frameCount++;
        if (_frameCount % 30 == 0)
        {
            long now = Environment.TickCount64;
            long elapsed = now - _lastFpsTick;
            if (elapsed > 0)
                _fps = (int)(30 * 1000L / elapsed);
            _lastFpsTick = now;
            Text = $"NES Emulator  |  {_fps} FPS";
        }
    }

    // Controller state byte: 0=A, 1=B, 2=Select, 3=Start, 4=Up, 5=Down, 6=Left, 7=Right
    private byte _ctrlState;

    private void OnKeyDown(object? sender, KeyEventArgs e)
    {
        _ctrlState |= KeyBit(e.KeyCode);
    }

    private void OnKeyUp(object? sender, KeyEventArgs e)
    {
        _ctrlState &= (byte)~KeyBit(e.KeyCode);
    }

    private static byte KeyBit(Keys key) => key switch
    {
        Keys.X         => 0x01, // A
        Keys.Z         => 0x02, // B
        Keys.ShiftKey  => 0x04, // Select
        Keys.LShiftKey => 0x04,
        Keys.RShiftKey => 0x04,
        Keys.Enter     => 0x08, // Start
        Keys.Up        => 0x10,
        Keys.Down      => 0x20,
        Keys.Left      => 0x40,
        Keys.Right     => 0x80,
        _              => 0x00,
    };

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        _timer.Stop();
        _timer.Dispose();
        _frameBitmap.Dispose();
        base.OnFormClosed(e);
    }
}
