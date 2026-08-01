using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Net;
using Newtonsoft.Json;
using NATS.Client;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using Microsoft.Extensions.Configuration;
using DevExpress.XtraGrid;
using System.Threading;
using DevExpress.Data.Filtering;
using ReportLib.Lib.CustomFunctions;
using Microsoft.Extensions.Hosting;
using NLog;
//using Microsoft.Extensions.Logging;

namespace ReportLib.Lib
{
    public class NatsClient
    {
        private IConnection _nconn;
        private IConfigurationRoot _conf;
        private ExtraConf _extraconf;
		private string _qrversion;
		private IHostApplicationLifetime _lifetime;
		public int _jobCount;
		public int _StopAppTimeout;
		public bool _OOMCalled;
		//private readonly ILogger _logger;

        public IConnection NConn
        {
            get
            {
                return _nconn;
            }
        }
        public NatsClient(IConfigurationRoot conf, IHostApplicationLifetime lifetime, string qrversion = "")
        {
			_OOMCalled = false;
			_jobCount = 0;
			_StopAppTimeout = 30;
			_lifetime = lifetime;
            _conf = conf;
            _extraconf = new ExtraConf();
			_qrversion = qrversion;
			CriteriaOperator.RegisterCustomFunctions(new List<ICustomFunctionOperator>() { 
				new JoinArrayOfString(), 
				new JoinArrayOfStringEx(), 
				new Tpl(), 
				new SetDateTimezone(), 
				new FormatCurrency(), 
				new FilterObject(),
				new FilterArray()
			});

		}
		/* public NatsClient(IConfigurationRoot conf, ILogger logger, string qrversion = "")
        {
            _conf = conf;
            _extraconf = new ExtraConf();
			_qrversion = qrversion;
			CriteriaOperator.RegisterCustomFunctions(new List<ICustomFunctionOperator>() { new JoinArrayOfString(), new Tpl(), new SetDateTimezone() });
			_logger = logger;
		} */

        public void InitConn()
        {
            Debug.WriteLine($"Starting InitConn()");
			try
			{
				ConnectionFactory cf = new ConnectionFactory();
				Options opts = ConnectionFactory.GetDefaultOptions();
				_OOMCalled = false;
				_jobCount = 0;
				var stopAppTimeoutStr = _conf?["stop_app_timeout"] ?? "60";
				int.TryParse(stopAppTimeoutStr , out _StopAppTimeout);
				var servers = (_conf?["nats"] ?? "nats://192.168.10.245:4444").Split(new string[] { "," }, StringSplitOptions.RemoveEmptyEntries);
				var subscrKey = _conf?["subscribe_key"] ?? "worker.qr.>";
				var reserveKey = _conf?["reserve_key"] ?? "worker.qrreserve.>";
				var queueKey = _conf?["queue_key"] ?? "report";
				var rqueueKey = _conf?["rqueue_key"] ?? "reserve";
				var serviceName = _conf?["serviceName"] ?? "qrworker";
				var traceurl = _conf?["traceurl"] ?? "http://trace.dev.datumcorp.com";
				opts.Servers = servers;
				opts.AllowReconnect = true;
				opts.MaxReconnect = Options.ReconnectForever;
				_nconn = cf.CreateConnection(opts);

				Console.WriteLine($"natsclient => connUrl {_nconn.ConnectedUrl}");
				Console.WriteLine($"natsclient => nconn servers {_nconn.Servers.Aggregate("", (ss, ss1) => ss + ", " + ss1)}");

				var _path = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
				var _temppath = Path.Combine(_path, "temp");
				Console.WriteLine($"natsclient => temppath {_temppath}");
				//Console.WriteLine($"natsclient => subscribe to {subscrKey}");
				if (!Directory.Exists(_temppath)) Directory.CreateDirectory(_temppath);

				//test(_temppath);

				//BuildQRSubscribe(subscrKey, queueKey); //old subscribe on 'worker.report.>'
				BuildQRSubscribeEx(subscrKey, queueKey); //new subscribe on 'worker.qr.>'
				BuildQRReserve(reserveKey, rqueueKey); //using reserve method
				VersionSubscribe(queueKey);

				var QSignSubKey = _conf?["qsign_key"] ?? "worker.qsign.>";
				var QSignQueueKey = _conf?["qsign_queue_key"] ?? "qsign";
				//BuildQSignSubscribe(QSignSubKey, QSignQueueKey);

				var alertaConf = _conf.GetSection("alerta");
				if (_conf.GetChildren().Any(section => section.Key == "alerta"))
				{
					var ttl = 60;
					var parseRes = int.TryParse(alertaConf["ttl"], out ttl);

					var tokenSource = new CancellationTokenSource();
					Utils.Heartbeat(new TimeSpan(0, ttl, 0), tokenSource.Token, _conf);
				}
			}
			catch (Exception ex)
			{
				Console.WriteLine($"natsclient => initConn error: {ex.Message} {ex.StackTrace}");
				throw;
			}


			Console.WriteLine($"natsclient => ends initConn");
        }

