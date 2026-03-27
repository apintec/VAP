using System.Text.Json;
using VAP.Core.Solution;
using VAP.Core.Solution.Models;

namespace VAP.Tests;

public class SolutionSerializationTests
{
    // ── 构造一个完整的 SolutionFile 样本 ──────────────────────────────
    private static SolutionFile BuildSample() => new()
    {
        Name = "测试项目",
        Engines =
        [
            new EngineConfig
            {
                Id       = "e001",
                Name     = "引擎1",
                CameraId = "c001",
                Views    =
                [
                    new ViewConfig
                    {
                        Id   = "v001",
                        Name = "画面1",
                        InspectionParams = new InspectionParams
                        {
                            ExposureUs    = 10_000,
                            GainDb        = 0,
                            TriggerMode   = "Software",
                            PixelFormat   = "Mono8"
                        },
                        AlgorithmChain =
                        [
                            new AlgorithmEntry
                            {
                                Id          = "a001",
                                AlgorithmId = "pixel-texture",
                                Name        = "像素纹理",
                                Enabled     = true,
                                Params      = new() { ["threshold"] = 128 }
                            }
                        ]
                    }
                ]
            }
        ],
        Cameras =
        [
            new CameraConfig { Id = "c001", Name = "模拟相机", Type = "camera.simulated" }
        ],
        Communications =
        [
            new CommunicationConfig { Id = "m001", Name = "TCP", Type = "TcpClient", Host = "127.0.0.1", Port = 5000 }
        ],
        GlobalSettings = new GlobalSettings { SaveImageEnabled = false, Language = "zh-CN" }
    };

    [Fact]
    public void Serialize_ProducesValidJson()
    {
        var solution = BuildSample();
        var json     = JsonSerializer.Serialize(solution, SolutionSerializerOptions.Default);

        // 包含关键字段
        Assert.Contains("\"version\"",    json);
        Assert.Contains("\"name\"",       json);
        Assert.Contains("\"engines\"",    json);
        Assert.Contains("\"cameras\"",    json);
        Assert.Contains("\"communications\"", json);
        Assert.Contains("\"globalSettings\"", json);
        // camelCase
        Assert.Contains("\"algorithmChain\"", json);
        Assert.Contains("\"inspectionParams\"", json);
        // 中文不被转义
        Assert.Contains("测试项目", json);
    }

    [Fact]
    public void RoundTrip_PreservesAllFields()
    {
        var original = BuildSample();
        var json     = JsonSerializer.Serialize(original, SolutionSerializerOptions.Default);
        var restored = JsonSerializer.Deserialize<SolutionFile>(json, SolutionSerializerOptions.Default)!;

        Assert.Equal(original.Name,    restored.Name);
        Assert.Equal(original.Version, restored.Version);
        Assert.Single(restored.Engines);
        Assert.Single(restored.Engines[0].Views);
        Assert.Single(restored.Engines[0].Views[0].AlgorithmChain);
        Assert.Equal("pixel-texture", restored.Engines[0].Views[0].AlgorithmChain[0].AlgorithmId);
        Assert.Equal(10_000,          restored.Engines[0].Views[0].InspectionParams.ExposureUs);
        Assert.Equal("camera.simulated", restored.Cameras[0].Type);
        Assert.Equal(5000,            restored.Communications[0].Port);
        Assert.Equal("zh-CN",         restored.GlobalSettings.Language);
    }

    [Fact]
    public async Task SolutionManager_SaveAndLoad_RoundTrip()
    {
        var tmp = Path.Combine(Path.GetTempPath(), $"vap_test_{Guid.NewGuid():N}.vap");
        try
        {
            var manager  = new SolutionManager();
            var solution = manager.New("保存测试");
            solution.Cameras.Add(new CameraConfig { Name = "测试相机" });

            await manager.SaveAsAsync(tmp);
            Assert.False(manager.IsDirty);

            var loaded = await manager.OpenAsync(tmp);
            Assert.Equal("保存测试",   loaded.Name);
            Assert.Single(loaded.Cameras);
            Assert.Equal("测试相机",   loaded.Cameras[0].Name);
            Assert.Equal(tmp,          loaded.FilePath);
        }
        finally
        {
            if (File.Exists(tmp)) File.Delete(tmp);
        }
    }

    [Fact]
    public async Task SolutionManager_MarkDirty_FiresEvent()
    {
        var tmp = Path.Combine(Path.GetTempPath(), $"vap_dirty_{Guid.NewGuid():N}.vap");
        try
        {
            var manager = new SolutionManager();
            manager.New("脏标记测试");
            // 保存后 IsDirty = false，再调 MarkDirty 才会触发事件
            await manager.SaveAsAsync(tmp);
            Assert.False(manager.IsDirty);

            var fired = false;
            manager.SolutionModified += (_, _) => fired = true;

            manager.MarkDirty();
            Assert.True(fired);
            Assert.True(manager.IsDirty);
        }
        finally { if (File.Exists(tmp)) File.Delete(tmp); }
    }

    [Fact]
    public async Task SolutionManager_OpenInvalidFile_ThrowsSolutionException()
    {
        var tmp = Path.GetTempFileName();
        await File.WriteAllTextAsync(tmp, "{ invalid json }");
        try
        {
            var manager = new SolutionManager();
            await Assert.ThrowsAsync<SolutionException>(() => manager.OpenAsync(tmp));
        }
        finally { File.Delete(tmp); }
    }
}
