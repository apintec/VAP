# VAP — Vision AI Plugin

## 介绍

VAP（Vision AI Plugin）是一个基于 .NET 的工业 AOI（自动光学检测）算法框架，用于检测电子元器件（保护膜、胶带等）的外观缺陷。框架采用模板方法模式，统一处理日志、异常和算法生命周期，开发者只需继承基类并实现检测逻辑即可快速扩展新检测模块。

---

## 软件架构

```
VAP_TEST.sln
├── VAP_TEST/                     控制台演示应用 (.NET 8.0)
│   └── Program.cs                用法示例入口
└── Vap.Algo.Badt.Fi/             核心算法库 (.NET Standard 2.0)
    ├── Base/                     抽象基类（接口、输入、参数、结果）
    ├── Attributes/               参数反射标注
    ├── Common/                   公共数据结构与枚举
    ├── Logging/                  异步文件日志
    ├── ProtectiveFilm/           保护膜检测模块
    └── Tap/                      胶带检测模块
```

**依赖项**

| 类型 | 名称 | 说明 |
|------|------|------|
| 外部 DLL | halcon*.dll | MVTec HALCON 工业视觉库 |
| NuGet | Microsoft.Extensions.Logging 8.0 | 日志抽象与控制台输出 |

---

## 安装教程

1. 安装 MVTec HALCON，确保 `halcondotnetxl.dll` / `halconcppxl.dll` / `halconxl.dll` 可被项目引用（已放置于 `de/` 目录）。
2. 使用 Visual Studio 2022 或 .NET SDK 8.0 打开 `VAP_TEST.sln`。
3. 还原 NuGet 包后生成解决方案。

---

## 使用说明

### 快速开始

```csharp
using var loggerFactory = LoggerFactory.Create(builder =>
{
    builder.SetMinimumLevel(LogLevel.Debug);
    builder.AddConsole();
    builder.AddProvider(new AlgoFileLoggerProvider());   // 同时写入文件日志
});

// 读取图像
HOperatorSet.ReadImage(out HObject hImage, @"C:\images\sample.bmp");

// 保护膜检测
using var algo = new ProtectiveFilm.InspectionAlgo(
    loggerFactory.CreateLogger<ProtectiveFilm.InspectionAlgo>());

var param = new ProtectiveFilm.InspectionParam
{
    EnableDetect = true,
    ModelPath    = @"C:\models\protective_film.model",
    ResolutionX  = 15.0,   // um/pixel
    ResolutionY  = 15.0
};
var input = new ProtectiveFilm.InspectionInput { SrcImg = hImage };

algo.Init(param);
RESULT_TYPE ret = algo.Run(input, param, out ProtectiveFilm.InspectionResult result);

if (ret == RESULT_TYPE.NG)
    foreach (var d in result.Defects)
        Console.WriteLine($"{d.DefectType}  面积={d.DefectArea:F1}um²");

hImage.Dispose();
```

---

## API 参考

### 1. 枚举

#### `RESULT_TYPE`
命名空间：`Vap.Algo.Badt.Fi.Base`

算法运行的三种结果状态。

| 值 | 说明 |
|----|------|
| `OK` | 检测通过，无缺陷 |
| `NG` | 检测到缺陷 |
| `ERROR` | 算法执行异常（详见 `BaseAlgoResult.ErrMsg`）|

---

#### `AlgoModule`
命名空间：`Vap.Algo.Badt.Fi.Common`

标识算法所属的检测模块。

| 值 | 描述 |
|----|------|
| `FPC_PCB_DEFECT = 1` | FPC/PCB 类缺陷检测 |
| `POL_DEFECT = 2` | POL 类不良缺陷检测 |
| `PROTECTIVE_FILM_DEFECT = 3` | 保护膜不良缺陷检测 |
| `TAPE_DEFECT = 4` | Tape 不良缺陷检测 |
| `PULL_TAB_DEFECT = 5` | 易撕贴缺陷检测 |
| `PANEL_DAMAGE_DEFECT = 6` | 破损（Panel）缺陷检测 |
| `ADHESIVE_RESIDUE_DEFECT = 7` | 胶类不良缺陷检测 |
| `COVER_GLASS_DEFECT = 8` | CG 盖板类缺陷检测 |
| `BACKLIGHT_DEFECT = 9` | 背光类不良缺陷检测 |

