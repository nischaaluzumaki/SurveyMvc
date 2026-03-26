using Serilog;

namespace Common
{
    public static class AppLoggers
    {
        public static ILogger Sql { get; set; }
            = Serilog.Core.Logger.None;
    }
}