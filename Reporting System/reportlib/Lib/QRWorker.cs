using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json;
using ReportLib.Lib;
using Microsoft.Extensions.Configuration;
using System.Net.Http;
using System.Diagnostics;
using Newtonsoft.Json.Linq;
using NLog;
using System.Xml;
using DevExpress.DataAccess.Json;
using System.Threading;
using ReportLib.Lib.CustomFunctions;
using DevExpress.Data.Filtering;
using Polly;
using ReportLib.reportlib.Models;
using NATS.Client;
using Microsoft.Extensions.Hosting;
using System.Globalization;
//using Sentry.Protocol;
//using Sentry;
using CSScriptLib;
using System.Collections;
using Npgsql;
using System.Data;
using DevExpress.DataAccess.Sql;
using DevExpress.DataAccess.ConnectionParameters;
using DevExpress.DataAccess.ObjectBinding;
using System.Text.RegularExpressions;
// using Svg;

namespace ReportLib.Lib
{

	public class QRWorker: IDisposable
	{
		private QRDTO _info;
		private string _path;
		private string _temppath;
        private string _scriptpath;
        private string _targetpath;
		private string _attachpath;
		private string _subrptpath;
		private string _resultpath;
		private string _fontpath;
		private string _logpath;
		// private bool _isSnap;
		//private static Prefs _prefs;
		private IConfiguration Configuration { get; set; }
		private ExtraConf ExConf { get; set; }
		//private int progressAmt;
		private int _pAmt = 0;
		private int _totalSteps = 11;
		private int _currStep;
		private int _delay = 1000;
		private bool _useLetterhead;

		public string _dataffn { get; set; }
		public string _bodyffn { get; set; }
		public string _orischemaffn { get; set; }
		public string _schemaffn { get; set; }
		public string _pocoffn { get; set; }
		public string _lttrhead_schemaffn { get; set; }
		public string _lttrheadffn { get; set; }
		public string _datajson { get; set; }
		public List<QRFile> _subrpts { get; set; }
		//tuple<fn:string,ffn:string>
		//public List<Tuple<string,string>> attachs { get; set; } //<fn, ffn>
		public List<QRFile> _attachs { get; set; } //<fn, ffn>

		public object _qrdata = null;
		public string _qrversion { get; set; }
		public string _servicename { get; set; }

		//private Statsd _statsd;
		//private IStatsDPublisher _statsd;

		private Logger _slogger;
		private Logger _dailylogger;
		private Logger _chlogger;

		private CancellationToken _ct;
		private IAsyncSubscription _sCancel;

		public bool _clientMode = false;
		public QRClientOpts _clientOpts;

		private IProgress<QRProgressReport> _progress;
		//private StringBuilder _log = new StringBuilder();
		private StringBuilder _errorlog = new StringBuilder();
		private bool _useCaching;
        private bool _useNewtonsoft;

        public IHostApplicationLifetime lifetime { get; set; }

		public bool _IsTest { get; set; }
		public QRTest _test { get; set; }

		public Stopwatch _timer { get; set; }

		public bool _isDirectPG {
			get { return _info.meta.expflags.Contains("qrworkerDirectPG") && !string.IsNullOrEmpty(_info.direct); }
		}

		/*private Dictionary<string, string> _export = new Dictionary<string, string>()
		{
			{"pdf",".pdf" }, {"excel",".xlsx" }, {"xlsx",".xlsx" }, {"xls",".xls" }, {"htm", ".html" }, {"html", ".html" }
		};*/

		private string mimeType
		{
			get
			{
				var mimet = "application/pdf";
				switch (_info.opts.exportas)
				{
					case "xlsx":
						mimet = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
						break;
					case "xls":
						mimet = "application/vnd.ms-excel";
						break;
					case "csv":
						mimet = "text/csv";
						break;
					case "htm":
					case "html":
						mimet = "text/html";
						break;
					case "bmp":
						mimet = "image/bmp";
						break;
					case "jpg":
						mimet = "image/jpg";
						break;
					case "png":
						mimet = "image/png";
						break;
					case "prnx":
						mimet = "application/octet-stream";
						break;
					default:
						mimet = "application/pdf";
						break;
				}
				return mimet;
			}//{"bmp", ".bmp" }, {"jpg", ".jpg" }, {"png", ".png" }
		}

		public QRWorker()
		{
			init();
		}
		public QRWorker(QRDTO dto, Prefs pref)
		{
			_info = dto;
			_qrversion = _info._qrversion;
			//_prefs = pref;
			_pAmt = 0;
			_useLetterhead = false;
			init();
		}
		public QRWorker(QRDTO dto, IConfiguration conf)
		{
			_info = dto;
			_qrversion = _info._qrversion;
			//_prefs = pref;
			//Configuration = (IConfigurationRoot)AppDomain.CurrentDomain.GetData("prefs");
			Configuration = (IConfiguration)conf;
			//var testConf = Configuration["Logging:IncludeScopes"];
			_pAmt = 0;
			_currStep = 0;
			//attachs = new List<Tuple<string, string>>();
			_attachs = new List<QRFile>();
			_servicename = Configuration?["serviceName"] ?? "qrworker1";
			
			//var statsdurl = Configuration?["statsdurl"] ?? "stats.onm4.com";
			//var statsdport = Convert.ToInt32(Configuration?["statsdport"] ?? "19997");
			//var statsdconntype = Configuration?["statsdconntype"] ?? "tcp";
			//Console.WriteLine($"Statsd config => lib: lukevenediger/statsd-csharp-client, statsdurl: {statsdurl}, statsdport: {statsdport}, statsdconntype: {statsdconntype}");
			//addToLogger($"Statsd config => lib: lukevenediger/statsd-csharp-client, statsdurl: {statsdurl}, statsdport: {statsdport}, statsdconntype: {statsdconntype}");

			_useCaching = Configuration.GetValue<bool>("useCaching");
			var isDebug = Configuration.GetValue<bool>("debug");
			if (isDebug) _info.opts.debug = true;

			/* var connType = ConnectionType.Tcp;
			switch (statsdconntype)
			{
				case "udp":
					connType = ConnectionType.Udp;
					break;
				default:
					connType = ConnectionType.Tcp;
					break;
			}
			_statsd = new Statsd(statsdurl, statsdport, connType, _servicename, false, true, 3); */
			/*var statsDConfig = new StatsDConfiguration { Host = statsdurl, Port = statsdport, Prefix = _servicename, SocketProtocol = SocketProtocol.Udp, OnError = (sException) => {
				Console.WriteLine($"statsd error: {sException.Message} {sException.StackTrace}");
				return true;
			} };
			_statsd = new StatsDPublisher(statsDConfig);*/

			init();
		}
		public QRWorker(QRDTO dto, IConfiguration conf, ExtraConf extraconf, CancellationToken ct, IAsyncSubscription sCancel = null)
		{
			_info = dto;
			_qrversion = _info._qrversion;
			//_prefs = pref;
			//Configuration = (IConfigurationRoot)AppDomain.CurrentDomain.GetData("prefs");
			Configuration = (IConfiguration)conf;
			ExConf = extraconf;
			//var testConf = Configuration["Logging:IncludeScopes"];
			_pAmt = 0;
			_currStep = 0;
			//attachs = new List<Tuple<string, string>>();
			_attachs = new List<QRFile>();
			_servicename = Configuration?["serviceName"] ?? "qrworker1";

			/* var statsdurl = Configuration?["statsdurl"] ?? "stats.onm4.com";
			var statsdport = Convert.ToInt32(Configuration?["statsdport"] ?? "19997");
			var statsdconntype = Configuration?["statsdconntype"] ?? "tcp";
			//Console.WriteLine($"Statsd config => lib: lukevenediger/statsd-csharp-client, statsdurl: {statsdurl}, statsdport: {statsdport}, statsdconntype: {statsdconntype}");
			addToLogger($"Statsd config => lib: lukevenediger/statsd-csharp-client, statsdurl: {statsdurl}, statsdport: {statsdport}, statsdconntype: {statsdconntype}"); */
			if (_info.opts == null) _info.opts = new QROpts();
			_useCaching = Configuration.GetValue<bool>("useCaching");
			var isDebug = Configuration.GetValue<bool>("debug");
			if (isDebug) _info.opts.debug = true;

			/* var connType = ConnectionType.Tcp;
			switch (statsdconntype)
			{
				case "udp":
					connType = ConnectionType.Udp;
					break;
				default:
					connType = ConnectionType.Tcp;
					break;
			}
			_statsd = new Statsd(statsdurl, statsdport, connType, _servicename, false, true, 3); */
			/*var statsDConfig = new StatsDConfiguration { Host = statsdurl, Port = statsdport, Prefix = _servicename, SocketProtocol = SocketProtocol.Udp, OnError = (sException) => {
				Console.WriteLine($"statsd error: {sException.Message} {sException.StackTrace}");
				return true;
			} };
			_statsd = new StatsDPublisher(statsDConfig);*/

			_ct = ct;
			if (sCancel != null) _sCancel = sCancel;

			addToLogger($"IsTest: {extraconf.IsTest}", "init");
			if (extraconf.IsTest) {
				_IsTest = extraconf.IsTest;
				_test = extraconf.test;
				addToLogger($"IsTest: {_IsTest}", "init");
			}
			if(!_info._isTest) init();
		}

		public QRWorker(QRDTO dto)
		{
			_info = dto;
			_qrversion = _info._qrversion;
			//_prefs = pref;
			//Configuration = (IConfigurationRoot)AppDomain.CurrentDomain.GetData("prefs");
			//Configuration = (IConfiguration)conf;
			Configuration = new ConfigurationBuilder().Build();
			ExConf = new ExtraConf();
			//var testConf = Configuration["Logging:IncludeScopes"];
			_pAmt = 0;
			_currStep = 0;
			//attachs = new List<Tuple<string, string>>();
			_attachs = new List<QRFile>();
			_servicename = Configuration?["serviceName"] ?? "qrworker1";
			_useCaching = Configuration.GetValue<bool>("useCaching");
			_useNewtonsoft = Configuration.GetValue<bool>("useNewtonsoft");
			var isDebug = Configuration.GetValue<bool>("debug");
			if (isDebug) _info.opts.debug = true;

			if (string.IsNullOrEmpty(_info.meta.fskey)) _info.meta.fskey = "seaweed";

			/* var statsdurl = Configuration?["statsdurl"] ?? "stats.onm4.com";
			var statsdport = Convert.ToInt32(Configuration?["statsdport"] ?? "19997");
			var statsdconntype = Configuration?["statsdconntype"] ?? "tcp";
			Console.WriteLine($"Statsd config => lib: lukevenediger/statsd-csharp-client, statsdurl: {statsdurl}, statsdport: {statsdport}, statsdconntype: {statsdconntype}");

			var connType = ConnectionType.Tcp;
			switch (statsdconntype)
			{
				case "udp":
					connType = ConnectionType.Udp;
					break;
				default:
					connType = ConnectionType.Tcp;
					break;
			}
			_statsd = new Statsd(statsdurl, statsdport, connType, _servicename, false, true, 3); */
			/*var statsDConfig = new StatsDConfiguration { Host = statsdurl, Port = statsdport, Prefix = _servicename, SocketProtocol = SocketProtocol.Udp, OnError = (sException) => {
				Console.WriteLine($"statsd error: {sException.Message} {sException.StackTrace}");
				return true;
			} };
			_statsd = new StatsDPublisher(statsDConfig);*/

			//_ct = ct;
			//if (sCancel != null) _sCancel = sCancel;
			init();
		}