---

#### `DefectType`
命名空间：`Vap.Algo.Badt.Fi.Common`

所有已定义的缺陷类型（50+ 项），按模块分组如下。

**FPC / PCB 类**

| 枚举值 | 描述 |
|--------|------|
| `ConnectorPoorConnection` | 连接器-插接不良 |
| `FpcReleaseFilmNotRemoved` | FPC 离型膜-离型膜未撕 |
| `PcbCopperExposure` | PCB-PCB 漏铜 |
| `PcbScratch` | PCB 划伤 |
| `PcbComponentMissing` | PCB 元器件缺失 |
| `FpcCrease` | FPC 压/折痕 |
| `PcbFrontAndBackAdhesive` | PCB 正胶/背胶 |
| `PcbAdhesiveOverflow` | PCB 溢胶 |

**POL 类**

| 枚举值 | 描述 |
|--------|------|
| `PolDent` | POL 凹痕 |
| `PolBump` | POL 凸点 |
| `PolLifting` | POL 翘起 |
| `PolMisalignment` | POL 错位 |

**保护膜类**

| 枚举值 | 描述 |
|--------|------|
| `ProtectiveFilmForeignMaterial` | 保护膜异物 |
| `ProtectiveFilmBubble` | 保护膜气泡 |
| `ProtectiveFilmLifting` | 保护膜翘起 |
| `ProtectiveFilmAdhesiveResidue` | 保护膜残胶 |
| `ProtectiveFilmStain` | 保护膜污渍 |
| `ProtectiveFilmScratch` | 保护膜划伤 |

**Tape 类**

| 枚举值 | 描述 |
|--------|------|
| `TapeBulge` | Tape 凸起 |
| `TapeWrinkle` | Tape 褶皱 |
| `TapeOpen` | Tape open |
| `TapeLifting` | Tape 翘起 |
| `TapeWhitening` | Tape 磨白 |
| `TapeDamage` | Tape 破损 |

**Panel 破损类**

| 枚举值 | 描述 |
|--------|------|
| `Crack` | 裂纹 |
| `CfEdgeChipping` | CF 边崩裂 |
| `TftEdgeChipping` | TFT 边崩裂 |
| `CornerChipping` | 角 Chipping |
| `Burr` | 毛刺 |
| `EdgeChip` | 边 Chip |
| `CornerChip` | 角 Chip |
| `Bulge` | 凸起 |

**胶类**

| 枚举值 | 描述 |
|--------|------|
| `UvAdhesive` | UV 胶 |
| `TuffyAdhesive` | Tuffy 胶 |
| `TuffyAndIcEdgeAdhesiveDeficiency` | Tuffy 与 IC 下边缘视觉缺胶 |
| `OilPrintResidue` | 油印残留 |
| `OilPrintOuterEdgeJaggedDefect` | 油印外边缘锯齿状缺陷 |
| `OilPrintInnerEdgeJaggedDefect` | 油印内边缘锯齿状缺陷 |
| `OilPrintVoidAndLightLeakage` | 油印空洞和漏光 |
| `OilPrintCenterMisalignmentTolerance` | 油印中心偏位公差 |

**背光 / 背板类**

| 枚举值 | 描述 |
|--------|------|
| `BackplateDeformation` | 背板变形 |
| `MetalFrameDeformation` | 铁框变形 |
| `BackplateScratch` | 背板划伤 |
| `BlForeignMaterial` | B/L 异物 |
| `BlStandFailure` | B/L 柱脚不良 |
| `BlStain` | B/L 污渍 |
| `BackplateIndentation` | 背板压痕 |
| `BackplatePaintPeeling` | 背板掉漆 |
| `BackplateUnevenSurface` | 背板凹凸点 |
| `BackplateDiscoloration` | 背板异色 |

---

### 2. 数据结构

#### `NRect`
命名空间：`Vap.Algo.Badt.Fi.Common`

像素坐标矩形（整数），用于描述缺陷位置。