		private void BuildQRSubscribe(string subscrKey, string queueKey)
		{
			EventHandler<MsgHandlerEventArgs> h = async (sender, args) =>
			{
				// print the message
				Console.WriteLine($"NatsClient: job recieved");
				Console.WriteLine(args.Message);
				var tokenSource = new CancellationTokenSource();
				var qrdto = JsonConvert.DeserializeObject<QRDTO>(Encoding.UTF8.GetString(args?.Message?.Data ?? Encoding.UTF8.GetBytes("{}")));
				qrdto._qrversion = _qrversion;
				string[] smsg = args.Message.Subject.Split(new string[] { "." }, StringSplitOptions.RemoveEmptyEntries);
				smsg.Destructure(out string source, out string key, out string host, out string dbname, out string hash);
				if (string.IsNullOrEmpty(qrdto.dbname)) qrdto.dbname = dbname;
				if (string.IsNullOrEmpty(qrdto.msgkey)) qrdto.msgkey = args.Message.Subject;

				// Here are some of the accessible properties from
				// the message:
				// args.Message.Data;
				// args.Message.Reply;
				// args.Message.Subject;
				// args.Message.ArrivalSubcription.Subject;
				// args.Message.ArrivalSubcription.QueuedMessageCount;
				// args.Message.ArrivalSubcription.Queue;
				/* if (!string.IsNullOrEmpty(args.Message.Reply)) {
                    Debug.WriteLine($"InitConn=>eventhandler: replying to ${args.Message.Reply}");
                    _nconn.Publish(args.Message.Reply, Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(new {a = 0})));
                } */

				var worker = new QRWorker(qrdto, _conf, _extraconf, tokenSource.Token);
				Progress<QRProgressReport> progressIndicator = new Progress<QRProgressReport>();
				var progressCount = 1;
				progressIndicator.ProgressChanged += (ss, e) =>
				{
					//if(progressCount > 1) { e.data = null; }
					e.data = null;
					progressCount++;
					var resp = JsonConvert.SerializeObject(e);
					Debug.WriteLine(resp);
					_nconn.Publish(args.Message.Reply, Encoding.UTF8.GetBytes(resp));
					_nconn.Flush();

				};
				//worker._qrversion = _qrversion;
				var result = await worker.BuildQR(progressIndicator);

				// Unsubscribing from within the delegate function is supported.
				//args.Message.ArrivalSubcription.Unsubscribe();
			};
			IAsyncSubscription s = _nconn.SubscribeAsync(subscrKey, queueKey, h);
		}