		public async Task testQR(string path, QRTest qrtest) {

			#region Init Paths
			_path = path;
			_info.key = "test";
			//_path = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
			_temppath = Path.Combine(_path, "temp");
			_targetpath = Path.Combine(_temppath, "test");
			var nonComplete = new string[] {"user", "folder", "email"};
			//var attachtgt = !nonComplete.Contains(_info.complete) ? $"attachs-{_info.complete}" : $"attachs-{_info.hash}";
			//var attachtgt = !nonComplete.Contains(_info.complete) ? $"{_info.complete}" : $"{_info.hash}";
			var attachtgt = $"{_info.hash}{DateTimeOffset.Now.ToUnixTimeMilliseconds()}";
			//_attachpath = Path.Combine(_targetpath, $"attachs-{_info.appref}");
			_resultpath = Path.Combine(_targetpath, attachtgt);
			_attachpath = Path.Combine(_resultpath, "attachs");
			_subrptpath = Path.Combine(_targetpath, "subrpts");
			_fontpath = Path.Combine(_path, "fonts");
			_logpath = Path.Combine(_temppath, "logs");
			if (!Directory.Exists(_targetpath)) Directory.CreateDirectory(_targetpath);
			if (!Directory.Exists(_resultpath)) Directory.CreateDirectory(_resultpath);
			if (!Directory.Exists(_attachpath)) Directory.CreateDirectory(_attachpath);
			if (!Directory.Exists(_subrptpath)) Directory.CreateDirectory(_subrptpath);
			if (!Directory.Exists(_logpath)) Directory.CreateDirectory(_logpath);
			#endregion
			var anotherbodyffn = Path.Combine(_resultpath, "body_nopoco.repx");
			if (File.Exists(anotherbodyffn)) File.Delete(anotherbodyffn);
			File.Copy(qrtest.bodyffn, anotherbodyffn);
			_bodyffn = anotherbodyffn;
			_dataffn = qrtest.dataffn;

			if (File.Exists(_dataffn))
			{
				//datajson = File.ReadAllText(dataffn);
				_datajson = await Utils.ReadTextAsync(_dataffn);
			}

			string bodyCntnt = await Utils.ReadTextAsync(_bodyffn);
			string progressMsg = "Skip splitting body repx to parts of body & schema";
			Tuple<string, string, string, bool> bodyNschema = Utils.GetEmbeddedSchema(bodyCntnt);
			if (bodyNschema != null)
			{
				if (bodyNschema.Item4) {
					string pocofn = "script.cs";
					_pocoffn = Path.Combine(_resultpath, pocofn);

					_info.pocofn = pocofn;
					_info.isUsePoco = true;

#if NETCORE
					await File.WriteAllTextAsync(_pocoffn, bodyNschema.Item2, Encoding.UTF8);
					await File.WriteAllTextAsync(_bodyffn, bodyNschema.Item1, Encoding.UTF8);
#else
					File.WriteAllText(_pocoffn, bodyNschema.Item2, Encoding.UTF8);
					File.WriteAllText(_bodyffn, bodyNschema.Item1, Encoding.UTF8);
#endif
					progressMsg = $"Split body & poco file: {_pocoffn}";
				}
				else {
					if (!string.IsNullOrEmpty(bodyNschema.Item2) && string.IsNullOrEmpty(bodyNschema.Item3))
					{
						string schemafn = _info.schemafn ?? "schema.xml";
						_schemaffn = Path.Combine(_resultpath, schemafn);
						_orischemaffn = Path.Combine(_resultpath, "orischema.xml");
						//await Utils.WriteTextAsync(_schemaffn, bodyNschema.Item2);
#if NETCORE
						await File.WriteAllTextAsync(_schemaffn, bodyNschema.Item2, Encoding.UTF8);
						await File.WriteAllTextAsync(_bodyffn, bodyNschema.Item1, Encoding.UTF8);
#else
						File.WriteAllText(_schemaffn, bodyNschema.Item2, Encoding.UTF8);
						File.WriteAllText(_bodyffn, bodyNschema.Item1, Encoding.UTF8);
#endif

						//resave body without schema
						//await Utils.WriteTextAsync(_bodyffn, bodyNschema.Item1);
						progressMsg = $"Split body & schema file: {_schemaffn}";
					}
					else progressMsg = $"Splitting body & schema failed: schema part missing or have error: {(!string.IsNullOrEmpty(bodyNschema.Item3) ? bodyNschema.Item3 : "")}";

				}
			}

			var obj = GetRptData();
			System.Console.WriteLine(obj);

		}
		private void init()
		{
			//CriteriaOperator.RegisterCustomFunction(new JoinArrayOfString());
			//if (string.IsNullOrEmpty(_info.locale)) _info.locale = "en-MY";
			try {
				if (!_info.meta.expflags.Contains("disableQRNewtonsoft")) _useNewtonsoft = true;
				if (_useNewtonsoft) DevExpress.DataAccess.Native.Json.JsonLoaderHelper.ProcessingLibrary = DevExpress.DataAccess.Native.Json.JsonLoaderHelper.JsonProcessingLibrary.NewtonsoftJson;
				else DevExpress.DataAccess.Native.Json.JsonLoaderHelper.ProcessingLibrary = DevExpress.DataAccess.Native.Json.JsonLoaderHelper.JsonProcessingLibrary.SystemTextJson;
				
				if (string.IsNullOrEmpty(_info.opts.locale)) _info.opts.locale = "en-MY";
				// _isSnap = false;
				if (!string.IsNullOrEmpty(_info.schema)) _totalSteps++;
				if (_info.subrpts != null && _info.subrpts.Count > 0) _totalSteps++;
				#region Init Paths
				var attachtgt = $"{_info.hash}{DateTimeOffset.Now.ToUnixTimeMilliseconds()}";
				_path = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
				_temppath = Path.Combine(_path, "temp", _info.dbname ?? _info.context.hostname);
				_scriptpath = Path.Combine(_temppath, $"{_info.key}_{attachtgt}_script.dll");
				_targetpath = Path.Combine(_temppath, _info.key);
				var nonComplete = new string[] {"user", "folder", "email"};
				//var attachtgt = !nonComplete.Contains(_info.complete) ? $"attachs-{_info.complete}" : $"attachs-{_info.hash}";
				//var attachtgt = !nonComplete.Contains(_info.complete) ? $"{_info.complete}" : $"{_info.hash}";
				//_attachpath = Path.Combine(_targetpath, $"attachs-{_info.appref}");
				_resultpath = Path.Combine(_targetpath, attachtgt);
				if (Directory.Exists(_resultpath)) {
					Directory.Delete(_resultpath, true);
				}
				_attachpath = Path.Combine(_resultpath, "attachs");
				_subrptpath = Path.Combine(_targetpath, "subrpts");
				_fontpath = Path.Combine(_path, "fonts");
				_logpath = Path.Combine(_temppath, "logs");
				Dictionary<string, Boolean> dirCreated = new Dictionary<string, Boolean>();
				if (!Directory.Exists(_targetpath)) 
				{
					Directory.CreateDirectory(_targetpath);
					dirCreated.Add("_targetpath", true);
				}
				if (!Directory.Exists(_resultpath)) 
				{
					Directory.CreateDirectory(_resultpath);
					dirCreated.Add("_resultpath", true);
				}
				if (!Directory.Exists(_attachpath)) 
				{
					Directory.CreateDirectory(_attachpath);
					dirCreated.Add("_attachpath", true);
				}
				if (!Directory.Exists(_subrptpath)) 
				{
					Directory.CreateDirectory(_subrptpath);
					dirCreated.Add("_subrptpath", true);
				}
				if (!Directory.Exists(_logpath)) 
				{
					Directory.CreateDirectory(_logpath);
					dirCreated.Add("_logpath", true);
				}
				#endregion

				var _logObj = new LogUtil(Configuration, _logpath, attachtgt, "sLogger");
				_slogger = _logObj.TheLogger;

				var _logObj2 = new LogUtil(Configuration, _logpath, attachtgt, "dailyLogger", true);
				_dailylogger = _logObj2.TheLogger;

				var chOpts = new Dictionary<string, object>();
				chOpts.Add("reqid", _info.meta.reqId ?? "");
				chOpts.Add("userid", "db855e41-854e-4738-9b24-ccee51ac3a5e");
				chOpts.Add("qrversion", _qrversion ?? "");
				chOpts.Add("dbname", _info.dbname);
				var _logObj3 = new LogUtil(Configuration, _logpath, attachtgt, "chlogger", false, LogType.clickhouse, chOpts);
				_chlogger = _logObj3?.TheLogger;

				addToLogger($"Init paths: _temppath: {_temppath} ({(dirCreated["_temppath"] ? "Created" : "")})", "init");
				addToLogger($"Init paths: _targetpath: {_targetpath} ({(dirCreated["_targetpath"] ? "Created" : "")})", "init");
				addToLogger($"Init paths: _resultpath: {_resultpath} ({(dirCreated["_resultpath"] ? "Created" : "")})", "init");
				addToLogger($"Init paths: _attachpath: {_attachpath} ({(dirCreated["_attachpath"] ? "Created" : "")})", "init");
				addToLogger($"Init paths: _logpath: {_logpath} ({(dirCreated["_logpath"] ? "Created" : "")})", "init");
				addToLogger($"Init paths: _subrptpath: {_subrptpath} ({(dirCreated["_subrptpath"] ? "Created" : "")})", "init");
				addToLogger($"Ran Init successfully", "init");

				if (_info.opts != null && string.IsNullOrEmpty(_info.opts.exportas)) _info.opts.exportas = "pdf";
				if (_info.opts.debug) dumpObject(_info, Path.Combine(_resultpath, "dto.json"));
			}
			catch (Exception ex) {
				//Console.WriteLine($"QRWorker.init() {ex.Message}");
				addToLogger($"QRWorker.init() {ex.Message}");
			}

			/* if (Directory.Exists(_fontpath)) {
				var fontFiles = Directory.EnumerateFiles(_fontpath).Select(f => new FileInfo(f)).ToList();
				_attachs.AddRange(fontFiles.Select(f => new QRFile() {ffn = f.FullName, fn = f.Name, tags = new string[]{"font"}, mime = "font/ttf", bytes = f.Length}));

			} */
		}
		private int progressIncrement(bool step)
		{
			if (step) _currStep++;
			if (_currStep > _totalSteps) _currStep = _totalSteps;
			float inc = ((float)_currStep / _totalSteps) * 100;
			_pAmt = (int)Math.Round(inc);

			if (_pAmt > 100) _pAmt = 100;
			return _pAmt;
		}


		private void addProgress(QRProgressReport report, string TAG = "QRWorker", Exception e = null)
		{
			report.result.qrversion = _qrversion ?? "";
			report.result.servicename = _servicename ?? "";
			report.elapsed = _timer.ElapsedMilliseconds;
			_progress.Report(report);
			var logmsg = $"Progress: {report.progressAmt}, elapsed: {Utils.getElapsedStr(_timer)},  ok: {report.result.ok.ToString()}, done: {report.result?.done.ToString()}, workerid: {_servicename}, msg: {report?.result?.msg ?? ""}";
			//_log.AppendLine(logmsg);
			/*Console.WriteLine(logmsg);
			if (_slogger != null)
			{
				if (e != null) _slogger.Error(logmsg);
				else _slogger.Debug(logmsg);
			}*/
			if (e != null) {
				//send sentry
				var sdata = new Dictionary<string, string>() {
                    {"errmsg", e.Message},
                    {"stack", e.StackTrace},
                    {"method", TAG},
                };
                //Utils.SendSentry($"QRWorker progress error: {e.Message}", SentryLevel.Error, report.data, sdata);
			}
			addToLogger(logmsg, TAG, e);
		}

		private void addToLogger(string logmsg, string TAG = "QRWorker", Exception e = null)
		{
			logmsg = $"[{TAG}] Version:{_qrversion}, {logmsg}";
			Console.WriteLine(logmsg);
			if (e != null) {
				logmsg = $"{logmsg}\nstack: {e.StackTrace}";
				_errorlog.AppendLine(logmsg);
			}
			if (_slogger != null)
			{
				if (e != null) _slogger.Error(logmsg);
				else _slogger.Debug(logmsg);
			}
			if (_dailylogger != null)
			{
				if (e != null) _dailylogger.Error(logmsg);
				else _dailylogger.Debug(logmsg);
			}

			if (_chlogger != null)
			{
				if (e != null) _chlogger.Error(logmsg);
				else _chlogger.Debug(logmsg);
			}
		}

		private void dumpLogsAsync()
		{
			/*if (_log.Length > 0) {
				var logPath = Path.Combine(_resultpath, $"_log-{_info.complete}.log");
				File.WriteAllText(logPath, _log.ToString());
			}*/
			if (_errorlog.Length > 0) {
				var elogPath = Path.Combine(_resultpath, $"_errorlog-{_info.complete}.log");
				File.WriteAllText(elogPath, _errorlog.ToString());
			}
		}

		private void dumpObject(object obj, string ffn)
		{
			try
			{
				var str = JsonConvert.SerializeObject(obj);
				File.WriteAllText(ffn, str);
			}
			catch (System.Exception ex)
			{
				addToLogger($"dumpObject {ex.Message} {ex.StackTrace}", "QRWorker.dumpObject");
			}
		}