| 属性 | 类型 | 说明 |
|------|------|------|
| `LeftTopX` | `int` | 左上角 X 坐标（像素），默认 -1 |
| `LeftTopY` | `int` | 左上角 Y 坐标（像素），默认 -1 |
| `RightBottomX` | `int` | 右下角 X 坐标（像素），默认 -1 |
| `RightBottomY` | `int` | 右下角 Y 坐标（像素），默认 -1 |
| `Width` *(只读)* | `int` | 宽度 = RightBottomX - LeftTopX |
| `Height` *(只读)* | `int` | 高度 = RightBottomY - LeftTopY |
| `IsEmpty` *(只读)* | `bool` | 坐标无效（负值或零面积）时为 `true` |

---

#### `ROIRect`
命名空间：`Vap.Algo.Badt.Fi.Common`

浮点 ROI 矩形，支持亚像素/物理坐标，用于指定检测区域和屏蔽区域。

| 属性 | 类型 | 说明 |
|------|------|------|
| `LeftTopX` | `double` | 左上角 X |
| `LeftTopY` | `double` | 左上角 Y |
| `RightBottomX` | `double` | 右下角 X |
| `RightBottomY` | `double` | 右下角 Y |
| `Width` *(只读)* | `double` | 宽度 |
| `Height` *(只读)* | `double` | 高度 |
| `Area` *(只读)* | `double` | 面积 = Width × Height |
| `CenterX` *(只读)* | `double` | 中心 X |
| `CenterY` *(只读)* | `double` | 中心 Y |
| `IsEmpty` *(只读)* | `bool` | 坐标无效时为 `true` |
| `IsValid` *(只读)* | `bool` | RightBottom > LeftTop 时为 `true` |

---

#### `SingleDefect`
命名空间：`Vap.Algo.Badt.Fi.Base`

单条缺陷记录，由算法填入 `BaseAlgoResult.Defects` 列表。

| 属性 | 类型 | 说明 |
|------|------|------|
| `DefectType` | `DefectType` | 缺陷类型 |
| `DefectRect` | `NRect` | 缺陷在图像中的像素坐标矩形 |
| `DefectConf` | `double` | 置信度（0～1） |
| `DefectArea` | `double` | 缺陷面积（单位：µm²） |
| `DefectWidth` | `double` | 缺陷宽度（单位：µm） |
| `DefectHeight` | `double` | 缺陷高度（单位：µm） |
| `Length` | `double` | 缺陷长度（单位：µm，划伤类专用） |

---

### 3. 基类

#### `IAlgoBase<TInput, TParam, TResult>`
命名空间：`Vap.Algo.Badt.Fi.Base`

所有检测算法的顶层接口，继承 `IDisposable`。

```
where TInput  : BaseAlgoInput
where TParam  : BaseAlgoParam
where TResult : BaseAlgoResult
```

| 方法 | 签名 | 说明 |
|------|------|------|
| `Init` | `void Init(TParam param)` | 初始化算法（加载模型等） |
| `Run` | `RESULT_TYPE Run(TInput input, TParam param, out TResult result)` | 执行检测，结果通过 `out` 参数返回 |

---

#### `BaseAlgoInput`
命名空间：`Vap.Algo.Badt.Fi.Base`

算法输入基类。

| 属性 | 类型 | 说明 |
|------|------|------|
| `SrcImg` | `HObject` | 原始图像（Halcon HObject） |
| `RoiRect` | `ROIRect` | 检测 ROI 区域 |
| `ShieldRois` | `List<ROIRect>` | 屏蔽 ROI 列表（该区域内缺陷被忽略） |

---

#### `BaseAlgoParam`
命名空间：`Vap.Algo.Badt.Fi.Base`

算法参数基类。所有属性均标注了 `[Remark]` / `[DoubleNumeric]` 等自定义 Attribute，可通过反射读取元数据用于 UI 渲染。

| 属性 | 类型 | 默认值 | 说明 |
|------|------|--------|------|
| `EnableDetect` | `bool` | `false` | 是否开启检测 |
| `ModelPath` | `string` | `""` | 检测模型文件的本地路径 |
| `ResolutionX` | `double` | `15.0` | 相机 X 方向分辨率（单位：µm/pixel，范围 1～100） |
| `ResolutionY` | `double` | `15.0` | 相机 Y 方向分辨率（单位：µm/pixel，范围 1～100） |