		private void BuildQRSubscribeEx(string subscrKey, string queueKey)
		{
			EventHandler<MsgHandlerEventArgs> h = async (sender, args) =>
			{
				// print the message
				try {
					Console.WriteLine($"NatsClientEx: job recieved");
					Console.WriteLine(args.Message);
					var tokenSource = new CancellationTokenSource();
					var qrdto = JsonConvert.DeserializeObject<QRDTO>(Encoding.UTF8.GetString(args?.Message?.Data ?? Encoding.UTF8.GetBytes("{}")));
					qrdto._qrversion = _qrversion;
					string[] smsg = args.Message.Subject.Split(new string[] { "." }, StringSplitOptions.RemoveEmptyEntries);
					smsg.Destructure(out string source, out string key, out string host, out string dbname, out string hash);
					if (string.IsNullOrEmpty(qrdto.dbname)) qrdto.dbname = dbname;
					if (string.IsNullOrEmpty(qrdto.msgkey)) qrdto.msgkey = args.Message.Subject;
	
					var reply = _nconn.NewInbox();
					if (!string.IsNullOrEmpty(args.Message.Reply))_nconn.Publish(args.Message.Reply, reply, Encoding.UTF8.GetBytes("{}"));

					// Here are some of the accessible properties from
					// the message:
					// args.Message.Data;
					// args.Message.Reply;
					// args.Message.Subject;
					// args.Message.ArrivalSubcription.Subject;
					// args.Message.ArrivalSubcription.QueuedMessageCount;
					// args.Message.ArrivalSubcription.Queue;
					/* if (!string.IsNullOrEmpty(args.Message.Reply)) {
	                    Debug.WriteLine($"InitConn=>eventhandler: replying to ${args.Message.Reply}");
	                    _nconn.Publish(args.Message.Reply, Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(new {a = 0})));
	                } */
					IAsyncSubscription sCancel = null;
					if (qrdto.cancelCode != null)
					{
						sCancel = _nconn.SubscribeAsync(qrdto.cancelCode, (csender, e) => {
							var cMsg = e.Message;
							tokenSource.Cancel();
						});
						sCancel.AutoUnsubscribe(1);
					}

					var worker = new QRWorker(qrdto, _conf, _extraconf, tokenSource.Token, sCancel);
					Progress<QRProgressReport> progressIndicator = new Progress<QRProgressReport>();
					var progressCount = 1;
					progressIndicator.ProgressChanged += (ss, e) =>
					{
						//if(progressCount > 1) { e.data = null; }
						e.data = null;
						progressCount++;
						var resp = JsonConvert.SerializeObject(e);
						Debug.WriteLine(resp);
						_nconn.Publish(reply, Encoding.UTF8.GetBytes(resp));
						_nconn.Flush();
	
					};
					//worker._qrversion = _qrversion;
					Debug.WriteLine($"NatsClient.BuildQRSubscribeEx=>Calling worker.BuildQR");
					var result = await worker.BuildQR(progressIndicator);
	
					worker.Dispose();
					worker = null;
				}
				catch (Exception ex) {
					Console.WriteLine($"NatsClient.BuildQRSubscribeEx {ex.Message}");
					//if (_logger != null) _logger.LogError($"NatsClient.BuildQRSubscribeEx {ex.Message}");
				}

				// Unsubscribing from within the delegate function is supported.
				//args.Message.ArrivalSubcription.Unsubscribe();
			};
			IAsyncSubscription s = _nconn.SubscribeAsync(subscrKey, queueKey, h);
			Console.WriteLine($"natsclient => subscribe to {subscrKey}, queue: {queueKey}");
		}

