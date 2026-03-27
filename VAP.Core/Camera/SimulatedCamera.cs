namespace VAP.Core.Camera;

/// <summary>模拟相机图案模式</summary>
public enum SimulatedPattern
{
    /// <summary>运动圆形目标 + 网格背景（默认，适合算法调试）</summary>
    MovingTarget,
    /// <summary>棋盘格标定板（黑白交替方块，适合标定算法）</summary>
    Checkerboard,
    /// <summary>水平灰度梯度（左黑→右白，适合测试灰度范围）</summary>
    Gradient,
    /// <summary>均匀等间距网格（适合测试几何畸变）</summary>
    Grid,
}

/// <summary>
/// 纯软件模拟相机，无需任何硬件即可使用。
/// <list type="bullet">
///   <item><see cref="SimulatedPattern.MovingTarget"/>：沿椭圆轨迹运动的圆形目标 + 网格背景</item>
///   <item><see cref="SimulatedPattern.Checkerboard"/>：黑白棋盘格（32×32 px 方块）</item>
///   <item><see cref="SimulatedPattern.Gradient"/>：水平灰度梯度</item>
///   <item><see cref="SimulatedPattern.Grid"/>：8×6 等间距网格</item>
/// </list>
/// 支持 <see cref="CameraPixelFormat.Mono8"/> 和 <see cref="CameraPixelFormat.Rgb24"/> 输出。
/// </summary>
public sealed class SimulatedCamera : ICameraDevice
{
    private long  _frameIndex;
    private bool  _isGrabbing;

    // ── 接口属性 ─────────────────────────────────────────────────

    public string Id          { get; }
    public string Name        { get; }
    public bool   IsConnected { get; private set; }
    public bool   IsGrabbing  => _isGrabbing;

    public double ExposureUs { get; set; } = 10_000;
    public double GainDb     { get; set; } = 0;
    public int    Width      { get; }
    public int    Height     { get; }

    // ── 模拟相机扩展属性 ────────────────────────────────────────

    /// <summary>测试图案（默认：运动目标）</summary>
    public SimulatedPattern  Pattern     { get; set; } = SimulatedPattern.MovingTarget;

    /// <summary>输出像素格式（Mono8 或 Rgb24，默认 Mono8）</summary>
    public CameraPixelFormat PixelFormat { get; set; } = CameraPixelFormat.Mono8;

    public event EventHandler? StateChanged;

    // ── 构造 ─────────────────────────────────────────────────────

    public SimulatedCamera(string id, string name, int width = 640, int height = 480)
    {
        Id     = id;
        Name   = name;
        Width  = width;
        Height = height;
    }

    // ── 生命周期 ─────────────────────────────────────────────────

    public Task<bool> ConnectAsync()
    {
        IsConnected = true;
        StateChanged?.Invoke(this, EventArgs.Empty);
        return Task.FromResult(true);
    }

    public Task DisconnectAsync()
    {
        IsConnected = false;
        StateChanged?.Invoke(this, EventArgs.Empty);
        return Task.CompletedTask;
    }

    // ── 采集 ─────────────────────────────────────────────────────

    public Task<CameraFrame?> GrabFrameAsync()
    {
        if (!IsConnected) return Task.FromResult<CameraFrame?>(null);
        return Task.FromResult<CameraFrame?>(GenerateFrame());
    }