		public async Task<QRResult> BuildQR(IProgress<QRProgressReport> progress)
		{
			var TAG = "BuildQR";
			_progress = progress;
			_timer = Stopwatch.StartNew();
			addToLogger($"Starts building QR: {JsonConvert.SerializeObject(_info)}", TAG);
			//SlugHelper helper = new SlugHelper();
			//var skey = helper.GenerateSlug(_info.key);
			//var sdbname = helper.GenerateSlug(_info.dbname);
			//var _timer = Stopwatch.StartNew();
			//_statsd.Increment("jobs");
			//_statsd.Increment($"jobs.{skey}");
			//_statsd.Increment($"jobs.{sdbname}");
			/* await _statsd.LogCountAsync("jobs");
			await _statsd.LogCountAsync($"jobs.{skey}");
			await _statsd.LogCountAsync($"jobs.{sdbname}");
			await _statsd.LogGaugeAsync("jobsGauge", 1); */
			if (_info.opts.debug) Utils.logMemoryUsage("01");

			//addToLogger($"");
			//addToLogger($"Starts building QR: {JsonConvert.SerializeObject(_info)}", TAG);
			/*using (var timer1 = _statsd.StartTimer($"jobs.ts.{skey}"))
			{*/
				try
				{
					if (_ct.IsCancellationRequested) {
						addToLogger($"Cancellation requested", TAG);
						throw new CancelGenException();
					}
					if (_info.Complete())
					{
						addToLogger($"DTO is complete", TAG);
						if (_info.opts.debug) Utils.logMemoryUsage("02");
						if (!_clientMode) await PrepareFilesNData(); //Step 1-8
						var useJSONDS = false;

						if (!string.IsNullOrEmpty(_bodyffn) && File.Exists(_bodyffn))
						{
							try
							{
								addToLogger($"Parsing QR body options", TAG);
								XmlDocument doc = new XmlDocument();
								doc.Load(_bodyffn);
								XmlNodeList nodes = doc.SelectNodes("//CalculatedFields");
								XmlNode calc = null;
								var itemNames = new List<string>() { "_qrdver", /*"_m4ver", "_lthdver",*/ "_usejsonds", "_dxver", "_uts" };
								if (nodes != null && nodes.Count > 0) calc = nodes[0];

								if (calc != null)
								{
									foreach (XmlNode row in calc.ChildNodes.Cast<XmlNode>().Where(n => itemNames.Contains(n.Attributes["Name"].Value)))
									{
										var rowName = row.Name;
										var atts = row.Attributes.Cast<XmlAttribute>().ToDictionary(a => a.Name, a => a.Value);
										if (atts["Name"] == "_usejsonds")
										{
											useJSONDS = atts["Expression"] == "'True'";
											//Console.WriteLine($"[testOptions]=> _usejsonds: {atts["Expression"] == "'True'"}");
										}
									}
								}
								if (_info.opts.debug) Utils.logMemoryUsage("03");
							}
							catch (Exception ex)
							{
								var errorMsg = $"Error while getting QR body options, msg: {ex.Message}";
								//Console.WriteLine($"Error: {errorMsg}, stack: {e.StackTrace}");
								//_progress.Report(new QRProgressReport() { progressAmt = _pAmt, data = _info, result = new QRResult() { ok = false, done = false, msg = errorMsg, stack = GetStack(e) } });
								addProgress(new QRProgressReport() { progressAmt = _pAmt, data = _info, result = new QRResult() { ok = false, done = false, msg = errorMsg } }, TAG, ex);
							}
							addProgress(new QRProgressReport() { progressAmt = _pAmt, data = _info, result = new QRResult() { ok = true, done = false, msg = $"parsing body repx meta data, useJSONDS: {useJSONDS.ToString()}" } }, TAG);
						}

						var fid = "";
						long size = 0;
						var targetffn = "";
						FileInfo f = null;


						if (_info.isUsePoco) {
							dynamic obj = await QRWithPoco(progress, fid, targetffn, f, size);
							fid = obj.fid;
							size = obj.size;
							targetffn = obj.targetffn;
							f = obj.f;
						}
						else {
							dynamic obj = await QRWithSchema(progress, fid, targetffn, f, size, useJSONDS);
							fid = obj.fid;
							size = obj.size;
							targetffn = obj.targetffn;
							f = obj.f;

						}

						//RunScript(Path.Combine(_targetpath, "attach"));
						//RunScript(@"C:\devel\fonts");
						//InstallFont(_attachpath);
						//InstallFont(@"C:\devel\fonts");


						/* if (_errorlog.Length == 0) {
							_errorlog.AppendLine("Test error #1: Lorem ipsum dolor sit amet, consectetur adipiscing elit, sed do eiusmod tempor incididunt ut labore");
							_errorlog.AppendLine("Test error #2: Sed ut perspiciatis unde omnis iste natus error sit voluptatem accusantium doloremque laudantium, totam rem aperiam");
							_errorlog.AppendLine("Test error #2: in voluptate velit esse cillum dolore eu fugiat nulla pariatur.");
						} */

						//step 11 - upload result file
						try
						{
							if (!string.IsNullOrEmpty(_info.result) && isUrl(_info.result) && File.Exists(targetffn) && !_IsTest)
							{
								fid = _info.result.Substring(_info.result.LastIndexOf("/", StringComparison.Ordinal) + 1);
								if (_info.meta.fskey == "minio") fid = _info.resultid;
								//await Upload(_info.result, targetffn, () => { });

								//await Utils.UploadAsync(_info.result, targetffn, _logger);
								//addProgress(new QRProgressReport() {progressAmt = progressIncrement(false), data = _info, result = new QRResult() { ok = true, done = false, msg = $"Upload report attempt #{retries} to {_info.result}" }}, TAG);

								await Policy
									.Handle<Exception>()
									.WaitAndRetryAsync(5, retryAttempt => TimeSpan.FromSeconds(3), (exception, timeSpan, retryCount, context) =>
									{
										string emsg = exception != null ? (exception.Message ?? "") : "";
										addProgress(new QRProgressReport() { progressAmt = progressIncrement(false), data = _info, result = new QRResult() { ok = true, done = false, msg = $"Upload report attempt #{retryCount} to {_info.result}, errorMsg: {emsg}" } }, TAG);
									})
									.ExecuteAsync(() => {
										if (_info.meta.fskey == "minio") {
											if (_info.resultMethod == ResultMethod.POST) {
												//return Utils.UploadPOSTAsync(_info.result, targetffn, _info.resultFormData, _info, _slogger);
												return Utils.UploadPOSTAsCurl(_info.result, targetffn, _info.resultFormData, _info, _slogger);
											}
											else {
												//return Utils.UploadPutAsync(_info.result, targetffn, _slogger);
												return Utils.UploadPUTAsCurl(_info.result, targetffn, _info.resultFormData, _info, _slogger);
												
											}
										}
										else {
											return Utils.UploadAsync(_info.result, targetffn, _slogger);

										}
									});
								//_progress.Report(new QRProgressReport() {progressAmt = progressIncrement(true), data = _info, result = new QRResult() { ok = true, done = false, msg = $"Uploaded report to {_info.result}" }});
								addProgress(new QRProgressReport() { progressAmt = progressIncrement(true), data = _info, result = new QRResult() { ok = true, done = false, msg = $"Uploaded report to {_info.result}" } }, TAG);
								/*Upload(_info.result, targetffn, () =>
									progress.Report(new QRProgressReport() { progressAmt = progressIncrement(10), data = _info,
										result = new QRResult() { ok = true, done = false, msg = $"Uploaded report to {_info.result}" } }) );*/
							}
							else
							{
								//fid = //SeaweedUpload(targetffn);
								if (!_IsTest) throw new Exception("Result url was not supplied or report file does not exist. Cannot upload report result");
								else {
									Console.WriteLine("Test mode end");
								}
							}
							if (_info.opts.debug) Utils.logMemoryUsage("08");
						}
						catch (Exception e)
						{
							var tmsg = Utils.getExceptionMsgs(e);
							var errorMsg = $"Error Uploading generated report to {_info.result ?? "[NoUrlProvided]"}, reason: {tmsg}";
							//Console.WriteLine($"Error: {errorMsg}, stack: {e.StackTrace}");
							//_progress.Report(new QRProgressReport() { progressAmt = progressIncrement(true), data = _info, result = new QRResult() { ok = false, done = false, msg = errorMsg, stack = GetStack(e) } });
							addProgress(new QRProgressReport() { progressAmt = progressIncrement(true), data = _info, result = new QRResult() { ok = false, done = false, msg = errorMsg } }, TAG, e);
						}

						if (File.Exists(targetffn))
						{
							f = new FileInfo(targetffn);
							size = f != null ? f.Length : 0;
						}
						try
						{
							if (!_info.opts.debug) {
								//File.Delete(bodyffn);
								//File.Delete(layoutffn);
								addToLogger($"deleting bodyffn {_bodyffn}", "QRWorker.BuildQR");
								await Task.Run(() => File.Delete(_bodyffn));
								if (!string.IsNullOrEmpty(_lttrheadffn) && File.Exists(_lttrheadffn))
								{
									addToLogger($"deleting layoutffn {_lttrheadffn}", "QRWorker.BuildQR");
									await Task.Run(() => File.Delete(_lttrheadffn));
								}
								addToLogger($"deleting dataffn {_dataffn}", "QRWorker.BuildQR");
								if (!string.IsNullOrEmpty(_dataffn) && File.Exists(_dataffn)) await Task.Run(() => File.Delete(_dataffn));

								addToLogger($"deleting schemaffn {_schemaffn}", "QRWorker.BuildQR");
								if (!string.IsNullOrEmpty(_schemaffn) && File.Exists(_schemaffn)) await Task.Run(() => File.Delete(_schemaffn));
								//await Task.Run(() => f.Delete());

							}
						}
						catch (Exception e)
						{
							var tmsg = Utils.getExceptionMsgs(e);
							addToLogger($"Error on cleanup => {tmsg}", "QRWorker.BuildQR", e);
							//if (_slogger != null) _slogger.Debug($"cleanup Error: {e.Message}, stack: {e.StackTrace}");
						}

						//Console.WriteLine("fid: {0}",fid);
						_pAmt = 100;
						var msg = $"Finished QR job";
						if (f == null) { msg = $"{msg} : Exported report file not found, an error occured"; }
						var res = new QRResult()
						{
							ok = f != null,
							done = true,
							msg = msg,
							fid = fid,
							filename = f != null ? Path.GetFileName(targetffn) : "",
							mime = mimeType,
							fhash = f != null ? getHash(targetffn) : "",
							size = size,
							hash = _info.hash,
							key = _info.key,
							appref = _info.appref
						};
						//return new { ok = true, fid, filename = Path.GetFileName(targetffn), mime = mimeType, fhash = getHash(targetffn), size = f != null ? f.Length : 0, _info.hash, _info.key, _info.appref };
						//_progress.Report(new QRProgressReport() { progressAmt = _pAmt, data = _info, result = res });
						var report = new QRProgressReport() { progressAmt = _pAmt, data = _info, result = res };
						if (_errorlog.Length > 0) report.errorlog = _errorlog.ToString();
						addProgress(report, TAG);
						dumpLogsAsync();
						await Task.Delay(1000);
						addToLogger($"QR build done", TAG);
						/* await _statsd.LogCountAsync("jobs", -1);
						await _statsd.LogCountAsync($"jobs.{skey}", -1);
						await _statsd.LogCountAsync($"jobs.{sdbname}", -1);
						await _statsd.LogGaugeAsync("jobsGauge", -1); */
						var sw = _timer.ElapsedMilliseconds;
						_timer.Stop();
						//await _statsd.LogTimingAsync($"jobs.ts.{skey}", sw);
						if (_info.opts.debug) Utils.logMemoryUsage("09");
						if (_sCancel != null && _sCancel.IsValid) _sCancel.Unsubscribe();
						CheckOOMWarning(res);
						return res;
					}
					else
					{
						/*_pAmt = 100;
						var res = new QRResult() { ok = false, done = true, msg = $"Error: Incomplete data", hash = _info.hash, key = _info.key, appref = _info.appref };
						//return new { ok = false, hash = _info.hash ?? "", key = _info.key ?? "", error = "Incomplete data" };
						//_progress.Report(new QRProgressReport() { progressAmt = _pAmt, data = _info, result = res });
						var report = new QRProgressReport() { progressAmt = _pAmt, data = _info, result = res };
						if (_errorlog.Length > 0) report.errorlog = _errorlog.ToString();
						addProgress(report, TAG);
						dumpLogsAsync();
						await Task.Delay(1000);
						addToLogger($"QR build done", TAG);
						return res;*/
						throw new Exception($"Error: Incomplete data");
					}
				}
				catch (Exception eex)
				{
					_pAmt = 100;
					var res = new QRResult() { ok = false, done = true, msg = $"{eex.Message}", hash = _info.hash, key = _info.key, appref = _info.appref };
					//return new { ok = false, hash = _info.hash ?? "", key = _info.key ?? "", error = "Incomplete data" };
					//_progress.Report(new QRProgressReport() { progressAmt = _pAmt, data = _info, result = res });
					var report = new QRProgressReport() { progressAmt = _pAmt, data = _info, result = res };
					if (_errorlog.Length > 0) report.errorlog = _errorlog.ToString();
					addProgress(report, TAG);
					dumpLogsAsync();
					await Task.Delay(1000);
					addToLogger($"QR build done", TAG);
					/* await _statsd.LogCountAsync("jobs", -1);
					await _statsd.LogCountAsync($"jobs.{skey}", -1);
					await _statsd.LogCountAsync($"jobs.{sdbname}", -1);
					await _statsd.LogCountAsync("jobs.errors"); */
					var sw = _timer.ElapsedMilliseconds;
					_timer.Stop();

					var sdata = new Dictionary<string, string>() {
						{"errmsg", eex.Message},
						{"stack", eex.StackTrace},
						{"method", TAG},
					};
					//Utils.SendSentry($"QRWorker.BuildQR error: {eex.Message}", SentryLevel.Error, _info, sdata);
					//await _statsd.LogTimingAsync($"jobs.ts.{skey}", sw);
					
					//if (eex.GetType() == typeof(CancelGenException)) await _statsd.LogCountAsync("jobs.cancelled");
					
					/*_statsd.Decrement("jobs");
					_statsd.Decrement($"jobs.{skey}");
					_statsd.Decrement($"jobs.{sdbname}");
					_statsd.Increment("jobs.errors");
					_statsd.Increment($"jobs.errors.{skey}");
					if (eex.GetType() == typeof(CancelGenException)) _statsd.Increment("jobs.cancelled");*/
					if (_sCancel != null && _sCancel.IsValid) _sCancel.Unsubscribe();
					CheckOOMError(eex);
					CheckOOMWarning(res);
					return res;
				}
			//}

		}