		private void BuildQRReserve(string subscrKey, string queueKey){
			IAsyncSubscription reserveSubscr = null;
			EventHandler<MsgHandlerEventArgs> genHandler = async (sender, args) => {
				try
				{
					Console.WriteLine($"BuildQRReserve.genHandler: job recieved {args.Message.Subject}");
					Console.WriteLine(args.Message);
					var tokenSource = new CancellationTokenSource();
					//if (_logger != null) _logger.LogInformation($"NatsClient.BuildQRReserve.genHandler job received: {args.Message.Subject}");
					var qrdto = JsonConvert.DeserializeObject<QRDTO>(Encoding.UTF8.GetString(args?.Message?.Data ?? Encoding.UTF8.GetBytes("{}")));
					qrdto._qrversion = _qrversion;
					string[] smsg = args.Message.Subject.Split(new string[] { "." }, StringSplitOptions.RemoveEmptyEntries);
					smsg.Destructure(out string source, out string key, out string host, out string dbname, out string hash);
					if (string.IsNullOrEmpty(qrdto.dbname)) qrdto.dbname = dbname;
					if (string.IsNullOrEmpty(qrdto.msgkey)) qrdto.msgkey = args.Message.Subject;

					var reply = _nconn.NewInbox();
					if (!string.IsNullOrEmpty(args.Message.Reply)) _nconn.Publish(args.Message.Reply, reply, Encoding.UTF8.GetBytes("{}"));
					IAsyncSubscription sCancel = null;
					if (qrdto.cancelCode != null)
					{
						sCancel = _nconn.SubscribeAsync(qrdto.cancelCode, (csender, e) => {
							var cMsg = e.Message;
							Console.WriteLine($"BuildQRReserve.genHandler: job cancel signal recieved {cMsg.Subject}");
							tokenSource.Cancel();
						});
						sCancel.AutoUnsubscribe(1);
					}

					QRWorker worker = new QRWorker(qrdto, _conf, _extraconf, tokenSource.Token, sCancel);
					worker.lifetime = _lifetime;
					Progress<QRProgressReport> progressIndicator = new Progress<QRProgressReport>();
					var progressCount = 1;
					progressIndicator.ProgressChanged += (ss, e) =>
					{
					//if(progressCount > 1) { e.data = null; }
						try
						{
							if (e.progressAmt >= 100 || (e.result?.done ?? false)) _jobCount--;
							e.data = null;
							progressCount++;
							var resp = JsonConvert.SerializeObject(e);
							Debug.WriteLine(resp);
							_nconn.Publish(reply, Encoding.UTF8.GetBytes(resp));
							//_nconn.Flush();//can throw timeout error
							
						}
						catch (System.Exception ex)
						{
							System.Console.WriteLine(ex.Message);
						}

					};
					//worker._qrversion = _qrversion;
					_jobCount++;
					var result = await worker.BuildQR(progressIndicator);

					if (result.OOMWarning && !_OOMCalled) {
						try {
							Console.WriteLine($"BuildQRReserve.OOMWarning => Begin restart process. JobCount is {_jobCount}");
							_OOMCalled = true;
							await reserveSubscr?.DrainAsync();
							//reserveSubscr?.Unsubscribe();
							if (_nconn != null) {
								//await _nconn?.DrainAsync();
								//_nconn.Close();
								//if (_nconn.IsClosed()) StopApp();
								StopApp();
							}
							else StopApp();
						}
						catch (Exception ex) {
							Console.WriteLine($"NatsClient.BuildQRReserve.OOMWarning {ex.Message} {ex.StackTrace}");
						}
					}

					worker.Dispose();
					worker = null;
				}
				catch (Exception ex)
				{
					Console.WriteLine($"NatsClient.BuildQRReserve {ex.Message}");
					//if (_logger != null) _logger.LogError($"NatsClient.BuildQRReserve.genHandler {ex.Message}");
				}
			};

			EventHandler<MsgHandlerEventArgs> reserveHandler = async (sender, args) => {
				
				//if (_logger != null) _logger.LogInformation($"NatsClient.BuildQRReserve.reserveHandler received reserve: ${args.Message.Subject}");
				Console.WriteLine($"NatsClient.BuildQRReserve.reserveHandler received reserve: ${args.Message.Subject}");
				var genCode = _nconn.NewInbox();
				//if (_logger != null) _logger.LogInformation($"NatsClient.BuildQRReserve.reserveHandler genCode: ${genCode}");
				Console.WriteLine($"NatsClient.BuildQRReserve.reserveHandler genCode: ${genCode}");
				
				IAsyncSubscription genSubscr = _nconn.SubscribeAsync($"{genCode}.>", genHandler);
				genSubscr.AutoUnsubscribe(1);

				var obj = new {genCode};
				var resp = JsonConvert.SerializeObject(obj);
				_nconn.Publish(args.Message.Reply, Encoding.UTF8.GetBytes(resp));

                await Task.CompletedTask;
            };
			//IAsyncSubscription reserveSubscr = _nconn.SubscribeAsync(subscrKey, queueKey, reserveHandler);
			reserveSubscr = _nconn.SubscribeAsync(subscrKey, reserveHandler);
			Console.WriteLine($"natsclient => subscribe reserve to {subscrKey}, queue: {queueKey}");
		}

		private void StopApp() {
			try
			{
				var interval = 2000;
				if (_jobCount == 0) _lifetime.StopApplication();
				else {
					var totalSecs = 0;
					var timer = new System.Timers.Timer(interval);
					timer.Elapsed += (o, e) => {
						Console.WriteLine($"StopApp => timer elapsed {e.SignalTime}, totalSecs: {totalSecs}");
						totalSecs = totalSecs + (interval/1000);
						if (_jobCount == 0 || totalSecs >= _StopAppTimeout) {
							if (_jobCount == 0) Console.WriteLine($"StopApp => JobCount is zero, stopping");
							if (totalSecs >= _StopAppTimeout) Console.WriteLine($"StopApp => timeout reached, stopping");
							_lifetime.StopApplication();
						}
						else Console.WriteLine($"StopApp => JobCount is {_jobCount}");
					};
					timer.Enabled = true;
				}
			}
			catch (System.Exception ex)
			{
				Console.WriteLine($"NatsClient.StopApp {ex.Message} {ex.StackTrace}");
			}
			
		}
		private void VersionSubscribe(string queueKey)
		{
			EventHandler<MsgHandlerEventArgs> h = (sender, args) => {
				Console.WriteLine($"NatsClient: request for version recieved: {_qrversion}");
				Console.WriteLine(args.Message);

				var dexprVer = typeof(DevExpress.XtraReports.UI.XtraReport).Assembly.GetName(true).Version.ToString();
				if (!string.IsNullOrEmpty(args.Message.Reply)) _nconn.Publish(args.Message.Reply, Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(new { version = _qrversion, devexpress = dexprVer })));
			};
			IAsyncSubscription s = _nconn.SubscribeAsync("worker.reportver.>", queueKey, h);

		}

