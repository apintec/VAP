# VAP API 调用文档

本文档面向集成方，说明如何调用 `Vap.Algo.Badt.Fi` 算法库完成缺陷检测。

---

## 环境要求

- .NET Standard 2.0 兼容运行时（.NET Framework 4.6.1+ 或 .NET 6+）
- MVTec HALCON（`halcondotnetxl.dll` 等需可被程序加载）
- 引用 `Vap.Algo.Badt.Fi.dll`
- NuGet：`Microsoft.Extensions.Logging.Abstractions`

---

## 基本调用流程

```
创建 LoggerFactory → 读取图像 → 创建算法实例 → Init → Run → 处理结果 → Dispose
```

---

## 快速示例

```csharp
using HalconDotNet;
using Microsoft.Extensions.Logging;
using Vap.Algo.Badt.Fi.Base;
using Vap.Algo.Badt.Fi.Logging;
using Vap.Algo.Badt.Fi.ProtectiveFilm;

// 1. 创建日志工厂（可选，传 null 也不影响检测）
using var loggerFactory = LoggerFactory.Create(b =>
{
    b.SetMinimumLevel(LogLevel.Debug);
    b.AddConsole();
    b.AddProvider(new AlgoFileLoggerProvider()); // 同时写本地文件
});

// 2. 读取图像
HOperatorSet.ReadImage(out HObject hImage, @"C:\images\sample.bmp");

// 3. 配置参数
var param = new InspectionParam
{
    EnableDetect = true,
    ModelPath    = @"C:\models\protective_film.model",
    ResolutionX  = 15.0,  // µm/pixel
    ResolutionY  = 15.0
};

// 4. 创建算法实例并初始化
using var algo = new InspectionAlgo(loggerFactory.CreateLogger<InspectionAlgo>());
algo.Init(param);

// 5. 执行检测
var input = new InspectionInput { SrcImg = hImage };
RESULT_TYPE ret = algo.Run(input, param, out InspectionResult result);

// 6. 处理结果
switch (ret)
{
    case RESULT_TYPE.OK:
        Console.WriteLine("合格，无缺陷");
        break;
    case RESULT_TYPE.NG:
        foreach (var d in result.Defects)
            Console.WriteLine($"缺陷：{d.DefectType}  位置：({d.DefectRect.LeftTopX},{d.DefectRect.LeftTopY})  面积：{d.DefectArea:F1} µm²");
        break;
    case RESULT_TYPE.ERROR:
        Console.WriteLine($"算法异常：{result.ErrMsg}");
        break;
}

// 7. 释放图像
hImage.Dispose();
```

---

## 参数说明

### InspectionParam（通用参数）

| 属性 | 类型 | 默认值 | 说明 |
|------|------|--------|------|
| `EnableDetect` | `bool` | `false` | `true` 时才执行检测 |
| `ModelPath` | `string` | `""` | 模型文件路径 |
| `ResolutionX` | `double` | `15.0` | X 方向相机分辨率（µm/pixel） |
| `ResolutionY` | `double` | `15.0` | Y 方向相机分辨率（µm/pixel） |

### InspectionInput（通用输入）

| 属性 | 类型 | 说明 |
|------|------|------|
| `SrcImg` | `HObject` | 待检图像（Halcon 格式） |
| `RoiRect` | `ROIRect` | 检测 ROI，不设则全图检测 |
| `ShieldRois` | `List<ROIRect>` | 屏蔽区域列表，该区域内缺陷被忽略 |

### ROIRect 字段

| 属性 | 类型 | 说明 |
|------|------|------|
| `LeftTopX` | `double` | 左上角 X（像素） |
| `LeftTopY` | `double` | 左上角 Y（像素） |
| `RightBottomX` | `double` | 右下角 X（像素） |
| `RightBottomY` | `double` | 右下角 Y（像素） |

---

## 返回值说明

### RESULT_TYPE

| 值 | 含义 |
|----|------|
| `OK` | 检测通过，`result.Defects` 为空 |
| `NG` | 发现缺陷，详见 `result.Defects` |
| `ERROR` | 执行异常，详见 `result.ErrMsg` |

### SingleDefect（缺陷信息）

| 属性 | 类型 | 说明 |
|------|------|------|
| `DefectType` | `DefectType` | 缺陷类型枚举 |
| `DefectRect` | `NRect` | 缺陷像素坐标（LeftTopX/Y, RightBottomX/Y） |
| `DefectConf` | `double` | 置信度（0～1） |
| `DefectArea` | `double` | 缺陷面积（µm²） |
| `DefectWidth` | `double` | 缺陷宽度（µm） |
| `DefectHeight` | `double` | 缺陷高度（µm） |
| `Length` | `double` | 缺陷长度（µm，划伤类专用） |

---

## 各模块调用示例

### 保护膜检测

```csharp
using Vap.Algo.Badt.Fi.ProtectiveFilm;

using var algo = new InspectionAlgo(logger);
algo.Init(new InspectionParam { EnableDetect = true, ModelPath = "..." });
var ret = algo.Run(new InspectionInput { SrcImg = hImage }, param, out InspectionResult result);
```

可检测缺陷：异物、气泡、翘起、残胶、污渍、划伤

---

### 胶带检测

```csharp
using Vap.Algo.Badt.Fi.Tap;

using var algo = new InspectionAlgo(logger);
algo.Init(new InspectionParam { EnableDetect = true, ModelPath = "..." });
var ret = algo.Run(new InspectionInput { SrcImg = hImage }, param, out InspectionResult result);
```

可检测缺陷：凸起、褶皱、open、翘起、磨白、破损

---

## 指定 ROI 与屏蔽区域

```csharp
var input = new InspectionInput
{
    SrcImg = hImage,
    // 只在此矩形范围内检测
    RoiRect = new ROIRect { LeftTopX = 100, LeftTopY = 100, RightBottomX = 900, RightBottomY = 900 },
    // 屏蔽以下区域（如螺孔、标识等不参与判断）
    ShieldRois = new List<ROIRect>
    {
        new ROIRect { LeftTopX = 200, LeftTopY = 200, RightBottomX = 250, RightBottomY = 250 }
    }
};
```

---

## 日志配置

### 仅控制台输出

```csharp
using var loggerFactory = LoggerFactory.Create(b => b.AddConsole());
```

### 控制台 + 本地文件

```csharp
using var loggerFactory = LoggerFactory.Create(b =>
{
    b.AddConsole();
    b.AddProvider(new AlgoFileLoggerProvider(@"D:\logs"));
});
```

日志文件路径：`{logDirectory}/{模块名}/{类名}_{yyyyMMdd}.txt`
例：`D:\logs\ProtectiveFilm\InspectionAlgo_20260325.txt`

日志格式为 JSON Lines，每行示例：
```json
{"ts":"2026-03-25 10:00:00.123","level":"Information","category":"...InspectionAlgo","message":"Run 完成 — 结果=NG, 缺陷数=2"}
```

### 不需要日志

```csharp
using var algo = new InspectionAlgo(); // logger 传 null，内部自动使用 NullLogger
```

---

## 注意事项

- `Init()` 必须在 `Run()` 之前调用，且 `EnableDetect = true` 检测才会实际执行。
- `HObject`（图像）由调用方负责创建和 `Dispose()`，算法内部不释放。
- 算法实例实现了 `IDisposable`，建议使用 `using` 语句管理生命周期。
- `Run()` 内部已捕获所有异常并转为 `RESULT_TYPE.ERROR`，调用方无需额外 try-catch。