		public async Task<object> QRWithSchema(IProgress<QRProgressReport> progress, string fid, string targetffn, FileInfo f, long size, bool useJSONDS)
		{
			var TAG = "QRWithSchema";
			Datasource dsource = null;

			/* if (ExConf.fonts.Count > 0) {
				var fontlist = ExConf.fonts.Select(s => new Tuple<string, string>(Path.GetFileName(s), s)).ToList();
				attachs = attachs.Concat(fontlist).ToList();
			} */
			if (_ct.IsCancellationRequested) throw new CancelGenException();
			try
			{
				addProgress(new QRProgressReport() { progressAmt = _pAmt, data = _info, result = new QRResult() { ok = true, done = false, msg = $"Start build QR using schema" } }, TAG);
				addToLogger($"Building datasource", TAG);
				addProgress(new QRProgressReport() { progressAmt = _pAmt, data = _info, result = new QRResult() { ok = true, done = false, msg = $"DEBUG-start build datasource" } }, TAG);
				
				addToLogger($"handling report fn", "QRWorker.QRWithSchema");
				bool hasDisableReportFilenameTS = _info.meta.expflags.Contains("disableReportFilenameTS");
				var targetfn = (_info.opts.filename).Replace(",", "-");
				if (ReportGen._export.Values.ToList().Exists(s => targetfn.EndsWith(s)))
					targetfn = Path.GetFileNameWithoutExtension(targetfn) ?? targetfn;
				var targetext = ReportGen._export[_info.opts.exportas] ?? ".pdf";
				targetffn = Path.Combine(_resultpath, String.Format("{0}-{1:yyyyMMddhhmmss}{2}", targetfn, DateTime.Now, targetext));
				if(hasDisableReportFilenameTS) targetffn = Path.Combine(_resultpath, String.Format("{0}{1}", targetfn, targetext));

				//step 9 - parse data & convert to dataset
				addToLogger($"Parsing data", "QRWorker.QRWithSchema");
				addProgress(new QRProgressReport() { progressAmt = _pAmt, data = _info, result = new QRResult() { ok = true, done = false, msg = $"DEBUG-parsing data" } }, TAG);
				try
				{
					if (_info.opts.debug) Utils.logMemoryUsage("04");
					dsource = new Datasource(_datajson, isdateoffset: _info.settings != null ? _info.settings.isDateOffset : false, _attachs: _attachs);
					dsource.useOldTableNames = _info.settings != null ? _info.settings.useOldTableNames : false;
					dsource.locale = _info.opts.locale;
					dsource.useJSONDS = useJSONDS;
					dsource.useJSONDS = true;
					dsource._debug = _info.opts.debug;
					addProgress(new QRProgressReport() { progressAmt = _pAmt, data = _info, result = new QRResult() { ok = true, done = false, msg = $"DEBUG-check schema {_schemaffn ?? "no schema"}" } }, TAG);
					if (useJSONDS && !string.IsNullOrEmpty(_schemaffn))
					{
						try
						{
							JsonSchemaNode schema = JSNode.Deserialize(_schemaffn);
							if (schema != null) dsource.jsonSchema = schema;

						}
						catch (Exception ex1)
						{
							var emsg = ex1.Message;
							addToLogger($"schema parse Error: {emsg}", "QRWorker.QRWithSchema");
							if (_slogger != null) _slogger.Debug($"schema parse Error: {emsg}, stack: {ex1.StackTrace}");
							addProgress(new QRProgressReport() { progressAmt = _pAmt, data = _info, result = new QRResult() { ok = false, done = false, msg = emsg } }, TAG, ex1);

						}

					}
					//dsource.inferJSONSchema = true;
					dsource.inferJSONSchema = dsource.jsonSchema == null;
					if (dsource.inferJSONSchema) dsource.isQRD = true;
					addProgress(new QRProgressReport() { progressAmt = _pAmt, data = _info, result = new QRResult() { ok = true, done = false, msg = $"DEBUG-inferJsonSchema: {dsource.inferJSONSchema}, isQRDinfer: {dsource.isQRD}" } }, TAG);
					dsource.qrversion = _qrversion ?? "";

					var watch = Stopwatch.StartNew();
					if (_info.meta.expflags.Contains("QRAltDSProcessing")) {
						dsource.m4version = _info.opts.m4ver;
						dsource.requester = $"{_info.requesterName ?? "unknown"}({_info.requester ?? "none"})";
						dsource.AltParseJsonData();
						
						addProgress(new QRProgressReport() { progressAmt = _pAmt, data = _info, result = new QRResult() { ok = true, done = false, msg = $"Ran QRAltDSProcessing in {Utils.getElapsedStr(watch)}" } }, TAG);
					}
					else {
						dsource.ParseToDataSet();
						
						addProgress(new QRProgressReport() { progressAmt = _pAmt, data = _info, result = new QRResult() { ok = true, done = false, msg = $"Ran dsource.ParseToDataSet in {Utils.getElapsedStr(watch)}" } }, TAG);
					}
					watch.Stop();

					if (_info.opts.debug) Utils.logMemoryUsage("05");
					try
					{
						var qrdataStr = "";
						addToLogger($"Exporting qrdata", "QRWorker.QRWithSchema");
						if (_info.meta.expflags.Contains("QRAltDSProcessing")) {
							qrdataStr = dsource.Json;
						}
						else {
							_qrdata = dsource.data;
							//var qrdataStr = JsonConvert.SerializeObject(_qrdata);
							qrdataStr = ((JToken)_qrdata).ToString();

						}
						var qrdataPath = Path.Combine(_resultpath, $"qrdata-{_info.complete}.json");
						addToLogger($"qrdataPath: {qrdataPath}", "QRWorker.QRWithSchema");
						File.WriteAllText(qrdataPath, qrdataStr ?? "");
					}
					catch (Exception e1)
					{
						var emsg = e1.Message;
						//addToLogger($"qrdata Error: {emsg}", "QRWorker.BuildQR", e1);
						//if (_slogger != null) _slogger.Debug($"qrdata Error: {emsg}, stack: {e1.StackTrace}");
						addProgress(new QRProgressReport() { progressAmt = _pAmt, data = _info, result = new QRResult() { ok = false, done = false, msg = emsg } }, TAG, e1);
					}
					if (_info.opts.debug) Utils.logMemoryUsage("06");
					//_progress.Report(new QRProgressReport() { progressAmt = progressIncrement(true), data = _info, result = new QRResult() { ok = true, done = false, msg = "parsing data and convert to DataSet" }});
					addProgress(new QRProgressReport() { progressAmt = progressIncrement(true), data = _info, result = new QRResult() { ok = true, done = false, msg = $"parsing data and convert to {(useJSONDS ? "JsonDS" : "DataSet")}", warnings = dsource.warnings ?? new List<string>() } }, TAG);
				}
				catch (Exception e)
				{
					var tmsg = Utils.getExceptionMsgs(e);
					var errorMsg = $"Error when parsing and converting data, msg: {tmsg}";
					//Console.WriteLine($"Error: {errorMsg}, stack: {e.StackTrace}");
					//_progress.Report(new QRProgressReport() { progressAmt = progressIncrement(true), data = _info, result = new QRResult() { ok = false, done = false, msg = errorMsg, stack = GetStack(e) } });
					addProgress(new QRProgressReport() { progressAmt = progressIncrement(true), data = _info, result = new QRResult() { ok = false, done = false, msg = errorMsg } }, TAG, e);
					CheckOOMError(e);
				}

				if (!string.IsNullOrEmpty(_bodyffn))
				{
					var bodyF = new FileInfo(_bodyffn);
					if (bodyF.Length == 0) { throw new Exception("Body QR template is empty file"); }
				}

				if (_info.opts.noLetterhead) _useLetterhead = false; //#11 exclude letterhead option
				// if (_isSnap) await GenerateSnapReport(dsource, targetffn, targetfn, progress);
				// else
				//await GenerateReport(dsource, targetffn, targetfn);
				await GenerateReportEx(dsource, targetffn, targetfn); //Step 10
				if (_info.opts.debug) Utils.logMemoryUsage("07");
				//targetffn = "/Users/raziff/Documents/devel/qrdotnetcore30/qrworker/bin/Debug/netcoreapp3.1/temp/stocktest.dev.datumcorp.com/Sales Invoice Listing/lLY_y1iclktq5T-hThv05Q1636437390962/Sales Invoice Listing-20211109015637.xlsx";

				
			}
			catch (Exception e)
			{
				//Console.WriteLine("Error: {0}, stack: {1}", e.Message, e.StackTrace);
				//return new { ok = false, hash = _info.hash, key = _info.key, error = e.Message, stack = e.StackTrace };
				var tmsg = Utils.getExceptionMsgs(e);
				var errorMsg = $"Error while processing a QR job, msg: {tmsg}";
				//Console.WriteLine($"Error: {errorMsg}, stack: {e.StackTrace}");
				//_progress.Report(new QRProgressReport() { progressAmt = _pAmt, data = _info, result = new QRResult() { ok = false, done = false, msg = errorMsg, stack = GetStack(e) } });
				addProgress(new QRProgressReport() { progressAmt = _pAmt, data = _info, result = new QRResult() { ok = false, done = false, msg = errorMsg } }, TAG, e);
				CheckOOMError(e);
			}
			return new { fid, targetffn, f, size};
			//return new QRResult();
		}

		public static Dictionary<string, IRptContract> _scripts;
        private QRDirect _direct;

        private IRptContract LoadScript() 
		{
			var scriptKey = $"{_info.key}_{_info.hash}_script.dll";
			if (_scripts == null) _scripts = new Dictionary<string, IRptContract>();
			if (!_scripts.ContainsKey(scriptKey))
			{
				//string pocoCScriptffn = Path.Combine(_resultpath, "script.dll");
				//string refAssName = CSScript.Evaluator.CompileAssemblyFromFile(_pocoffn, pocoCScriptffn);
				string refAssName = CSScript.Evaluator.CompileAssemblyFromFile(_pocoffn, _scriptpath);
				var eval  = CSScript.Evaluator.ReferenceAssembly(refAssName);
				var script = eval.LoadFile<IRptContract>(_pocoffn);
				_scripts[scriptKey] = script;
				return script;
			}
			else return _scripts[scriptKey];
		}

		private object GetRptData()
		{
			object rptdata = null;
			try {
				var rpt = LoadScript();
				addToLogger($"Script loaded", "QRWorker.GetRptData");
				rptdata = rpt.GetRptDataEx(_datajson);
				addToLogger($"data parsed", "QRWorker.GetRptData");
				CSScript.Evaluator.Reset(false);
			}
			catch (Exception ex) {
				addToLogger($"Error getting data from IRptContract: {ex.Message} {ex.StackTrace}", "QRWorker.GetRptData");
				if (ex.Message.Contains("_script.dll")) {
					addToLogger($"Restarting QRWorker...", "QRWorker.GetRptData");
					System.Threading.Thread.Sleep(500);
					lifetime.StopApplication();
				}
				addProgress(new QRProgressReport() { progressAmt = _pAmt, data = _info, result = new QRResult() { ok = false, done = false, msg = $"Error getting data from IRptContract: {ex.Message}" } }, "GetRptData");

			}
			return rptdata;
		}

		public void updateAttach() {
			try	{
				if (!string.IsNullOrEmpty(_datajson))
				{
					var jsondata = JObject.Parse(_datajson);
					JObject attobj = new JObject();

					_attachs.ForEach(a => {
						var fnNoExt = Path.GetFileNameWithoutExtension(a.fn);
						var ext = Path.GetExtension(a.fn).TrimStart(new char[] { '.' });
						var pkey = !string.IsNullOrEmpty(ext) ? $"{fnNoExt}.{ext}" : $"{fnNoExt}";
						var newfn = pkey;
						if (attobj.ContainsKey(newfn))
						{
							int cnt = 1;
							do
							{
								newfn = $"{pkey}({cnt})";
								cnt++;
							} while (attobj.ContainsKey(newfn));
						}
						attobj.Add(newfn, a.ffn);
					});
					if (attobj.Count > 0)
					{
						if (((JObject)jsondata["data"]).ContainsKey("attachs"))
						{
							((JObject)jsondata["data"])["attachs"] = attobj;
						}
						else
						{
							((JObject)jsondata["data"]).Add("attachs", attobj);
						}

					}

					JArray imgarr = new JArray();
					_attachs.Where(qrf => qrf.tags != null && qrf.tags.Contains("images")).ToList().ForEach(qrf =>
					{
						JObject item = new JObject(
							new JProperty("fn", qrf.fn ?? ""),
							new JProperty("ffn", qrf.ffn ?? ""),
							new JProperty("mime", qrf.mime ?? ""),
							new JProperty("bytes", qrf.bytes),
							new JProperty("tags", new JArray(from q in qrf.tags select new JValue(q))),
							new JProperty("id", qrf.id ?? ""));
						imgarr.Add(item);

					});

					if (((JObject)jsondata["data"]).ContainsKey("images"))
					{
						((JObject)jsondata["data"])["images"] = imgarr;
					}
					else
					{
						((JObject)jsondata["data"]).Add("images", imgarr);
					}
					_datajson = jsondata.ToString();
				}
			}
			catch (Exception ex) {
				addToLogger($"Error update attach: {ex.Message}");
			}
		}

		public async Task<object> QRWithPoco(IProgress<QRProgressReport> progress, string fid, string targetffn, FileInfo f, long size)
		{
			var TAG = "QRWithPoco";
			if (_ct.IsCancellationRequested) throw new CancelGenException();
			try{
				addProgress(new QRProgressReport() { progressAmt = _pAmt, data = _info, result = new QRResult() { ok = true, done = false, msg = $"Start build QR using POCO" } }, TAG);
				addProgress(new QRProgressReport() { progressAmt = _pAmt, data = _info, result = new QRResult() { ok = true, done = false, msg = $"DEBUG-start build data" } }, TAG);

				//inject attach & images to data
				updateAttach();

				if (_isDirectPG) {
					//var bodyData = await GetDirectPGData();

				}

				var obj = GetRptData();
				
				addToLogger($"Handling report fn", "QRWorker.QRWithPoco");
				bool hasDisableReportFilenameTS = (_info.meta.expflags).Contains("disableReportFilenameTS");
				var targetfn = (_info.opts.filename ?? "report.pdf").Replace(",", "-");
				if (ReportGen._export.Values.ToList().Exists(s => targetfn.EndsWith(s)))
					targetfn = Path.GetFileNameWithoutExtension(targetfn) ?? targetfn;
				var targetext = ReportGen._export[_info.opts.exportas] ?? ".pdf";
				targetffn = Path.Combine(_resultpath, String.Format("{0}-{1:yyyyMMddhhmmss}{2}", targetfn, DateTime.Now, targetext));
				if(hasDisableReportFilenameTS) targetffn = Path.Combine(_resultpath, String.Format("{0}{1}", targetfn, targetext));

				addToLogger($"Exporting qrdata", "QRWorker.QRWithPoco");
				var qrdataPath = Path.Combine(_resultpath, $"qrdata-{_info.complete}.json");
				addToLogger($"qrdataPath: {qrdataPath}", "QRWorker.QRWithPoco");
				File.WriteAllText(qrdataPath, _datajson ?? "");

				if (!string.IsNullOrEmpty(_bodyffn))
				{
					var bodyF = new FileInfo(_bodyffn);
					if (bodyF.Length == 0) { throw new Exception("Body QR template is empty file"); }
				}

				if (_info.opts.noLetterhead) _useLetterhead = false;

				await GenerateReportPoco(obj, targetffn, targetfn);
			}
			catch (Exception ex) {
				var tmsg = Utils.getExceptionMsgs(ex);
				var errorMsg = $"Error while processing a QR job, msg: {tmsg}";
				//Console.WriteLine($"Error: {errorMsg}, stack: {e.StackTrace}");
				//_progress.Report(new QRProgressReport() { progressAmt = _pAmt, data = _info, result = new QRResult() { ok = false, done = false, msg = errorMsg, stack = GetStack(e) } });
				addProgress(new QRProgressReport() { progressAmt = _pAmt, data = _info, result = new QRResult() { ok = false, done = false, msg = errorMsg } }, TAG, ex);
				CheckOOMError(ex);
			}
			//return new QRResult();
			return new { fid, targetffn, f, size};
		}