    public async Task StartContinuousAsync(Action<CameraFrame> onFrame, CancellationToken ct)
    {
        _isGrabbing = true;
        StateChanged?.Invoke(this, EventArgs.Empty);
        try
        {
            while (!ct.IsCancellationRequested)
            {
                onFrame(GenerateFrame());
                await Task.Delay(33, ct);   // ~30 fps
            }
        }
        catch (OperationCanceledException) { }
        finally
        {
            _isGrabbing = false;
            StateChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    // ── 图像生成入口 ─────────────────────────────────────────────

    private CameraFrame GenerateFrame()
    {
        var idx = Interlocked.Increment(ref _frameIndex);

        byte[] mono = Pattern switch
        {
            SimulatedPattern.Checkerboard => GenCheckerboard(),
            SimulatedPattern.Gradient     => GenGradient(),
            SimulatedPattern.Grid         => GenGrid(),
            _                             => GenMovingTarget(idx),
        };

        byte[] data = PixelFormat == CameraPixelFormat.Rgb24
            ? MonoToRgb(mono, Pattern)
            : mono;

        return new CameraFrame
        {
            Data        = data,
            Width       = Width,
            Height      = Height,
            PixelFormat = PixelFormat,
            FrameIndex  = idx,
            Timestamp   = DateTime.Now
        };
    }

    // ── 图案：运动目标 ────────────────────────────────────────────

    private byte[] GenMovingTarget(long idx)
    {
        var data = new byte[Width * Height];

        // 背景亮度 ← 曝光时间（10µs→10, 100000µs→200）
        byte bg = (byte)Math.Clamp(ExposureUs / 100_000.0 * 190 + 10, 10, 220);
        data.AsSpan().Fill(bg);

        // 淡灰色网格线
        byte grid = (byte)Math.Clamp(bg + 25, 0, 255);
        const int gx = 80, gy = 60;
        for (int y = 0; y < Height; y += gy)
            for (int x = 0; x < Width;  x++) data[y * Width + x] = grid;
        for (int x = 0; x < Width; x += gx)
            for (int y = 0; y < Height; y++) data[y * Width + x] = grid;

        // 运动目标（椭圆轨迹）
        double t  = idx * 0.05;
        int    cx = (int)(Width  / 2.0 + Math.Cos(t)        * Width  * 0.30);
        int    cy = (int)(Height / 2.0 + Math.Sin(t * 0.71) * Height * 0.28);
        FillCircle(data, cx, cy, 36, 255);
        FillCircle(data, cx, cy, 22, (byte)(bg / 2));

        // 中心十字线
        byte cross = (byte)Math.Clamp(bg + 70, 0, 255);
        int  hcx = Width / 2, hcy = Height / 2;
        for (int x = hcx - 24; x <= hcx + 24; x++)
            if ((uint)x < (uint)Width)  data[hcy * Width + x] = cross;
        for (int y = hcy - 24; y <= hcy + 24; y++)
            if ((uint)y < (uint)Height) data[y * Width + hcx] = cross;

        // 随机噪声 ← 增益
        if (GainDb > 0)
        {
            int noise = (int)Math.Clamp(GainDb * 3, 1, 80);
            var rng   = Random.Shared;
            int count = data.Length / 8;
            for (int i = 0; i < count; i++)
            {
                int pos = rng.Next(data.Length);
                data[pos] = (byte)Math.Clamp(data[pos] + rng.Next(-noise, noise + 1), 0, 255);
            }
        }

        return data;
    }

    // ── 图案：棋盘格 ─────────────────────────────────────────────

    private byte[] GenCheckerboard()
    {
        const int cell = 32;
        var data = new byte[Width * Height];
        for (int y = 0; y < Height; y++)
        for (int x = 0; x < Width;  x++)
        {
            bool white = ((x / cell) + (y / cell)) % 2 == 0;
            data[y * Width + x] = white ? (byte)240 : (byte)15;
        }
        return data;
    }

    // ── 图案：水平梯度 ───────────────────────────────────────────

    private byte[] GenGradient()
    {
        var data = new byte[Width * Height];
        for (int y = 0; y < Height; y++)
        for (int x = 0; x < Width;  x++)
            data[y * Width + x] = (byte)(x * 255 / (Width - 1));
        return data;
    }

    // ── 图案：均匀网格 ───────────────────────────────────────────

    private byte[] GenGrid()
    {
        const byte bg   = 40;
        const byte line = 200;
        var data = new byte[Width * Height];
        data.AsSpan().Fill(bg);

        int stepX = Width  / 8;
        int stepY = Height / 6;
        for (int y = 0; y < Height; y += stepY)
            for (int x = 0; x < Width;  x++) data[y * Width + x] = line;
        for (int x = 0; x < Width; x += stepX)
            for (int y = 0; y < Height; y++) data[y * Width + x] = line;
        return data;
    }

    // ── Mono8 → RGB24 色彩化 ─────────────────────────────────────

    private static byte[] MonoToRgb(byte[] mono, SimulatedPattern pattern)
    {
        var rgb = new byte[mono.Length * 3];
        for (int i = 0; i < mono.Length; i++)
        {
            byte v = mono[i];
            byte r, g, b;
            switch (pattern)
            {
                case SimulatedPattern.MovingTarget:
                    // 亮→暖橙，暗→冷蓝，中→灰绿
                    r = (byte)Math.Clamp(v + 30,  0, 255);
                    g = v;
                    b = (byte)Math.Clamp(255 - v, 0, 255);
                    break;

                case SimulatedPattern.Checkerboard:
                    r = v > 128 ? (byte)230 : (byte)10;
                    g = v > 128 ? (byte)230 : (byte)20;
                    b = v > 128 ? (byte)240 : (byte)80;
                    break;

                case SimulatedPattern.Gradient:
                    // 蓝→绿→红 Hue sweep
                    double t = v / 255.0;
                    r = (byte)(t < 0.5 ? 0                  : (t - 0.5) * 2 * 255);
                    g = (byte)(t < 0.5 ? t * 2 * 255        : (1 - t)   * 2 * 255);
                    b = (byte)(t < 0.5 ? (0.5 - t) * 2 * 255 : 0);
                    break;

                default:    // Grid
                    r = v > 100 ? (byte)20  : (byte)(v / 2);
                    g = v > 100 ? (byte)210 : (byte)(v / 2);
                    b = v > 100 ? (byte)210 : (byte)(v / 2);
                    break;
            }
            int off = i * 3;
            rgb[off] = r; rgb[off + 1] = g; rgb[off + 2] = b;
        }
        return rgb;
    }

    // ── 内部辅助 ─────────────────────────────────────────────────

    private void FillCircle(byte[] data, int cx, int cy, int r, byte value)
    {
        int r2 = r * r;
        for (int dy = -r; dy <= r; dy++)
        for (int dx = -r; dx <= r; dx++)
        {
            if (dx * dx + dy * dy > r2) continue;
            int px = cx + dx, py = cy + dy;
            if ((uint)px < (uint)Width && (uint)py < (uint)Height)
                data[py * Width + px] = value;
        }
    }
}
