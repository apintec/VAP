namespace VAP.Core.Camera;

/// <summary>
/// 纯软件模拟相机，无需任何硬件即可使用。
/// 生成带有运动圆形目标、网格背景、噪声的 Mono8 图像：
/// <list type="bullet">
///   <item>背景亮度 ← 曝光时间（ExposureUs）</item>
///   <item>随机噪声量 ← 增益（GainDb）</item>
///   <item>白色圆形目标沿椭圆轨迹运动</item>
///   <item>中心十字线</item>
/// </list>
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

    // ── 图像生成 ─────────────────────────────────────────────────

    private CameraFrame GenerateFrame()
    {
        var idx  = Interlocked.Increment(ref _frameIndex);
        var data = new byte[Width * Height];

        // 背景亮度：曝光 100 µs → 10，100 000 µs → 200
        byte bg = (byte)Math.Clamp(ExposureUs / 100_000.0 * 190 + 10, 10, 220);
        data.AsSpan().Fill(bg);

        // 淡灰色网格线
        byte grid = (byte)Math.Clamp(bg + 25, 0, 255);
        const int gridX = 80, gridY = 60;
        for (int y = 0; y < Height; y += gridY)
            for (int x = 0; x < Width; x++)
                data[y * Width + x] = grid;
        for (int x = 0; x < Width; x += gridX)
            for (int y = 0; y < Height; y++)
                data[y * Width + x] = grid;

        // 运动圆形目标（椭圆轨迹）
        double t  = idx * 0.05;
        int    cx = (int)(Width  / 2.0 + Math.Cos(t)        * Width  * 0.30);
        int    cy = (int)(Height / 2.0 + Math.Sin(t * 0.71) * Height * 0.28);
        FillCircle(data, cx, cy, 36, 255);          // 外圆（亮白）
        FillCircle(data, cx, cy, 22, (byte)(bg / 2)); // 内圆（暗心，模拟孔）

        // 中心十字线
        byte cross = (byte)Math.Clamp(bg + 70, 0, 255);
        int  hcx = Width / 2, hcy = Height / 2;
        for (int x = hcx - 24; x <= hcx + 24; x++)
            if ((uint)x < (uint)Width)
                data[hcy * Width + x] = cross;
        for (int y = hcy - 24; y <= hcy + 24; y++)
            if ((uint)y < (uint)Height)
                data[y * Width + hcx] = cross;

        // 随机噪声（增益越高噪声越大）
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

        return new CameraFrame
        {
            Data        = data,
            Width       = Width,
            Height      = Height,
            PixelFormat = CameraPixelFormat.Mono8,
            FrameIndex  = idx,
            Timestamp   = DateTime.Now
        };
    }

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