        private async Task<SqlDataSource> GetDirectPGData()
        {
            //SqlDataSource retdata = null;

            /* DataTable dataTable = new DataTable();
			DataSet dataSet = new DataSet();

			await using var dataSource = NpgsqlDataSource.Create(_direct.connstring);
			await using (var cmd = dataSource.CreateCommand(_direct.sql))
			{
				NpgsqlDataAdapter da = new NpgsqlDataAdapter(cmd);
				da.Fill(dataSet);
				dataTable = dataSet.Tables[0];


			}  */

            await Task.Yield();
            var blockComments = @"/\*(.*?)\*/";
			_direct.sql = Regex.Replace(_direct.sql, blockComments,
				me => {
					if (me.Value.StartsWith("/*") || me.Value.StartsWith("//"))
						return me.Value.StartsWith("//") ? Environment.NewLine : "";
					// Keep the literal strings
					return me.Value;
				},
				RegexOptions.Singleline);

			var conn = _direct.conn;
			//var pgconnstring = $"XpoProvider=Postgres;Server={conn.host}:{conn.port};User ID={conn.user};Password={conn.pass};Database={conn.db};Encoding=UNICODE";
			//var pgConnParam = new CustomStringConnectionParameters(pgconnstring);
			var pgConnParam = new PostgreSqlConnectionParameters() {
				ServerName = conn.host,
				PortNumber = conn.port,
				UserName = conn.user,
				Password = conn.pass,
				DatabaseName = conn.db
			};
			var sqlDataSource = new SqlDataSource(pgConnParam) { Name = "body" };
			var query = new CustomSqlQuery("body", _direct.sql);
			//var query = new CustomSqlQuery("body", "SELECT * FROM posts ORDER BY cts desc LIMIT 10;");
			sqlDataSource.ValidateCustomSqlQuery += (a, b) => {
				b.Valid = true;
			};
			
			sqlDataSource.Queries.Add(query);
    		sqlDataSource.RebuildResultSchema();


			return sqlDataSource;
        }

        private void CheckOOMError(Exception ex)
		{
			if (ex.GetType().Name.Contains("OutOfMemoryException"))
			{
				if (lifetime != null) {
					addToLogger($"Stopping app for OutOfMemoryException", "CheckOOMError");
					lifetime.StopApplication();
				}
			}
		}
		
		private void CheckOOMWarning()//by memory limit settings
		{
			var memory = Utils.getMemoryUsage();
			var MemoryUsage = (double)memory["pmu"];
			var memoryLimitStr = Configuration["memorylimit"] ?? "0";
			int.TryParse(memoryLimitStr, NumberStyles.Integer, CultureInfo.InvariantCulture, out int memoryLimit);
			Console.WriteLine($"memorylimit: {memoryLimit}, memoryusage: {MemoryUsage}");
			if (MemoryUsage > 0 && memoryLimit > 0 && MemoryUsage > memoryLimit) {
				Console.WriteLine($"Memory limit reached, restarting");
				lifetime.StopApplication();
			}
			else
			{
				Console.WriteLine($"Memory limit not yet reached");
			}

		}

		private void CheckOOMWarning(QRResult res)//by memory limit settings
		{
			var memory = Utils.getMemoryUsage();
			var MemoryUsage = (double)memory["pmu"];
			var memoryLimitStr = Configuration["memorylimit"] ?? "0";
			int.TryParse(memoryLimitStr, NumberStyles.Integer, CultureInfo.InvariantCulture, out int memoryLimit);
			Console.WriteLine($"memorylimit: {memoryLimit}, memoryusage: {MemoryUsage}");
			if (MemoryUsage > 0 && memoryLimit > 0 && MemoryUsage > memoryLimit) {
				Console.WriteLine($"Memory limit reached, restarting");
				//lifetime.StopApplication();
				res.OOMWarning = true;
			}
			else
			{
				Console.WriteLine($"Memory limit not yet reached");
			}

		}

		private async Task GenerateReportEx(Datasource dsource, string targetffn, string targetfn)
		{
			var TAG = "GenerateReportEx";
			//step 10 - generate report
			ReportGen rptgen = new ReportGen();
			rptgen.Dsource = dsource;
			rptgen.Attachs = _attachs ?? new List<QRFile>();
			rptgen.Subrpts = _subrpts ?? new List<QRFile>();
			var docOpts = new QRDocOpts()
			{
				title = _info.opts.title,
				m4ver = $"M4 v{_info.opts.m4ver}",
				qrver = $"QRW v{_qrversion}",
				author = dsource.requester,
				//useCaching = _useCaching
				useCaching = true,
				locale = _info.opts.locale,
				debug = _info.opts.debug
			};
			if (!_useLetterhead)
			{
				try
				{
					//var tracestr = rptgen.GenRpt(targetffn, _bodyffn, docOpts, _info.opts.exportas);
					var tracestr = await rptgen.GenRptEx(targetffn, "", _bodyffn, docOpts, _ct, _info.opts.exportas);
					if (!string.IsNullOrEmpty(tracestr) && !string.IsNullOrWhiteSpace(tracestr)) _errorlog.AppendLine($"ReportGen.GenRpt Trace: {tracestr}");
					addProgress(new QRProgressReport()
					{
						progressAmt = progressIncrement(true),
						data = _info,
						result = new QRResult() { ok = true, done = false, msg = $"Generated report (without letterhead): {targetfn} ({targetffn}), file exists: {File.Exists(targetffn).ToString()}" }
					}, TAG);
#if DEBUG
					await Task.Delay(_delay);
#endif
				}
				catch (Exception e)
				{
					var tmsg = Utils.getExceptionMsgs(e);
					var errorMsg = $"Error when generating report (without letterhead): {targetffn}, msg: {tmsg}";
					addProgress(new QRProgressReport() { progressAmt = progressIncrement(true), data = _info, result = new QRResult() { ok = false, done = false, msg = errorMsg } }, TAG, e);
					CheckOOMError(e);
				}
			}
			else
			{
				try
				{
					var layoutF = new FileInfo(_lttrheadffn);
					if (layoutF.Length == 0) { throw new Exception("Layout QR template is empty file"); }
					//var tracestr = rptgen.GenRptWithLetterhead(targetffn, _lttrheadffn, _bodyffn, _info.opts.title, _info.opts.exportas);
					var tracestr = await rptgen.GenRptEx(targetffn, _lttrheadffn, _bodyffn, docOpts, _ct, _info.opts.exportas);
					if (!string.IsNullOrEmpty(tracestr) && !string.IsNullOrWhiteSpace(tracestr)) _errorlog.AppendLine($"ReportGen.GenRptEx Trace: {tracestr}");
					addProgress(new QRProgressReport()
					{
						progressAmt = progressIncrement(true),
						data = _info,
						result = new QRResult() { ok = true, done = false, msg = $"Generated report (with letterhead): {targetfn}" }
					}, TAG);
#if DEBUG
					await Task.Delay(_delay);
#endif
				}
				catch (Exception e)
				{
					var tmsg = Utils.getExceptionMsgs(e);
					var errorMsg = $"Error when generating report (with letterhead): {targetffn}, msg: {tmsg}";
					addProgress(new QRProgressReport() { progressAmt = progressIncrement(true), data = _info, result = new QRResult() { ok = false, done = false, msg = errorMsg } }, TAG, e);
					CheckOOMError(e);
				}
			}
			rptgen.Dispose();
		}

		private async Task GenerateReportPoco(object rptdata, string targetffn, string targetfn) 
		{
			var TAG = "GenerateReportPoco";
			ReportGen rptgen = new ReportGen();
			
			//ArrayList dsource = new ArrayList();
			//dsource.Add(rptdata);
			//rptgen.alist = dsource;
			rptgen.list = rptdata;

			/*if (_isDirectPG) {
				var sqlDS = await GetDirectPGData();
				rptgen.sqlDS = sqlDS;

				var obDS = new ObjectDataSource();
				obDS.Name = "data";
				obDS.DataSource = rptdata;
				obDS.Fill();
				rptgen.obDS = obDS;
			}*/

			rptgen.Attachs = _attachs ?? new List<QRFile>();
			rptgen.Subrpts = _subrpts ?? new List<QRFile>();
			var docOpts = new QRDocOpts()
			{
				title = _info.opts.title,
				m4ver = $"M4 v{_info.opts.m4ver}",
				qrver = $"QRW v{_qrversion}",
				author = _info.requester,
				//useCaching = _useCaching
				useCaching = true,
				locale = _info.opts.locale,
				debug = _info.opts.debug
			};
			if (_isDirectPG) docOpts.direct = _direct;

			JsonSerializerSettings jsettings = new JsonSerializerSettings() {
				DateTimeZoneHandling = DateTimeZoneHandling.RoundtripKind
			};
			var dataobj = JsonConvert.DeserializeObject<dynamic>(_datajson, jsettings);
			//var test = ((JObject)dataobj).SelectToken("data.meta");
			docOpts.jobj = (JObject)dataobj;

			if (!_useLetterhead)
			{
				try
				{
					//var tracestr = rptgen.GenRpt(targetffn, _bodyffn, docOpts, _info.opts.exportas);
					var tracestr = await rptgen.GenRptPoco(targetffn, "", _bodyffn, docOpts, _ct, _info.opts.exportas);

					if (!string.IsNullOrEmpty(tracestr) && !string.IsNullOrWhiteSpace(tracestr)) _errorlog.AppendLine($"ReportGen.GenRpt Trace: {tracestr}");
					addProgress(new QRProgressReport()
					{
						progressAmt = progressIncrement(true),
						data = _info,
						result = new QRResult() { ok = true, done = false, msg = $"Generated report (without letterhead): {targetfn} ({targetffn}), file exists: {File.Exists(targetffn).ToString()}" }
					}, TAG);
#if DEBUG
					await Task.Delay(_delay);
#endif
				}
				catch (Exception e)
				{
					var tmsg = Utils.getExceptionMsgs(e);
					var errorMsg = $"Error when generating report (without letterhead): {targetffn}, msg: {tmsg}";
					addProgress(new QRProgressReport() { progressAmt = progressIncrement(true), data = _info, result = new QRResult() { ok = false, done = false, msg = errorMsg } }, TAG, e);
					CheckOOMError(e);
				}
			}
			else
			{
				try
				{
					var layoutF = new FileInfo(_lttrheadffn);
					if (layoutF.Length == 0) { throw new Exception("Layout QR template is empty file"); }
					//var tracestr = rptgen.GenRptWithLetterhead(targetffn, _lttrheadffn, _bodyffn, _info.opts.title, _info.opts.exportas);
					var tracestr  = await rptgen.GenRptPoco(targetffn, _lttrheadffn, _bodyffn, docOpts, _ct, _info.opts.exportas);
					if (!string.IsNullOrEmpty(tracestr) && !string.IsNullOrWhiteSpace(tracestr)) _errorlog.AppendLine($"ReportGen.GenRptEx Trace: {tracestr}");
					addProgress(new QRProgressReport()
					{
						progressAmt = progressIncrement(true),
						data = _info,
						result = new QRResult() { ok = true, done = false, msg = $"Generated report (with letterhead): {targetfn}" }
					}, TAG);
#if DEBUG
					await Task.Delay(_delay);
#endif
				}
				catch (Exception e)
				{
					var tmsg = Utils.getExceptionMsgs(e);
					var errorMsg = $"Error when generating report (with letterhead): {targetffn}, msg: {tmsg}";
					addProgress(new QRProgressReport() { progressAmt = progressIncrement(true), data = _info, result = new QRResult() { ok = false, done = false, msg = errorMsg } }, TAG, e);
					CheckOOMError(e);
				}
			}
			rptgen.Dispose();
		}

		public bool isUrl(string s)
		{
			return s.StartsWith("http");
		}

        private string getHash(string ffn)
        {
            using var stream = File.OpenRead(ffn);
            using var sha256 = System.Security.Cryptography.SHA256.Create();
            var hash = sha256.ComputeHash(stream);
            return string.Concat(hash.Select(b => b.ToString("x2")));
        }