		private async void test(string tempdir)
		{
			System.Console.WriteLine($"tempdir: {tempdir}");
			Logger logger = LogManager.GetCurrentClassLogger();
			var url = "http://192.168.10.252:9000/testbucket1/testfile1a?X-Amz-Algorithm=AWS4-HMAC-SHA256&X-Amz-Credential=QX7RBVAM4HLBV6PPZX3D%2F20210428%2Fus-east-1%2Fs3%2Faws4_request&X-Amz-Date=20210428T032521Z&X-Amz-Expires=604800&X-Amz-SignedHeaders=host&X-Amz-Signature=5f9303f0b6bb4defc93fa6e2cd72450e66d4853a275de1e52a0e65abd1d43a61";
			var targetffn = "/Users/raziff/Downloads/BarCode-20210427102354.pdf";
			await Utils.UploadPutAsync(url, targetffn, logger);
			System.Console.WriteLine($"finished");
		}
    
		/* private void BuildQSignSubscribe(string subscrKey, string queueKey)
		{
			EventHandler<MsgHandlerEventArgs> h = async (sender, args) =>
			{
				// print the message
				try {
					Console.WriteLine($"NatsClientEx: qrsign recieved");
					Console.WriteLine(args.Message);
					var tokenSource = new CancellationTokenSource();
					var qsigndto = JsonConvert.DeserializeObject<QSignDTO>(Encoding.UTF8.GetString(args?.Message?.Data ?? Encoding.UTF8.GetBytes("{}")));
					string[] smsg = args.Message.Subject.Split(new string[] { "." }, StringSplitOptions.RemoveEmptyEntries);
					smsg.Destructure(out string source, out string key, out string host, out string dbname, out string hash);
					if (string.IsNullOrEmpty(qsigndto.dbname)) qsigndto.dbname = dbname;
					if (string.IsNullOrEmpty(qsigndto.msgkey)) qsigndto.msgkey = args.Message.Subject;
	
					var reply = _nconn.NewInbox();
					if (!string.IsNullOrEmpty(args.Message.Reply))_nconn.Publish(args.Message.Reply, reply, Encoding.UTF8.GetBytes("{}"));

					// Here are some of the accessible properties from
					// the message:
					// args.Message.Data;
					// args.Message.Reply;
					// args.Message.Subject;
					// args.Message.ArrivalSubcription.Subject;
					// args.Message.ArrivalSubcription.QueuedMessageCount;
					// args.Message.ArrivalSubcription.Queue;
					@* if (!string.IsNullOrEmpty(args.Message.Reply)) {
	                    Debug.WriteLine($"InitConn=>eventhandler: replying to ${args.Message.Reply}");
	                    _nconn.Publish(args.Message.Reply, Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(new {a = 0})));
	                } *@
					IAsyncSubscription sCancel = null;
					if (qsigndto.cancelCode != null)
					{
						sCancel = _nconn.SubscribeAsync(qsigndto.cancelCode, (csender, e) => {
							var cMsg = e.Message;
							tokenSource.Cancel();
						});
						sCancel.AutoUnsubscribe(1);
					}

					var qrsign = new QRSign(qsigndto, _conf, _extraconf, tokenSource.Token, sCancel);
					Progress<QSignProgressReport> progressIndicator = new Progress<QSignProgressReport>();
					var progressCount = 1;
					progressIndicator.ProgressChanged += (ss, e) =>
					{
						//if(progressCount > 1) { e.data = null; }
						e.data = null;
						progressCount++;
						var resp = JsonConvert.SerializeObject(e);
						Debug.WriteLine(resp);
						_nconn.Publish(reply, Encoding.UTF8.GetBytes(resp));
						_nconn.Flush();
	
					};
					qrsign._qrversion = _qrversion;
					Debug.WriteLine($"NatsClient.BuildQSignSubscribe=>Calling qrsign.BuildQR");
					var result = await qrsign.DoSign(progressIndicator);
	
					qrsign.Dispose();
					qrsign = null;
				}
				catch (Exception ex) {
					Console.WriteLine($"NatsClient.BuildQSignSubscribe {ex.Message}");
					//if (_logger != null) _logger.LogError($"NatsClient.BuildQRSubscribeEx {ex.Message}");
				}

				// Unsubscribing from within the delegate function is supported.
				//args.Message.ArrivalSubcription.Unsubscribe();
			};
			IAsyncSubscription s = _nconn.SubscribeAsync(subscrKey, queueKey, h);
			Console.WriteLine($"natsclient => subscribe to {subscrKey}, queue: {queueKey}");
		} */
	}
}
