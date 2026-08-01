using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json;
using ReportLib.Models;
using NLog;
using NLog.Targets;
using NLog.Targets.Wrappers;
using NLog.Config;
using Microsoft.Extensions.Configuration;

namespace ReportLib.Lib
{
	public class Helpers
	{
		public static bool VerifyAccess(string accesskey)
		{
			var accessJsonPath = Path.Combine(Path.GetDirectoryName(System.Reflection.Assembly.GetEntryAssembly().Location),"access.json");
			var accessJson = File.ReadAllText(accessJsonPath);
			var access = JsonConvert.DeserializeObject<List<Access>>(accessJson);

			return access.Any(access1 => access1.accesskey == accesskey);
		}
		public static bool VerifyAccess2(string accesskey)
		{
			var accessJsonPath = Path.Combine("C:\\devel\\ReportServer\\binEx\\Debug", "access.json");
			var accessJson = File.ReadAllText(accessJsonPath);
			var access = JsonConvert.DeserializeObject<List<Access>>(accessJson);

			return access.Any(access1 => access1.accesskey == accesskey);
		}
	}

    public enum LogType {
        file,
        clickhouse
    }
    public class LogUtil
    {
        private Logger _logger;
        public Logger TheLogger
        {
            get { return _logger; }
        }

        public IConfiguration Configuration { get; }
        public string Logpath { get; }
        public string Attachtgt { get; }
        public string V { get; }

        public LogUtil(IConfiguration configuration, string logpath, string key, string logname = null, bool daily = false,LogType logType = LogType.file, Dictionary<string, object> opts = null)
        {
            var logConf = configuration.GetSection("clickhouse");
            this.Configuration = logConf;
            if (logType == LogType.file)
                InitFileLogger(logpath, key, logname, daily);
            else InitCHLogger(logpath, key, logname, daily, opts);
        }


        public Logger InitFileLogger(string logpath, string key, string logname = null, bool daily = false)
        {
            var config = new LoggingConfiguration();
            var ts = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            
            var target = new FileTarget() { 
                FileName = $"{logpath}/log-{key}-{ts.ToString()}.log", 
                CreateDirs = true,
                Layout = $"${{longdate}}|${{level:uppercase=true}}|${{message}}"
            };
            config.AddTarget("logfile", target);
           
            config.LoggingRules.Add(new LoggingRule("*", NLog.LogLevel.Debug, target));
            //LogManager.Configuration = config;

            if (daily)
            {
                config = new LoggingConfiguration();
                target = new FileTarget()
                {
                    FileName = $"{logpath}/${{shortdate}}.log",
                    CreateDirs = true,
                    Layout = "${longdate}|${level:uppercase=true}|${message}",
                    KeepFileOpen = false,            // false = release file after each write (safe for concurrency)
                    OpenFileCacheTimeout = 30        // optional: close file handles after 30 seconds
                };

                config.LoggingRules.Add(new LoggingRule("*", NLog.LogLevel.Debug, target));
            }
            
            //_logger = !string.IsNullOrEmpty(logname) ? LogManager.GetLogger(logname) : LogManager.GetCurrentClassLogger();
            //var logfac = new LogFactory(config);
            var logfac = new LogFactory();
            logfac.Configuration = config;
            _logger = !string.IsNullOrEmpty(logname) ? logfac.GetLogger(logname) : logfac.GetCurrentClassLogger();
            return _logger;
        }

        public Logger InitCHLogger(string logpath, string key, string logname = null, bool daily = false, Dictionary<string, object> opts = null)
        {
            try
            {
                //NLog.Common.InternalLogger.LogLevel = LogLevel.Trace;
                //NLog.Common.InternalLogger.LogFile = "bin/Debug/netcoreapp3.1/temp/internalLog.log";
                //NLog.Common.InternalLogger.LogToConsole = true;
                //NLog.Common.InternalLogger.LogToConsoleError = true;

                var connstr = Configuration.GetValue<string>("connstring");
                if (connstr == null) return _logger;
                if (opts == null) opts = new Dictionary<string, object>();
                var config = new LoggingConfiguration();
#if NETCORE

                var ts = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                var batchSize = Configuration.GetValue<int>("batchsize");
                var table = Configuration.GetValue<string>("table");
                var chtarget = new NLog.Targets.ClickHouse.ClickHouseTarget() { 
                    BatchSize = batchSize,
                    ConnectionString = connstr,
                    Name = "clickhouse",
                    TableName = table ?? "logs",

                };
                chtarget.Parameters.Add(new DatabaseParameterInfo(){Name = "time", DbType="DateTime", Layout="${date}"});
                chtarget.Parameters.Add(new DatabaseParameterInfo(){Name = "category", DbType="String", Layout="QRW"});
                chtarget.Parameters.Add(new DatabaseParameterInfo(){Name = "level", DbType="String", Layout="${level:uppercase=true}"});
                chtarget.Parameters.Add(new DatabaseParameterInfo(){Name = "log", DbType="String", Layout="${message}"});
                chtarget.Parameters.Add(new DatabaseParameterInfo(){Name = "reqId", DbType="String", Layout= (string)(opts["reqid"] ?? "")});
                //chtarget.Parameters.Add(new DatabaseParameterInfo(){Name = "userId", DbType="Guid", Layout= (string)(opts["userid"] ?? "")});
                chtarget.Parameters.Add(new DatabaseParameterInfo(){Name = "dbName", DbType="String", Layout= (string)(opts["dbname"] ?? "")});
                /* var target = new NLog.Targets.Wrappers.BufferingTargetWrapper(){};
                target.WrappedTarget = chtarget;
                config.AddTarget(logname, target); */
                //config.AddTarget(logname, chtarget);
                var bwtarget = new NLog.Targets.Wrappers.BufferingTargetWrapper() {
                    BufferSize =10000,
                    FlushTimeout = 5000,
                    OverflowAction = BufferingTargetWrapperOverflowAction.Flush,
                    WrappedTarget = chtarget
                };

                //config.LoggingRules.Add(new LoggingRule("*", LogLevel.Debug, target));
                //config.AddRuleForAllLevels(target);
                //config.AddRuleForAllLevels(chtarget);
                config.LoggingRules.Add(new LoggingRule("*", LogLevel.Debug, chtarget));

#endif
                var logfac = new LogFactory();
                //logfac.Configuration = config;
                logfac.Setup().LoadConfiguration(config);

                _logger = !string.IsNullOrEmpty(logname) ? logfac.GetLogger(logname) : logfac.GetCurrentClassLogger();
            }
            catch (System.Exception ex)
            {
                System.Console.WriteLine($"Error: {ex.Message}");
            }
            return _logger;                

        }

    }
}