        //step 1 - 8
        public async Task PrepareFilesNData()
		{
			var TAG = "PrepareFilesNData";
			//step 1 - download data file
			addToLogger($"Preparing files and data", TAG);
			if (_ct.IsCancellationRequested) throw new CancelGenException($"downloading data file");
			try
			{
				//download data file
				//dataffn = isUrl(_info.data) ? Download(_info.data, true) : SeaweedDownload(_info.data, true);
				//dataffn = await Download(_info.data, true); //10%
				//dataffn = Path.Combine(_targetpath, _info.data.Substring(_info.data.LastIndexOf("/", StringComparison.Ordinal) + 1));
				addToLogger($"Downloading data", TAG);
				_dataffn = Path.Combine(_resultpath, $"_data{DateTimeOffset.Now.ToUnixTimeMilliseconds()}.json");
				
				addProgress(new QRProgressReport() { progressAmt = progressIncrement(true), data = _info, result = new QRResult() { ok = true, done = false, msg = $"Downloading data file: {_info.data} to {_dataffn}." } }, TAG);
				if (_IsTest) File.Copy(_test.dataffn, _dataffn);
				else await Utils.DownloadFileAsync(_info.data, _dataffn, true);
				
				var dataSize = "0.0";
				var kb = 1024;
				var mb = 1024*1024;
				var fi = new FileInfo(_dataffn);
				dataSize = fi.Length.ToString();
				if (fi.Length > kb) dataSize = $"{(fi.Length / kb).ToString()} kb";
				if (fi.Length > mb) dataSize = $"{(fi.Length / mb).ToString()} mb";
				//progress.Report(new QRProgressReport() { progressAmt = progressIncrement(true), data = _info, result = new QRResult() { ok = true, done = false, msg = $"Downloaded data file: {_info.data} to {_dataffn}" } });
				addProgress(new QRProgressReport() { progressAmt = progressIncrement(true), data = _info, result = new QRResult() { ok = true, done = false, msg = $"Downloaded data file: {_info.data} to {_dataffn}. size: {dataSize}" } }, TAG);
#if DEBUG
				await Task.Delay(_delay);
#endif
			}
			catch (Exception e)
			{
				var tmsg = Utils.getExceptionMsgs(e);
				var errorMsg = $"Error when downloading data file: {_info.data}, msg: {tmsg}, stack: ${e.StackTrace}";
				//Console.WriteLine($"Error: {errorMsg}, stack: {e.StackTrace}");
				//_progress.Report(new QRProgressReport() { progressAmt = progressIncrement(true), data = _info, result = new QRResult() { ok = false, done = false, msg = errorMsg, stack = GetStack(e) } });
				addProgress(new QRProgressReport() { progressAmt = progressIncrement(true), data = _info, result = new QRResult() { ok = false, done = false, retry = true, msg = errorMsg } }, TAG, e);
			}

			//step 2 - download body qr file
			if (_ct.IsCancellationRequested) throw new CancelGenException("download body qr file");
			try
			{
				//download body file
				
				//bodyffn = isUrl(_info.body) ? Download(_info.body) : SeaweedDownload(_info.body);
				//bodyffn = await Download(_info.body);//10%
				addToLogger($"Downloading body repx", TAG);
				//var bodyfn = _info.body.Substring(_info.body.LastIndexOf("/", StringComparison.Ordinal) + 1);
				var bodyfn = _info.bodyfn;
				var bodyfnNoExt = Path.GetFileNameWithoutExtension(bodyfn) ?? bodyfn;
				var bodyExt = Path.GetExtension(bodyfn) ?? "";
				
				/* // if (bodyExt == ".snx" || _info.bodyfn.IndexOf(".snx") > -1) _isSnap = true;
				_bodyffn = Path.Combine(_targetpath, bodyfn);
				await Utils.DownloadFileAsync(_info.body, _bodyffn);
				var newbodyfn = $"{bodyfnNoExt}-{_info.hash}{bodyExt}";
				var newbodyffn = Path.Combine(_resultpath, newbodyfn);
				await Task.Run(() => File.Copy(_bodyffn, newbodyffn));
				//File.Copy(bodyffn, newbodyffn);
				//await CopyFileAsync(bodyffn, newbodyffn);
				_bodyffn = newbodyffn; */
				
				//alt dl - no cache
				_bodyffn = Path.Combine(_resultpath, bodyfn);
				try { if (File.Exists(_bodyffn)) File.Delete(_bodyffn); }
				catch (System.Exception exdel) { System.Console.WriteLine($"error deleting repx body: {exdel.Message}"); }

				if (_IsTest) File.Copy(_test.bodyffn, _bodyffn);
				else await Utils.DownloadFileAsync(_info.body, _bodyffn);

				//_progress.Report(new QRProgressReport() { progressAmt = progressIncrement(true), data = _info, result = new QRResult() { ok = true, done = false, msg = $"Downloaded body QR file: {_info.body} to {_bodyffn}" } });
				addProgress(new QRProgressReport() { progressAmt = progressIncrement(true), data = _info, result = new QRResult() { ok = true, done = false, msg = $"Downloaded body QR file: {_info.body} to {_bodyffn}" } }, TAG);
#if DEBUG
				await Task.Delay(_delay);
#endif
			}
			catch (Exception e)
			{
				var tmsg = Utils.getExceptionMsgs(e);
				var errorMsg = $"Error when downloading body QR file: {_info.body}, msg: {tmsg}, stack: ${e.StackTrace}";
				//Console.WriteLine($"Error: {errorMsg}, stack: {e.StackTrace}");
				//_progress.Report(new QRProgressReport() { progressAmt = progressIncrement(true), data = _info, result = new QRResult() { ok = false, done = false, msg = errorMsg, stack = GetStack(e) } });
				addProgress(new QRProgressReport() { progressAmt = progressIncrement(true), data = _info, result = new QRResult() { ok = false, done = false, retry = true, msg = errorMsg } }, TAG, e);
			}

			//step 3 - download schema file
			if (_ct.IsCancellationRequested) throw new CancelGenException("download schema file if any");
			if (!string.IsNullOrEmpty(_info.schema))
			{
				try
				{
					addToLogger($"Downloading schema file", TAG);
					//var schemafn = "schema.xml";
					string schemafn = _info.schemafn;
					//_schemaffn = Path.Combine(_targetpath, schemafn);
					_schemaffn = Path.Combine(_resultpath, schemafn);
					await Utils.DownloadFileAsync(_info.schema, _schemaffn);
					addProgress(new QRProgressReport() { progressAmt = progressIncrement(true), data = _info, result = new QRResult() { ok = true, done = false, msg = $"Downloaded Schema file: {_info.schema} to {_schemaffn}" } }, TAG);
#if DEBUG
					await Task.Delay(_delay);
#endif
				}
				catch (Exception e)
				{
					var tmsg = Utils.getExceptionMsgs(e);
					var errorMsg = $"Error when downloading schema file: {_info.schema}, msg: {tmsg}, stack: ${e.StackTrace}";
					addProgress(new QRProgressReport() { progressAmt = progressIncrement(true), data = _info, result = new QRResult() { ok = false, done = false, msg = errorMsg } }, TAG, e);
				}
			}
			else {
				addProgress(new QRProgressReport() { progressAmt = progressIncrement(true), data = _info, result = new QRResult() { ok = true, done = false, msg = $"Skipping downloading schema file" } }, TAG);
			}

			//step 4 - get any embedded schema from body repx, incudes POCO
			if (_ct.IsCancellationRequested) throw new CancelGenException("parsing embedded schema");
			try
			{
				addToLogger($"Parsing embedded schema", TAG);
				string bodyCntnt = await Utils.ReadTextAsync(_bodyffn);
				string progressMsg = "Skip splitting body repx to parts of body & schema";
				Tuple<string, string, string, bool> bodyNschema = Utils.GetEmbeddedSchema(bodyCntnt);
				if (bodyNschema != null)
				{
					if (bodyNschema.Item4) {
						string pocofn = $"script.cs";
						_pocoffn = Path.Combine(_resultpath, pocofn);

						_info.pocofn = pocofn;
						_info.isUsePoco = true;

#if NETCORE
						await File.WriteAllTextAsync(_pocoffn, bodyNschema.Item2, Encoding.UTF8);
						await File.WriteAllTextAsync(_bodyffn, bodyNschema.Item1, Encoding.UTF8);
#else
						File.WriteAllText(_pocoffn, bodyNschema.Item2, Encoding.UTF8);
						File.WriteAllText(_bodyffn, bodyNschema.Item1, Encoding.UTF8);
#endif
						progressMsg = $"Split body & poco file: {_pocoffn}";
					}
					else {
						if (!string.IsNullOrEmpty(bodyNschema.Item2) && string.IsNullOrEmpty(bodyNschema.Item3))
						{
							string schemafn = _info.schemafn ?? "schema.xml";
							_schemaffn = Path.Combine(_resultpath, schemafn);
							_orischemaffn = Path.Combine(_resultpath, "orischema.xml");
							//await Utils.WriteTextAsync(_schemaffn, bodyNschema.Item2);
#if NETCORE
							await File.WriteAllTextAsync(_schemaffn, bodyNschema.Item2, Encoding.UTF8);
							await File.WriteAllTextAsync(_bodyffn, bodyNschema.Item1, Encoding.UTF8);
#else
							File.WriteAllText(_schemaffn, bodyNschema.Item2, Encoding.UTF8);
							File.WriteAllText(_bodyffn, bodyNschema.Item1, Encoding.UTF8);
#endif

							//resave body without schema
							//await Utils.WriteTextAsync(_bodyffn, bodyNschema.Item1);
							progressMsg = $"Split body & schema file: {_schemaffn}";
						}
						else progressMsg = $"Splitting body & schema failed: schema part missing or have error: {(!string.IsNullOrEmpty(bodyNschema.Item3) ? bodyNschema.Item3 : "")}";

					}
				}

				addProgress(new QRProgressReport() { progressAmt = progressIncrement(true), data = _info, result = new QRResult() { ok = true, done = false, msg = progressMsg }}, TAG);

			}
			catch (Exception e)
			{
				var tmsg = Utils.getExceptionMsgs(e);
				var errorMsg = $"Error when processing embedded schema file: {_info.body}, msg: {tmsg}, stack: ${e.StackTrace}";
				//Console.WriteLine($"Error: {errorMsg}, stack: {e.StackTrace}");
				//_progress.Report(new QRProgressReport() { progressAmt = progressIncrement(true), data = _info, result = new QRResult() { ok = false, done = false, msg = errorMsg, stack = GetStack(e) } });
				addProgress(new QRProgressReport() { progressAmt = progressIncrement(true), data = _info, result = new QRResult() { ok = false, done = false, msg = errorMsg } }, TAG, e);
			}

			//step 5 - download letterhead qr file
			if (_ct.IsCancellationRequested) throw new CancelGenException("download letterhead qr file");
			try
			{
				addToLogger($"Downloading letterhead repx", TAG);
				//download letterhead file
				if (!string.IsNullOrEmpty(_info.letterhead))
				{
					_useLetterhead = true;
					//layoutffn = isUrl(_info.letterhead) ? Download(_info.letterhead) : SeaweedDownload(_info.letterhead);
					//layoutffn = await Download(_info.letterhead);//10%
					//var lttrheadfn = _info.letterhead.Substring(_info.letterhead.LastIndexOf("/", StringComparison.Ordinal) + 1);
					var lttrheadfn = _info.letterheadfn;
					var lttrheadfnNoExt = Path.GetFileNameWithoutExtension(lttrheadfn) ?? lttrheadfn;
					var layoutExt = Path.GetExtension(lttrheadfn) ?? "";
					
					/* _lttrheadffn = Path.Combine(_targetpath, lttrheadfn);
					await Utils.DownloadFileAsync(_info.letterhead, _lttrheadffn);
					var newlttrheadfn = $"{lttrheadfnNoExt}-{_info.hash}{layoutExt}";
					var newlttrheadffn = Path.Combine(_resultpath, newlttrheadfn);
					await Task.Run(() => File.Copy(_lttrheadffn, newlttrheadffn));
					//File.Copy(layoutffn, newlttrheadffn);
					//await CopyFileAsync(layoutffn, newlttrheadffn);
					_lttrheadffn = newlttrheadffn; */
					
					_lttrheadffn = Path.Combine(_resultpath, lttrheadfn);
					try { if (File.Exists(_lttrheadffn)) File.Delete(_lttrheadffn); }
					catch (System.Exception exdel) { System.Console.WriteLine($"error deleting repx letterhead: {exdel.Message}"); }
					
					if (_IsTest) File.Copy(_test.letterheadffn, _lttrheadffn);
					else await Utils.DownloadFileAsync(_info.letterhead, _lttrheadffn);

					
					//_progress.Report(new QRProgressReport() { progressAmt = progressIncrement(true), data = _info, result = new QRResult() { ok = true, done = false, msg = $"Downloaded letterhead QR file: {_info.letterhead} to {_lttrheadffn}" } });
					addProgress(new QRProgressReport() { progressAmt = progressIncrement(true), data = _info, result = new QRResult() { ok = true, done = false, msg = $"Downloaded letterhead QR file: {_info.letterhead} to {_lttrheadffn}" } }, TAG);
#if DEBUG
					await Task.Delay(_delay);
#endif
				}
				else
				{
					//_progress.Report(new QRProgressReport() { progressAmt = progressIncrement(true), data = _info, result = new QRResult() { ok = true, done = false, msg = "Skipping downloading letterhead QR file" } });
					addProgress(new QRProgressReport() { progressAmt = progressIncrement(true), data = _info, result = new QRResult() { ok = true, done = false, msg = "Skipping downloading letterhead QR file" } }, TAG);
				}
			}
			catch (Exception e)
			{
				var tmsg = Utils.getExceptionMsgs(e);
				var errorMsg = $"Error when downloading letterhead QR file: {_info.letterhead}, msg: {tmsg}, stack: ${e.StackTrace}";
				//Console.WriteLine($"Error: {errorMsg}, stack: {e.StackTrace}");
				//_progress.Report(new QRProgressReport() { progressAmt = progressIncrement(true), data = _info, result = new QRResult() { ok = false, done = false, msg = errorMsg, stack = GetStack(e) } });
				addProgress(new QRProgressReport() { progressAmt = progressIncrement(true), data = _info, result = new QRResult() { ok = false, done = false, msg = errorMsg } }, TAG, e);
				_useLetterhead = false;
			}

			//step 5.5 - get letterhead embedded schema
			if (_ct.IsCancellationRequested) throw new CancelGenException("parsing letterhead embedded schema");
			try
			{
				if (!string.IsNullOrEmpty(_lttrheadffn)) {
					addToLogger($"Parsing embedded schema", TAG);
					string lttrheadCntnt = await Utils.ReadTextAsync(_lttrheadffn);
					string progressMsg = "Skip splitting letterhead repx to parts of letterhead & schema";
					Tuple<string, string, string, bool> lttrheadNschema = Utils.GetEmbeddedSchema(lttrheadCntnt);
					if (lttrheadNschema != null)
					{
						if (!string.IsNullOrEmpty(lttrheadNschema.Item2) && string.IsNullOrEmpty(lttrheadNschema.Item3))
						{
							string schemafn = "letterhead_schema.xml";
							_lttrhead_schemaffn = Path.Combine(_resultpath, schemafn);
							//await Utils.WriteTextAsync(_schemaffn, lttrheadNschema.Item2);
#if NETCORE
							await File.WriteAllTextAsync(_lttrhead_schemaffn, lttrheadNschema.Item2, Encoding.UTF8);
#else
							File.WriteAllText(_lttrhead_schemaffn, lttrheadNschema.Item2, Encoding.UTF8);
#endif

#if NETCORE
							await File.WriteAllTextAsync(_lttrheadffn, lttrheadNschema.Item1, Encoding.UTF8);
#else
							File.WriteAllText(_lttrheadffn, lttrheadNschema.Item1, Encoding.UTF8);
#endif
							addToLogger($"Split letterhead & schema file: {_lttrhead_schemaffn}", TAG);

							var hasBodySchema = !string.IsNullOrEmpty(_schemaffn) && File.Exists(_schemaffn);
							var hasLttrSchema = !string.IsNullOrEmpty(_lttrhead_schemaffn) && File.Exists(_lttrhead_schemaffn);
							var hasDisableQRWSchemaMerge = _info.meta.expflags != null && _info.meta.expflags.Contains("disableQRWSchemaMerge");
							if (hasBodySchema && hasLttrSchema && !hasDisableQRWSchemaMerge) {
								File.Copy(_schemaffn, _orischemaffn, true);//backup original body repx schema
								
								string rootPath = ".//JSNode[Name[text()='root']]/Nodes/JSNode[Name[text()='data']]";
								
								//load body repx schema
								XmlDocument bodySchemaDoc = new XmlDocument();
								bodySchemaDoc.Load(_schemaffn);
								//select nodes to import
								XmlNode bodynode = bodySchemaDoc.SelectSingleNode($"{rootPath}/Nodes/JSNode[Name[text()='body']]");
								XmlNode langnode = bodySchemaDoc.SelectSingleNode($"{rootPath}/Nodes/JSNode[Name[text()='lang']]");
								XmlNode metanode = bodySchemaDoc.SelectSingleNode($"{rootPath}/Nodes/JSNode[Name[text()='meta']]");
								XmlNode approvernode = bodySchemaDoc.SelectSingleNode($"{rootPath}/Nodes/JSNode[Name[text()='approver']]");
								XmlNode settingsnode = bodySchemaDoc.SelectSingleNode($"{rootPath}/Nodes/JSNode[Name[text()='_settings']]");

								//load letterhead repx schema
								XmlDocument lttrheadSchemaDoc = new XmlDocument();
								lttrheadSchemaDoc.Load(_lttrhead_schemaffn);
								
								XmlNode lttrheadBodyNode = lttrheadSchemaDoc.SelectSingleNode($"{rootPath}/Nodes/JSNode[Name[text()='body']]");
								XmlNode lttrheadLangNode = lttrheadSchemaDoc.SelectSingleNode($"{rootPath}/Nodes/JSNode[Name[text()='lang']]");
								XmlNode lttrheadMetaNode = lttrheadSchemaDoc.SelectSingleNode($"{rootPath}/Nodes/JSNode[Name[text()='meta']]");
								XmlNode lttrheadApproverNode = lttrheadSchemaDoc.SelectSingleNode($"{rootPath}/Nodes/JSNode[Name[text()='approver']]");
								XmlNode lttrheadSettingNode = lttrheadSchemaDoc.SelectSingleNode($"{rootPath}/Nodes/JSNode[Name[text()='_settings']]");

								if (lttrheadLangNode != null && langnode != null) Utils.mergeNode(lttrheadLangNode, langnode);
								if (lttrheadMetaNode != null && metanode != null) Utils.mergeNode(lttrheadMetaNode, metanode);
								if (lttrheadSettingNode != null && settingsnode != null) Utils.mergeNode(lttrheadSettingNode, settingsnode);
								if (lttrheadApproverNode != null && approvernode != null) Utils.mergeNode(lttrheadApproverNode, approvernode);

								//remove nodes from letterhead schema
								if (lttrheadBodyNode != null) lttrheadBodyNode.ParentNode.RemoveChild(lttrheadBodyNode);
								if (lttrheadLangNode != null) lttrheadLangNode.ParentNode.RemoveChild(lttrheadLangNode);
								if (lttrheadMetaNode != null) lttrheadMetaNode.ParentNode.RemoveChild(lttrheadMetaNode);
								if (lttrheadSettingNode != null) lttrheadSettingNode.ParentNode.RemoveChild(lttrheadSettingNode);
								if (lttrheadApproverNode != null) lttrheadApproverNode.ParentNode.RemoveChild(lttrheadApproverNode);
								
								var lttrheadNodes = lttrheadSchemaDoc.SelectNodes($"{rootPath}/Nodes/JSNode[Name[text()='body' or text()='requester' or text()='org' or text()='meta']]");
								//import nodes into letterhead schema
								if (bodynode != null) {
									XmlNode importedBody = lttrheadNodes[0].ParentNode.OwnerDocument.ImportNode(bodynode, true);
									if (importedBody != null) lttrheadNodes[0].ParentNode.AppendChild(importedBody);
								}
								if (langnode != null) {
									XmlNode importedLang = lttrheadNodes[0].ParentNode.OwnerDocument.ImportNode(langnode, true);
									if (importedLang != null) lttrheadNodes[0].ParentNode.AppendChild(importedLang);
								}
								if (metanode != null) {
									XmlNode importedMeta = lttrheadNodes[0].ParentNode.OwnerDocument.ImportNode(metanode, true);
									if (importedMeta != null) lttrheadNodes[0].ParentNode.AppendChild(importedMeta);
								}
								if (settingsnode != null) {
									XmlNode importedSetting = lttrheadNodes[0].ParentNode.OwnerDocument.ImportNode(settingsnode, true);
									if (settingsnode != null) lttrheadNodes[0].ParentNode.AppendChild(importedSetting);
								}
								if (approvernode != null) {
									XmlNode importedApprover = lttrheadNodes[0].ParentNode.OwnerDocument.ImportNode(approvernode, true);
									if (approvernode != null) lttrheadNodes[0].ParentNode.AppendChild(importedApprover);
								}

								addToLogger($"Merged body schema & letterhead schema", TAG);
								//string newSchemaTxt = Utils.PrettyXml($"<?xml version=\"1.0\" encoding=\"utf-8\"?>\n{lttrheadSchemaDoc.OuterXml}");
								string newSchemaTxt = $"<?xml version=\"1.0\" encoding=\"utf-8\"?>\n{Utils.PrettyXml(lttrheadSchemaDoc.OuterXml)}";
#if NETCORE
								await File.WriteAllTextAsync(_schemaffn, newSchemaTxt, Encoding.UTF8);
#else
								File.WriteAllText(_schemaffn, newSchemaTxt, Encoding.UTF8);
#endif
								addToLogger($"Saved merged schema to ${_schemaffn}", TAG);

							}


						}
						else progressMsg = $"Splitting letterhead & schema failed: schema part missing or have error: {(!string.IsNullOrEmpty(lttrheadNschema.Item3) ? lttrheadNschema.Item3 : "")}";
					}

					addProgress(new QRProgressReport() { progressAmt = progressIncrement(false), data = _info, result = new QRResult() { ok = true, done = false, msg = progressMsg }}, TAG);
				}


			}
			catch (Exception e)
			{
				var tmsg = Utils.getExceptionMsgs(e);
				var errorMsg = $"parsing letterhead embedded schema: {_info.letterhead}, msg: {tmsg}, stack: ${e.StackTrace}";
				//Console.WriteLine($"Error: {errorMsg}, stack: {e.StackTrace}");
				//_progress.Report(new QRProgressReport() { progressAmt = progressIncrement(true), data = _info, result = new QRResult() { ok = false, done = false, msg = errorMsg, stack = GetStack(e) } });
				addProgress(new QRProgressReport() { progressAmt = progressIncrement(false), data = _info, result = new QRResult() { ok = false, done = false, msg = errorMsg } }, TAG, e);
			}

			//step 6 - download subrpts
			if (_ct.IsCancellationRequested) throw new CancelGenException("download subrpts if any");
			if (_info.subrpts != null && _info.subrpts.Count > 0)
			{
				addToLogger($"Downloading subreports", TAG);
				foreach (QRFile sr in _info.subrpts)
				{
					try
					{
						var subrptffn = Path.Combine(_subrptpath, sr.fn.ToLower());
						await Utils.DownloadFileAsync(sr.url, subrptffn);
						sr.ffn = subrptffn;
						if (_subrpts == null) _subrpts = new List<QRFile>();
						_subrpts.Add(sr);
						addProgress(new QRProgressReport() { progressAmt = progressIncrement(false), data = _info, result = new QRResult() { ok = true, done = false, msg = $"Downloaded subreport file: {sr.fn} from {sr.url} to {sr.ffn}" } }, TAG);
					}
					catch (Exception e)
					{
						var tmsg = Utils.getExceptionMsgs(e);
						var errorMsg = $"Error when downloading subreport file: {sr.fn} from {sr.url}, msg: {tmsg}, stack: ${e.StackTrace}";
						addProgress(new QRProgressReport() { progressAmt = progressIncrement(false), data = _info, result = new QRResult() { ok = false, done = false, msg = errorMsg } }, TAG, e);
					}
				}
				addProgress(new QRProgressReport() { progressAmt = progressIncrement(true), data = _info, result = new QRResult() { ok = true, done = false, msg = "Finished downloading subreports" } }, TAG);
			}

			//step 6.5 - download direct file
			if (_ct.IsCancellationRequested) throw new CancelGenException("download directPG if any");
			if (!string.IsNullOrEmpty(_info.direct)) {
				addToLogger($"Downloading directPG file", TAG);
				try
				{
					var _directpgffn = Path.Combine(_resultpath, $"directpg_{DateTimeOffset.UtcNow.ToUnixTimeSeconds()}.json");
					await Utils.DownloadFileAsync(_info.direct, _directpgffn);

					var _directjson = "";
					if (File.Exists(_directpgffn))
					{
						_directjson = await Utils.ReadTextAsync(_directpgffn);
						_direct = JsonConvert.DeserializeObject<QRDirect>(_directjson);
					}

					addProgress(new QRProgressReport() { progressAmt = progressIncrement(false), data = _info, result = new QRResult() { ok = true, done = false, msg = $"Downloaded directPG file: {_info.direct} to {_directpgffn}" } }, TAG);
#if DEBUG
					await Task.Delay(_delay);
#endif
				}
				catch (Exception e)
				{
					var tmsg = Utils.getExceptionMsgs(e);
					var errorMsg = $"Error when downloading letterhead QR file: {_info.letterhead}, msg: {tmsg}, stack: ${e.StackTrace}";
					//Console.WriteLine($"Error: {errorMsg}, stack: {e.StackTrace}");
					//_progress.Report(new QRProgressReport() { progressAmt = progressIncrement(true), data = _info, result = new QRResult() { ok = false, done = false, msg = errorMsg, stack = GetStack(e) } });
					addProgress(new QRProgressReport() { progressAmt = progressIncrement(true), data = _info, result = new QRResult() { ok = false, done = false, msg = errorMsg } }, TAG, e);
					_useLetterhead = false;
				}
			}

			//step 7 - read data file
			if (_ct.IsCancellationRequested) throw new CancelGenException("read data file");
			try
			{
				addToLogger($"Parsing data file", TAG);
				if (File.Exists(_dataffn))
				{
					//datajson = File.ReadAllText(dataffn);
					_datajson = await Utils.ReadTextAsync(_dataffn);
				}
				else throw new Exception("File not found");

				//_progress.Report(new QRProgressReport() { progressAmt = progressIncrement(true), data = _info, result = new QRResult() { ok = true, done = false, msg = "Read data file to memory" } });
				addProgress(new QRProgressReport() { progressAmt = progressIncrement(true), data = _info, result = new QRResult() { ok = true, done = false, msg = "Read data file to memory" } }, TAG);
				//await Task.Run(() => File.Delete(dataffn));
				//File.Delete(dataffn);
#if DEBUG
				await Task.Delay(_delay);
#endif
			}
			catch (Exception e)
			{
				var tmsg = Utils.getExceptionMsgs(e);
				var errorMsg = $"Error when reading data file: {_dataffn}, msg: {tmsg}, stack: ${e.StackTrace}";
				//Console.WriteLine($"Error: {errorMsg}, stack: {e.StackTrace}");
				//_progress.Report(new QRProgressReport() { progressAmt = progressIncrement(true), data = _info, result = new QRResult() { ok = false, done = false, msg = errorMsg, stack = GetStack(e) } });
				addProgress(new QRProgressReport() { progressAmt = progressIncrement(true), data = _info, result = new QRResult() { ok = false, done = false, msg = errorMsg } }, TAG, e);
			}

			//step 7a - replace any occurences of _info.basedirStr
			if (_ct.IsCancellationRequested) throw new CancelGenException("read data file");
			try
			{
				addToLogger($"replace any occurences of _info.basedirStr: {_info.basedirStr}", TAG);
				if (!string.IsNullOrEmpty(_info.basedirStr) && _datajson.Contains(_info.basedirStr))
				{
					//datajson = File.ReadAllText(dataffn);
					_datajson = _datajson.Replace(_info.basedirStr, _attachpath);
					addProgress(new QRProgressReport() { progressAmt = progressIncrement(false), data = _info, result = new QRResult() { ok = true, done = false, msg = $"replaced any occurences of _info.basedirStr: {_info.basedirStr}" } }, TAG);
				}
				else addToLogger($"No _info.basedirStr or no occurences found", TAG);


#if DEBUG
				await Task.Delay(_delay);
#endif
			}
			catch (Exception e)
			{
				var tmsg = Utils.getExceptionMsgs(e);
				var errorMsg = $"Error when replace any occurences of _info.basedirStr: {_info.basedirStr}, msg: {tmsg}, stack: ${e.StackTrace}";
				//Console.WriteLine($"Error: {errorMsg}, stack: {e.StackTrace}");
				//_progress.Report(new QRProgressReport() { progressAmt = progressIncrement(true), data = _info, result = new QRResult() { ok = false, done = false, msg = errorMsg, stack = GetStack(e) } });
				addProgress(new QRProgressReport() { progressAmt = progressIncrement(false), data = _info, result = new QRResult() { ok = false, done = false, msg = errorMsg } }, TAG, e);
			}

			//step 8 - download attachments file
			if (_ct.IsCancellationRequested) throw new CancelGenException("download attachments files");

			var listToDL = new List<Tuple<string, string>>();
			var addedfns = new List<string>();
			foreach (QRFile ff in _info.attachs) {
				ff.ffn = Path.Combine(_attachpath, ff.fn);
				if (addedfns.Contains(ff.fn)) {
					addProgress(new QRProgressReport() { progressAmt = progressIncrement(false), data = _info, result = new QRResult() { ok = true, done = false, msg = $"Skipping Downloading Attachment file (Duplicate filename): {ff.fn}({ff.id}) from {ff.url} to {ff.ffn}" } }, TAG);
					continue;
				}
				_attachs.Add(ff);
				listToDL.Add(new Tuple<string, string>(ff.url, ff.ffn));
				addedfns.Add(ff.fn);
			}
			Action<QRFileDLResult> onDL;
			onDL = delegate(QRFileDLResult s) {
				Console.WriteLine($"{s.ok}");
				if (s.ok) {
					addProgress(new QRProgressReport() { progressAmt = progressIncrement(false), data = _info, result = new QRResult() { ok = true, done = false, msg = $"Downloaded Attachment file: {s.fn} from {s.url} to {s.ffn}" } }, TAG);
				}
				else {
					var tmsg = Utils.getExceptionMsgs(s.ex);
					var errorMsg = $"Error when downloading attachment file: {s.fn} from {s.url} to {s.ffn}, msg: {tmsg}";
					addProgress(new QRProgressReport() { progressAmt = progressIncrement(false), data = _info, result = new QRResult() { ok = false, done = false, msg = errorMsg } }, TAG, s.ex);
				}
			};
			if (_IsTest) {
				foreach (QRFile ff in _info.attachs)
				{
					var testatt = _test.attaches.FirstOrDefault(qrfile => qrfile.fn == ff.fn);
					if (testatt != null) File.Copy(testatt.ffn, ff.ffn);
				}
			}
			else {
				var results = await DownloadAttachInBatch(listToDL, onDL);
			}

			/* foreach (QRFile ff in _info.attachs)
			{
				try
				{
					addToLogger($"Downloading attachments", TAG);
					//var attachffn = Path.Combine(_attachpath, ff.fn.ToLower());
					var attachffn = Path.Combine(_attachpath, ff.fn);
					await Utils.DownloadFileAsync(ff.url, attachffn);
					//attachs.Add(new Tuple<string, string>(ff.fn, attachffn));
					ff.ffn = attachffn;
					_attachs.Add(ff);
					addProgress(new QRProgressReport() { progressAmt = progressIncrement(false), data = _info, result = new QRResult() { ok = true, done = false, msg = $"Downloaded Attachment file: {ff.fn} from {ff.url} to {ff.ffn}" } }, TAG);
				}
				catch (Exception e)
				{

					var tmsg = Utils.getExceptionMsgs(e);
					var errorMsg = $"Error when downloading attachment file: {ff.fn} from {ff.url} , msg: {tmsg}";
					//Console.WriteLine($"Error: {errorMsg}, stack: {e.StackTrace}");
					//_progress.Report(new QRProgressReport() { progressAmt = progressIncrement(false), data = _info, result = new QRResult() { ok = false, done = false, msg = errorMsg, stack = GetStack(e) } });
					addProgress(new QRProgressReport() { progressAmt = progressIncrement(false), data = _info, result = new QRResult() { ok = false, done = false, msg = errorMsg } }, TAG, e);
				}
			} */
			//_progress.Report(new QRProgressReport() { progressAmt = progressIncrement(true), data = _info, result = new QRResult() { ok = true, done = false, msg = "Finished downloading attachments" } });
			addProgress(new QRProgressReport() { progressAmt = progressIncrement(true), data = _info, result = new QRResult() { ok = true, done = false, msg = "Finished downloading attachments" } }, TAG);

			//extra step: PG data
			if (_info.pg != null) {
				
			}
		}

