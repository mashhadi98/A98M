using NLog;
using NLog.Config;
using NLog.Layouts;
using NLog.Targets;
using NLog.Web;

namespace A98M.Web.Hosting;

internal static class SiteLogging
{
    public static void AddSiteLogging(this ILoggingBuilder logging)
    {
        logging.ClearProviders();
        logging.AddNLogWeb(new NLogAspNetCoreOptions { RemoveLoggerFactoryFilter = true }, services =>
        {
            var layout = new JsonLayout();
            layout.Attributes.Add(new JsonAttribute("timestamp", "${date:universalTime=true:format=o}"));
            layout.Attributes.Add(new JsonAttribute("level", "${level}"));
            layout.Attributes.Add(new JsonAttribute("category", "${logger}"));
            layout.Attributes.Add(new JsonAttribute("message", "${message:raw=true}"));
            layout.Attributes.Add(new JsonAttribute("traceId", "${event-properties:item=TraceId}"));
            layout.Attributes.Add(new JsonAttribute("failureType", "${event-properties:item=FailureType}"));
            layout.Attributes.Add(new JsonAttribute("queryType", "${event-properties:item=QueryType}"));

            var file = new FileTarget("daily")
            {
                FileName = Path.Combine(services.GetRequiredService<AppStorage>().Logs, "a98m.log"),
                ArchiveEvery = FileArchivePeriod.Day,
                MaxArchiveDays = 30,
                Layout = layout
            };
            var configuration = new LoggingConfiguration();
            configuration.AddRule(NLog.LogLevel.Info, NLog.LogLevel.Fatal, file, "A98M.*");
            return new LogFactory { Configuration = configuration };
        });
    }
}

