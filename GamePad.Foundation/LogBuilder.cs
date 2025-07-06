using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Serilog;
using Serilog.Core;
using Serilog.Events;

namespace GamePad.Foundation;

public static class LogBuilder
{
    public static void Build()
    {
        var fileLimitBytes = 30_000_000;

        var retainedFileCountLimit = 12;

        var folder = AppBasePath.GetAppDataFolder();
        folder = Path.Combine(folder, "Logs");
        Directory.CreateDirectory(folder);

        var logger = new LoggerConfiguration()
            // add a logging target for warnings and higher severity logs
            .WriteTo.File(
                $"{folder}\\gamepad-err-.log",
                restrictedToMinimumLevel: LogEventLevel.Warning,
                rollingInterval: RollingInterval.Month,
                retainedFileCountLimit: retainedFileCountLimit,
                rollOnFileSizeLimit: true,
                fileSizeLimitBytes: fileLimitBytes,
                outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss.fff} [{Level:u3}] {Message:lj}{NewLine}{Exception}"
            )
            // add a rolling file for all logs
            .WriteTo.File(
                $"{folder}\\gamepad-all-.log",
                rollingInterval: RollingInterval.Month,
                retainedFileCountLimit: retainedFileCountLimit,
                rollOnFileSizeLimit: true,
                fileSizeLimitBytes: fileLimitBytes,
                restrictedToMinimumLevel: LogEventLevel.Information,
                outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss.fff} [{Level:u3}] {Message:lj}{NewLine}{Exception}"
            )
            // set default minimum level
            .MinimumLevel.Debug()
            .CreateLogger();

        Log.Logger = logger;
    }
}