		public static async Task<List<QRFileDLResult>> DownloadAttachInBatch(IEnumerable<Tuple<string, string>> listToDL, Action<QRFileDLResult> onDL)
		{
			var results = new List<QRFileDLResult>();
			var batchSize = 100;
        	int numberOfBatches = (int)Math.Ceiling((double)listToDL.Count() / batchSize);

			for (int i = 0; i < numberOfBatches; i++)
			{
				var currentBatch = listToDL.Skip(i * batchSize).Take(batchSize);
				var tasks = currentBatch.Select(ll => Utils.DownloadFileAsyncEx(ll.Item1, ll.Item2, onDL, false));
				results.AddRange(await Task.WhenAll(tasks));
			}
			return results;
		}

		/* public async Task PrepareClientFilesNData()
		{
			var TAG = "PrepareFilesNData";
		} */
		private string GetStack(Exception e)
		{
#if DEBUG
			//return Convert.ToBase64String(Encoding.UTF8.GetBytes(e.StackTrace));
			return "";
#else
			//return e.StackTrace.Substring(0,490);
			return "";
#endif
		}
		//private string getExceptionMsgs(Exception e)
		//{
		//	Exception ex = e;
		//	string tmsg = e.Message;
		//	int depth = 0;
		//	do
		//	{
		//		ex = ex.InnerException;
		//		tmsg = ex != null ? $"{tmsg} => {ex.Message }" : tmsg;
		//		depth++;
		//	} while (ex != null && depth < 5);
		//	return tmsg;
		//}