---

#### `BaseAlgoResult`
命名空间：`Vap.Algo.Badt.Fi.Base`

算法结果基类。

| 属性 | 类型 | 说明 |
|------|------|------|
| `Defects` | `List<SingleDefect>` | 检出的缺陷列表；`RESULT_TYPE.OK` 时为空列表 |
| `ErrMsg` | `string` | 异常信息；`RESULT_TYPE.ERROR` 时填入异常消息 |

---

#### `BaseInspectionAlgo<TInput, TParam, TResult>`
命名空间：`Vap.Algo.Badt.Fi.Base`

检测算法的抽象基类，实现了 `IAlgoBase`，统一处理日志记录、图像尺寸读取和异常捕获。子类只需实现以下两个抽象方法：

| 抽象方法 | 签名 | 说明 |
|----------|------|------|
| `OnInit` | `protected abstract void OnInit(TParam param)` | 模型加载、参数初始化 |
| `OnRun` | `protected abstract RESULT_TYPE OnRun(TInput input, TParam param, TResult result)` | 算法主体逻辑，直接填充 `result.Defects`，返回 OK/NG/ERROR |

**构造函数**

```csharp
protected BaseInspectionAlgo(ILogger logger = null)
```
`logger` 为 `null` 时自动使用 `NullLogger`，不影响算法运行。

**行为说明**

- `Init()` 调用时：记录 `EnableDetect` 和 `ModelPath`，调用子类 `OnInit()`，异常时重新抛出。
- `Run()` 调用时：读取图像宽高并记录日志，调用子类 `OnRun()`；若抛出异常，自动将 `result.ErrMsg` 设为异常消息并返回 `RESULT_TYPE.ERROR`。
- `Dispose()` 调用时：记录 Debug 日志，子类可重写。

---

### 4. 检测模块

所有检测模块均遵循相同的类结构，位于各自的命名空间下。

#### 4.1 保护膜检测 — `Vap.Algo.Badt.Fi.ProtectiveFilm`

| 类 | 说明 |
|----|------|
| `InspectionAlgo` | 继承 `BaseInspectionAlgo<InspectionInput, InspectionParam, InspectionResult>` |
| `InspectionInput` | 继承 `BaseAlgoInput`，可扩展保护膜专有输入字段 |
| `InspectionParam` | 继承 `BaseAlgoParam`，可扩展保护膜专有参数 |
| `InspectionResult` | 继承 `BaseAlgoResult`，可扩展保护膜专有结果字段 |

**可检测缺陷类型：** `ProtectiveFilmForeignMaterial`、`ProtectiveFilmBubble`、`ProtectiveFilmLifting`、`ProtectiveFilmAdhesiveResidue`、`ProtectiveFilmStain`、`ProtectiveFilmScratch`

**使用示例：**

```csharp
using var algo = new ProtectiveFilm.InspectionAlgo(logger);
algo.Init(new ProtectiveFilm.InspectionParam { EnableDetect = true, ModelPath = "..." });
var ret = algo.Run(
    new ProtectiveFilm.InspectionInput { SrcImg = hImage },
    param,
    out ProtectiveFilm.InspectionResult result);
```

---

#### 4.2 胶带检测 — `Vap.Algo.Badt.Fi.Tap`

| 类 | 说明 |
|----|------|
| `InspectionAlgo` | 继承 `BaseInspectionAlgo<InspectionInput, InspectionParam, InspectionResult>` |
| `InspectionInput` | 继承 `BaseAlgoInput` |
| `InspectionParam` | 继承 `BaseAlgoParam` |
| `InspectionResult` | 继承 `BaseAlgoResult` |

**可检测缺陷类型：** `TapeBulge`、`TapeWrinkle`、`TapeOpen`、`TapeLifting`、`TapeWhitening`、`TapeDamage`

---

### 5. 日志系统

#### `AlgoFileLoggerProvider`
命名空间：`Vap.Algo.Badt.Fi.Logging`

实现 `ILoggerProvider`，将日志异步写入本地文件，兼容 `Microsoft.Extensions.Logging` 标准接口。

**构造函数**

```csharp
public AlgoFileLoggerProvider(string logDirectory = null)
```

