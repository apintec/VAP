using HalconDotNet;
using Microsoft.Extensions.Logging;
using Vap.Algo.Badt.Fi.Base; // RESULT_TYPE
using Vap.Algo.Badt.Fi.Logging;
using PF  = Vap.Algo.Badt.Fi.ProtectiveFilm;
using Tap = Vap.Algo.Badt.Fi.Tap;

Console.WriteLine("This is VAP Demo \r\n VAP: Vision AI Plugin");
Console.WriteLine(new string('-', 40));

// LoggerFactory：控制台 + 文件（写入运行目录/AlgoLog/）
using var loggerFactory = LoggerFactory.Create(builder =>
{
    builder.SetMinimumLevel(LogLevel.Debug);
    builder.AddConsole();
    builder.AddProvider(new AlgoFileLoggerProvider());
});

string imgPath = @"E:\Other_Or_Temp\BADT\01_FI_AOI\BADT打光-20260314\20260306-德赛黑胶无膜-8inch-9片\Tape OK1-同轴光.bmp";
HOperatorSet.ReadImage(out HObject hImage, imgPath);

try
{
    // 保护膜检测 — 日志写入 AlgoLog/ProtectiveFilm/InspectionAlgo_yyyyMMdd.txt
    using PF.InspectionAlgo protectiveFilmAlgo = new(loggerFactory.CreateLogger<PF.InspectionAlgo>());
    PF.InspectionParam protectiveFilmParam = new();
    PF.InspectionInput protectiveFilmInput = new() { SrcImg = hImage };
    protectiveFilmAlgo.Init(protectiveFilmParam);
    var pfRet = protectiveFilmAlgo.Run(protectiveFilmInput, protectiveFilmParam, out PF.InspectionResult pfResult);
    if (pfRet == RESULT_TYPE.ERROR)
        Console.WriteLine($"[ProtectiveFilm] {pfResult.ErrMsg}");

    // Tap 检测 — 日志写入 AlgoLog/Tap/InspectionAlgo_yyyyMMdd.txt
    using Tap.InspectionAlgo tapAlgo = new(loggerFactory.CreateLogger<Tap.InspectionAlgo>());
    Tap.InspectionParam tapParam = new();
    Tap.InspectionInput tapInput = new() { SrcImg = hImage };
    tapAlgo.Init(tapParam);
    var tapRet = tapAlgo.Run(tapInput, tapParam, out Tap.InspectionResult tapResult);
    if (tapRet == RESULT_TYPE.ERROR)
        Console.WriteLine($"[Tap] {tapResult.ErrMsg}");
}
catch (Exception ex)
{
    Console.Error.WriteLine($"[ERROR] {ex.Message}");
    Console.Error.WriteLine(ex);
}
finally
{
    hImage.Dispose();
}

Console.WriteLine("end");