		private void Client_UploadFileCompleted(object sender, UploadFileCompletedEventArgs e)
		{
			throw new NotImplementedException();
		}

		private string GetWebExceptionMsg(WebException e)
		{
			var retval = "";
			switch (e.Status)
			{
				case WebExceptionStatus.ConnectFailure:
					retval = $"{e.Message}=>Connection failure";
					break;
				case WebExceptionStatus.Timeout:
					retval = $"{e.Message}=>Connection timeout";
					break;
				case WebExceptionStatus.NameResolutionFailure:
					retval = $"{e.Message}=>Failure to resolve url";
					break;
				case WebExceptionStatus.ProtocolError:
					if (((HttpWebResponse)e.Response).StatusCode == HttpStatusCode.NotFound)
						retval = $"{e.Message}=>File not found";//404
					else if (((HttpWebResponse)e.Response).StatusCode == HttpStatusCode.BadRequest)
						retval = $"{e.Message}=>Bad request";//400
					else if (((HttpWebResponse)e.Response).StatusCode == HttpStatusCode.Forbidden)
						retval = $"{e.Message}=Forbidden";//403
					else if (((HttpWebResponse)e.Response).StatusCode == HttpStatusCode.InternalServerError)
						retval = $"{e.Message}=InternalServerError";//500
					else if (((HttpWebResponse)e.Response).StatusCode == HttpStatusCode.Unauthorized)
						retval = $"{e.Message}=Unauthorized";//401
					break;
				default:
					retval = $"{e.Message}";
					break;

			}

			return retval;
		}

		public static string AssemblyDirectory
		{
			get
			{
				string codeBase = Assembly.GetExecutingAssembly().Location;
                UriBuilder uri = new UriBuilder(codeBase);
				string path = Uri.UnescapeDataString(uri.Path);
				return Path.GetDirectoryName(path);
			}
		}

		private string RunScript(string path)
		{
			string output = "";
			string errors = "";

			try
			{
				//var vprop = Process.Start("powershell.exe Set-ExecutionPolicy -Scope Process -ExecutionPolicy Unrestricted");

				var scriptpath = Path.Combine(AssemblyDirectory, "Add-Font.ps1");
				//scriptpath += $" -path \"{path}\"";
				ProcessStartInfo startInfo = new ProcessStartInfo();
				startInfo.FileName = @"powershell.exe";
				//startInfo.Arguments = $@"& '{scriptpath}'";
				startInfo.Arguments = $" -FILE \"{scriptpath}\" -path \"{path}\" -ExecutionPolicy Unrestricted";
				startInfo.RedirectStandardOutput = true;
				startInfo.RedirectStandardError = true;
				startInfo.UseShellExecute = false;
				startInfo.CreateNoWindow = true;
				Process process = new Process();
				process.StartInfo = startInfo;
				process.Start();

				//var process = Process.Start(scriptpath);
				output = process.StandardOutput.ReadToEnd();

				errors = process.StandardError.ReadToEnd();
			}
			catch (Exception e)
			{
				Console.WriteLine(e.Message);
				Console.WriteLine(e.StackTrace);
			}

			return !string.IsNullOrEmpty(errors) ? errors : output;
		}

		private string InstallFont(string targetPath)
		{
			string retval = "";
			string output = "";
			string errors = "";

			try
			{
				var fontregExe = "FontReg.exe";
				var fontreg = Path.Combine(AssemblyDirectory, fontregExe);
				var fontregTarget = Path.Combine(targetPath, fontregExe);

				if (!File.Exists(fontregTarget))
				{
					File.Copy(fontreg, fontregTarget);
				}

				ProcessStartInfo startInfo = new ProcessStartInfo();
				startInfo.FileName = $"{fontregTarget}";
				//startInfo.Arguments = $@"& '{scriptpath}'";
				startInfo.Arguments = @"/copy";
				startInfo.WorkingDirectory = targetPath;
				startInfo.RedirectStandardOutput = true;
				startInfo.RedirectStandardError = true;
				startInfo.UseShellExecute = false;
				startInfo.CreateNoWindow = true;
				Process process = new Process();
				process.StartInfo = startInfo;
				process.Start();

				output = process.StandardOutput.ReadToEnd();

				errors = process.StandardError.ReadToEnd();
				process.WaitForExit();

				if (File.Exists(fontregTarget))
				{
					File.Delete(fontregTarget);
				}

			}
			catch (Exception e)
			{
				Console.WriteLine(e.Message);
				Console.WriteLine(e.StackTrace);
				retval = $"{e.Message} - {e.StackTrace}";
			}



			return retval;
		}

		public void Dispose()
		{
			if (_info.opts.debug) Utils.logMemoryUsage("10");
			_progress = null;
			_info = null;
			//_statsd = null;
			_slogger = null;
			_dailylogger = null;
			//_sCancel = null;
			//GC.SuppressFinalize(this);
			GC.Collect();
		}
	}

	public class Prefs
	{
		public static string _preffn = "prefs.json";
		private static string path = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);

		public string ppath { get; set; }
		public string serviceName { get; set; }
		public string serviceUrl { get; set; }
		public string portNo { get; set; }
		public string seaweedfs { get; set; }
		public string script { get; set; }
		public RedisPref redis { get; set; }

		public static Prefs init()
		{
			Prefs prefs = new Prefs();
			try
			{
				var prefffn = Path.Combine(path, _preffn);
				if (File.Exists(prefffn))
				{
					var prefjson = File.ReadAllText(prefffn);
					//var dt = JsonConvert.DeserializeObject(prefjson);
					prefs = JsonConvert.DeserializeObject<Prefs>(prefjson);
					prefs.ppath = path;
				}
			}
			catch (Exception e)
			{
				Console.WriteLine(e);
			}

			return prefs;
		}
	}

	public class RedisPref
	{
		public string host { get; set; }
		public int port { get; set; }
		public int db { get; set; }
		public Dictionary<string, object> options { get; set; }

		public RedisPref()
		{
		}
	}
}
