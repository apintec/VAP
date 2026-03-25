using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using System;
using System.Collections.Concurrent;
using System.IO;
using System.Text;
using System.Threading;

namespace Vap.Algo.Badt.Fi.Logging
{
    /// <summary>
    /// 将日志写入 AlgoLog 文件夹，每个算法类别对应一个独立日志文件（JSON Lines 格式）。
    /// 内部使用无锁队列 + 专属后台线程，保证多线程安全且不阻塞调用方。
    /// </summary>
    public sealed class AlgoFileLoggerProvider : ILoggerProvider
    {
        private readonly string _logDirectory;
        private readonly ConcurrentDictionary<string, AlgoFileWriter> _writers
            = new ConcurrentDictionary<string, AlgoFileWriter>(StringComparer.Ordinal);
        private int _disposed; // 0 = active, 1 = disposed

        /// <param name="logDirectory">日志目录，默认为运行目录下的 AlgoLog 文件夹</param>
        public AlgoFileLoggerProvider(string logDirectory = null)
        {
            _logDirectory = logDirectory
                ?? Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "AlgoLog");
            Directory.CreateDirectory(_logDirectory);
        }

        public ILogger CreateLogger(string categoryName)
        {
            if (_disposed != 0) return NullLogger.Instance;

            var writer = _writers.GetOrAdd(
                categoryName,
                name => new AlgoFileWriter(name, _logDirectory));

            return new AlgoFileLogger(categoryName, writer);
        }

        public void Dispose()
        {
            // CompareExchange 确保多线程下只执行一次
            if (Interlocked.CompareExchange(ref _disposed, 1, 0) != 0) return;

            foreach (var kv in _writers)
                kv.Value.Dispose();
        }
    }


    // -------------------------------------------------------------------------
    // ILogger 实现
    // -------------------------------------------------------------------------

    internal sealed class AlgoFileLogger : ILogger
    {
        private readonly string _category;
        private readonly AlgoFileWriter _writer;

        internal AlgoFileLogger(string category, AlgoFileWriter writer)
        {
            _category = category;
            _writer = writer;
        }

        public bool IsEnabled(LogLevel logLevel) => logLevel != LogLevel.None;

        public IDisposable BeginScope<TState>(TState state) => NullScope.Instance;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception exception,
            Func<TState, Exception, string> formatter)
        {
            if (!IsEnabled(logLevel)) return;

            var message = formatter?.Invoke(state, exception) ?? string.Empty;
            var entry = BuildJsonLine(logLevel, message, exception);
            _writer.Enqueue(entry);
        }

        private string BuildJsonLine(LogLevel level, string message, Exception ex)
        {
            // 手动序列化 JSON Lines（避免引入 Newtonsoft / System.Text.Json 依赖）
            var sb = new StringBuilder(256);
            sb.Append('{');
            AppendKV(sb, "ts",       DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff"), true);
            AppendKV(sb, "level",    level.ToString(),  true);
            AppendKV(sb, "category", _category,         true);
            AppendKV(sb, "message",  message,           ex != null);
            if (ex != null)
                AppendKV(sb, "exception", ex.ToString(), false);
            sb.Append('}');
            return sb.ToString();
        }

        /// <param name="hasMore">是否还有后续字段（决定是否追加逗号）</param>
        private static void AppendKV(StringBuilder sb, string key, string value, bool hasMore)
        {
            AppendJsonStr(sb, key);
            sb.Append(':');
            AppendJsonStr(sb, value ?? string.Empty);
            if (hasMore) sb.Append(',');
        }

        private static void AppendJsonStr(StringBuilder sb, string value)
        {
            sb.Append('"');
            foreach (char c in value)
            {
                switch (c)
                {
                    case '"':  sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\n': sb.Append("\\n");  break;
                    case '\r': sb.Append("\\r");  break;
                    case '\t': sb.Append("\\t");  break;
                    default:
                        // 控制字符转义
                        if (c < 0x20)
                            sb.AppendFormat("\\u{0:x4}", (int)c);
                        else
                            sb.Append(c);
                        break;
                }
            }
            sb.Append('"');
        }

        private sealed class NullScope : IDisposable
        {
            public static readonly NullScope Instance = new NullScope();
            public void Dispose() { }
        }
    }


    // -------------------------------------------------------------------------
    // 后台文件写入器（每个算法类别独立实例）
    // -------------------------------------------------------------------------

    internal sealed class AlgoFileWriter : IDisposable
    {
        private readonly ConcurrentQueue<string> _queue = new ConcurrentQueue<string>();
        private readonly AutoResetEvent _signal = new AutoResetEvent(false);
        private readonly Thread _thread;
        private readonly string _filePath;
        private volatile bool _stopping;

        internal AlgoFileWriter(string categoryName, string logDirectory)
        {
            // categoryName 示例：Vap.Algo.Badt.Fi.ProtectiveFilm.InspectionAlgo
            // 取倒数第二段作为子目录（命名空间最后一节），取最后一段作为文件名（类名）
            var parts = categoryName.Split('.');
            var className  = parts[parts.Length - 1];
            var subFolder  = parts.Length >= 2 ? parts[parts.Length - 2] : className;

            var dir  = Path.Combine(logDirectory, subFolder);
            Directory.CreateDirectory(dir);   // 确保子目录存在

            var date   = DateTime.Now.ToString("yyyyMMdd");
            _filePath  = Path.Combine(dir, $"{className}_{date}.txt");

            _thread = new Thread(WriteLoop)
            {
                IsBackground = true,
                Name = $"AlgoLog-{subFolder}.{className}"
            };
            _thread.Start();
        }

        public void Enqueue(string line)
        {
            _queue.Enqueue(line);
            _signal.Set();          // 唤醒写入线程
        }

        private void WriteLoop()
        {
            while (true)
            {
                _signal.WaitOne(500);   // 最多等 500ms，防止日志滞留

                Flush();

                if (_stopping && _queue.IsEmpty)
                    break;
            }
        }

        private void Flush()
        {
            if (_queue.IsEmpty) return;

            // 追加写入，发生 IO 异常时吞掉——日志不能让主业务崩溃
            try
            {
                using (var sw = new StreamWriter(_filePath, append: true, Encoding.UTF8))
                {
                    while (_queue.TryDequeue(out var line))
                        sw.WriteLine(line);
                }
            }
            catch { /* intentionally swallowed */ }
        }

        public void Dispose()
        {
            _stopping = true;
            _signal.Set();
            _thread.Join(millisecondsTimeout: 3000); // 最多等 3 秒让线程自然退出
            Flush();                                  // 最终兜底刷盘
        }
    }


}