| 参数 | 说明 |
|------|------|
| `logDirectory` | 日志根目录，默认为应用运行目录下的 `AlgoLog/` |

**日志文件路径规则**

```
{logDirectory}/{命名空间倒数第二节}/{类名}_{yyyyMMdd}.txt
```

示例：
```
AlgoLog/ProtectiveFilm/InspectionAlgo_20260325.txt
AlgoLog/Tap/InspectionAlgo_20260325.txt
```

**日志格式（JSON Lines）**

每行为一个 JSON 对象：

```json
{"ts":"2026-03-25 10:00:00.123","level":"Information","category":"Vap.Algo.Badt.Fi.ProtectiveFilm.InspectionAlgo","message":"Run 开始 — 图像尺寸 2048x2048"}
{"ts":"2026-03-25 10:00:00.456","level":"Error","category":"...","message":"Run 异常","exception":"System.IO.FileNotFoundException: ..."}
```

| 字段 | 说明 |
|------|------|
| `ts` | 时间戳（毫秒精度） |
| `level` | 日志级别（Trace / Debug / Information / Warning / Error / Critical） |
| `category` | 完整类名 |
| `message` | 日志消息 |
| `exception` | 异常详情（仅 Error 级别时出现） |

**注册方式**

```csharp
using var loggerFactory = LoggerFactory.Create(builder =>
{
    builder.AddConsole();
    builder.AddProvider(new AlgoFileLoggerProvider());           // 使用默认目录
    // builder.AddProvider(new AlgoFileLoggerProvider(@"D:\logs")); // 自定义目录
});
```

**线程安全**：内部使用 `ConcurrentQueue<string>` + 每类别独立后台线程，IO 异常被静默吞掉以保护主业务不崩溃。

---

### 6. 参数标注 Attribute

命名空间：`Vap.Algo.Badt.Fi.Attributes`

可通过反射读取参数元数据，用于自动生成 UI 控件或进行参数校验。

#### `RemarkAttribute`

```csharp
[Remark("显示名称", isEnabled: true, description: "参数说明")]
```

| 属性 | 类型 | 说明 |
|------|------|------|
| `RemarkLocalName` | `string` | UI 显示名称 |
| `IsEnabled` | `bool` | 是否在 UI 中启用 |
| `Description` | `string` | 参数描述 |

#### `DoubleNumericAttribute` / `IntNumericAttribute`

继承自 `RemarkAttribute`，附加数值范围约束，适用于 Slider / SpinBox 等控件。

```csharp
[DoubleNumeric("图像X分辨率(um/pixel)", true, min: 1, max: 100, increment: 0.01, "说明")]
```

| 额外属性 | 类型 | 说明 |
|----------|------|------|
| `Min` | `double` / `int` | 最小值 |
| `Max` | `double` / `int` | 最大值 |
| `Increment` | `double` / `int` | 步进量 |

---

### 7. 扩展新检测模块

继承基类三件套，实现 `OnInit` 和 `OnRun` 即可：

```csharp
// 1. 定义 Input / Param / Result（可只继承基类，无需添加任何内容）
public class InspectionInput  : BaseAlgoInput  { }
public class InspectionParam  : BaseAlgoParam  { }
public class InspectionResult : BaseAlgoResult { }

// 2. 实现算法类
public class InspectionAlgo
    : BaseInspectionAlgo<InspectionInput, InspectionParam, InspectionResult>
{
    public InspectionAlgo(ILogger<InspectionAlgo> logger = null) : base(logger) { }

    protected override void OnInit(InspectionParam param)
    {
        // 加载模型：HOperatorSet.ReadDlModel(out _model, param.ModelPath);
    }

    protected override RESULT_TYPE OnRun(
        InspectionInput input, InspectionParam param, InspectionResult result)
    {
        // 执行检测，将缺陷写入 result.Defects
        // result.Defects.Add(new SingleDefect { ... });
        return result.Defects.Count > 0 ? RESULT_TYPE.NG : RESULT_TYPE.OK;
    }
}
```

---

## 参与贡献

1. Fork 本仓库
2. 新建 `Feat_xxx` 分支
3. 提交代码
4. 新建 Pull Request
