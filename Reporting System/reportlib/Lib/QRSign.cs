using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
/* using DevExpress.Pdf;
using DevExpress.Office.DigitalSignatures;
using DevExpress.Office.Tsp;
using Microsoft.Extensions.Configuration; */
using NATS.Client;
using NLog;
//using Sentry.Protocol;

namespace ReportLib.Lib
{
    /* public class QRSign
	{
        private QSignDTO _info;
        private QSignPayload _payload;
		private string _path;
		private string _temppath;
		private string _targetpath;
		private string _attachpath;
		private string _subrptpath;
		private string _resultpath;
		private string _fontpath;
		private string _logpath;
        private Logger _slogger;
        private Logger _dailylogger;
        private StringBuilder _errorlog = new StringBuilder();

        private IConfiguration Configuration { get; set; }
		private ExtraConf ExConf { get; set; }
        public string _qrversion { get; set; }
		public string _servicename { get; set; }
        private IProgress<QSignProgressReport> _progress;
        private CancellationToken _ct;
		private IAsyncSubscription _sCancel;

        
		public QRSign(QSignDTO dto, IConfiguration conf, ExtraConf extraconf, CancellationToken ct, IAsyncSubscription sCancel = null)
        {
            _info = dto;
			Configuration = (IConfiguration)conf;
			ExConf = extraconf;
			_servicename = Configuration?["serviceName"] ?? "qrworker1";
            _ct = ct;
			if (sCancel != null) _sCancel = sCancel;
			init();
        }

        private void init()
        {
            try {
				// _isSnap = false;
				#region Init Paths
				_path = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
				_temppath = Path.Combine(_path, "temp", "QSign", _info.dbname);
				_targetpath = Path.Combine(_temppath, _info.hash);
				_resultpath = Path.Combine(_targetpath, "result");
				_logpath = Path.Combine(_temppath, "logs");
				if (!Directory.Exists(_targetpath)) Directory.CreateDirectory(_targetpath);
				if (!Directory.Exists(_resultpath)) Directory.CreateDirectory(_resultpath);
				if (!Directory.Exists(_logpath)) Directory.CreateDirectory(_logpath);
				#endregion

				var _logObj = new LogUtil(_logpath, _info.hash, "sLogger");
				_slogger = _logObj.TheLogger;

				var _logObj2 = new LogUtil(_logpath, _info.hash, "dailyLogger", true);
				_dailylogger = _logObj2.TheLogger;

				addToLogger($"Ran Init successfully", "init");

				//if (_info.opts != null && string.IsNullOrEmpty(_info.opts.exportas)) _info.opts.exportas = "pdf";
				//if (_info.opts.debug) dumpObject(_info, Path.Combine(_resultpath, "dto.json"));
			}
			catch (Exception ex) {
				//Console.WriteLine($"QRWorker.init() {ex.Message}");
				addToLogger($"QRWorker.init() {ex.Message}");
			}
        }

        private void addToLogger(string logmsg, string TAG = "QSign", Exception e = null)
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
		}

        private void addProgress(QSignProgressReport report, string TAG = "QSign", Exception e = null)
		{
			report.result.qrversion = _qrversion ?? "";
			report.result.servicename = _servicename ?? "";
			_progress.Report(report);
			var logmsg = $"Progress: {report.progressAmt},  ok: {report.result.ok.ToString()}, done: {report.result?.done.ToString()}, workerid: {_servicename}, msg: {report?.result?.msg ?? ""}";
			//_log.AppendLine(logmsg);
			@*Console.WriteLine(logmsg);
			if (_slogger != null)
			{
				if (e != null) _slogger.Error(logmsg);
				else _slogger.Debug(logmsg);
			}*@
			if (e != null) {
				//send sentry
				var sdata = new Dictionary<string, string>() {
                    {"errmsg", e.Message},
                    {"stack", e.StackTrace},
                    {"method", TAG},
                };
                Utils.SendSentry($"QSign progress error: {e.Message}", SentryLevel.Error, report.data, sdata);
			}
			addToLogger(logmsg, TAG, e);
		}

        public async Task<QSignResult> DoSign(IProgress<QSignProgressReport> progress)
        {
            using (var signer = new PdfDocumentSigner("Document.pdf"))
            {
                //Create a timestamp:
                ITsaClient tsaClient = new TsaClient(new Uri(@"https://freetsa.org/tsr"), HashAlgorithmType.SHA256);

                //Create a new signature form field:
                var signatureFieldInfo1 = new PdfSignatureFieldInfo(1);
                signatureFieldInfo1.Name = "SignatureField1";
                signatureFieldInfo1.SignatureBounds = new PdfRectangle(200, 200, 250, 250);

                //Create a document-level time stamp:
                PdfTimeStamp pdfTimeStamp = new PdfTimeStamp(tsaClient);

                //Apply this time stamp to the form field:
                var timeStampSignature = new PdfSignatureBuilder(pdfTimeStamp, signatureFieldInfo1);

                //Sign and save the document:
                signer.SaveDocument("SignedDocument.pdf", timeStampSignature);
            }
        }

        public void Dispose()
		{
			_progress = null;
			_info = null;
			//_statsd = null;
			_slogger = null;
			_dailylogger = null;
			//_sCancel = null;
			//GC.SuppressFinalize(this);
			GC.Collect();
		}
	} */

	
}
