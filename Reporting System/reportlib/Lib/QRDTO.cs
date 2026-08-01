using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using ReportLib.Models;

namespace ReportLib.Lib
{
	public enum ResultMethod
	{
		GET,
		PUT,
		POST
	}
	public class QRDTO
	{
		public string key { get; set; }
		public string msgkey { get; set; }
		public string dbname { get; set; }
		public string appref { get; set; }
		public string hash { get; set; }
		public string requester { get; set; }
		public string requesterName { get; set; }
		public string complete { get; set; }
		public QRContext context { get; set; }
		public QROpts opts { get; set; }
		public QRMeta meta { get; set; }
		public List<QRFile> attachs { get; set; }
		public List<QRFile> subrpts { get; set; }
		public QRSettings settings { get; set; }

		public string letterhead { get; set; }
		public string letterheadid { get; set; }
		public string letterheadfn { get; set; }
		public string letterheadFile { get; set; }
		public string data { get; set; }
		public string dataFile { get; set; }
		public string body { get; set; }
		public string bodyid { get; set; }
		public string bodyfn { get; set; }
		public string bodyFile { get; set; }
		public string schema { get; set; }
		public string schemaid { get; set; }
		public string schemafn { get; set; }
		public string schemaFile { get; set; }
		public string result { get; set; }
		public string resultid { get; set; }
		public ResultMethod resultMethod { get; set; }
		public List<List<string>> resultFormData { get; set; }
		public string auth { get; set; }
		public string cancelCode { get; set; }
		public string basedirStr { get; set; }

		public PGOpts pg { get; set; }

		public string pocofn { get; set; }
		public bool isUsePoco { get; set; }
		public string _qrversion { get; set; }
		public bool _isTest { get; set; }
		public string direct { get; set; }
		public string parquet { get; set; }
		public string parquetid { get; set; }
		public string parquetfn { get; set; }


		public QRDTO()
		{
		}

		public bool Complete()
		{
			return !string.IsNullOrEmpty(data) && !string.IsNullOrEmpty(body);
		}
	}

	public class PGOpts {
		public string query { get; set; }
		public string connstring { get; set; }
		public string lttrheaddata { get; set; }

		public PGOpts() {

		}
	}

	public class QRMeta
	{
		public bool isHook { get; set; }
		public bool isApi { get; set; }
		public bool isDesignerMode { get; set; }
		public string reqId { get; set; }
		public string fskey { get; set; }
		public string[] expflags { get; set; }
		public int minPdfsize { get; set; }
		
	}
	public class QRClientOpts
	{
		public QRDTO dto { get; set; }
		public string path { get; set; }
		
	}

	public class QRSet
	{
		//public QRFile bodyFile { get; set; }
		//public QRFile lttrFile { get; set; }
		//public QRFile schemaFile { get; set; }
		//public QRFile dataFile { get; set; }
		public Dictionary<string, QRFile> files { get; set; }
		public bool usejsonds { get; set; }
		public bool useOldTableNames { get; set; }

		public QRSet()
		{
			if (files == null) files = new Dictionary<string, QRFile>();
			Console.WriteLine("QRSet initialize");
		}

		public QRSet(ReportGroup rpt, string path, QRDTO qrdto)
		{
			usejsonds = false;
			useOldTableNames = qrdto.settings.useOldTableNames;
			if (files == null) files = new Dictionary<string, QRFile>();
			var firstRpt = rpt.rpts[0];
			if (firstRpt != null)
			{
				usejsonds = firstRpt.usejsonds;
				useOldTableNames = firstRpt.useOldTableNames;
				var bodyffn = Path.Combine(path, firstRpt.repx);
				//bodyFile = new QRFile() { fn = firstRpt.repx, ffn = bodyffn, mime = Utils.GetMimeType(firstRpt.repx), url = $"https://{qrdto.context.hostname}{qrdto.bodyFile}", tags = new string[] { } };
				files.Add("bodyFile", new QRFile() { fn = firstRpt.repx, ffn = bodyffn, mime = Utils.GetMimeType(firstRpt.repx), url = $"https://{qrdto.context.hostname}{qrdto.bodyFile}", tags = new string[] { } });
			}

			if (!string.IsNullOrEmpty(rpt.letterhead))
			{
				var lttrffn = Path.Combine(path, firstRpt.repx);
				files.Add("lttrFile", new QRFile() { fn = rpt.letterhead, ffn = lttrffn, mime = Utils.GetMimeType(rpt.letterhead), url = $"https://{qrdto.context.hostname}{qrdto.letterheadFile}", tags = new string[] { } });
			}

			if (!string.IsNullOrEmpty(qrdto.schemafn))
			{
				var schemaffn = Path.Combine(path, qrdto.schemafn);
				//schemaFile = new QRFile() { fn = qrdto.schemafn, ffn = schemaffn, mime = Utils.GetMimeType(qrdto.schemafn), url = $"https://{qrdto.context.hostname}{qrdto.schemaFile}", tags = new string[] { } };
				files.Add("schemaFile", new QRFile() { fn = qrdto.schemafn, ffn = schemaffn, mime = Utils.GetMimeType(qrdto.schemafn), url = $"https://{qrdto.context.hostname}{qrdto.schemaFile}", tags = new string[] { } });
			}

			var dataoriffn = Path.Combine(path, "data.json");
			QRFile bodyFile = files["bodyFile"];
			if (bodyFile != null)
			{
				var datafn = $"{Path.GetFileNameWithoutExtension(bodyFile.fn)}.json";
				var dataffn = Path.Combine(path, datafn);
				if (File.Exists(dataffn)) File.Delete(dataffn);
				File.Copy(dataoriffn, dataffn);
				//dataFile = new QRFile() { fn = datafn, ffn = dataffn, mime = Utils.GetMimeType(datafn), url = $"https://{qrdto.context.hostname}{qrdto.dataFile}", tags = new string[] { } };
				files.Add("dataFile", new QRFile() { fn = datafn, ffn = dataffn, mime = Utils.GetMimeType(datafn), url = $"https://{qrdto.context.hostname}{qrdto.dataFile}", tags = new string[] { } });
			}
			/*else
			{
				dataFile = new QRFile() { fn = "data.json", ffn = dataoriffn, mime = Utils.GetMimeType("data.json"), url = $"https://{qrdto.context.hostname}{qrdto.dataFile}", tags = new string[] { } };
			}*/
			files.Add("oridataFile", new QRFile() { fn = "data.json", ffn = dataoriffn, mime = Utils.GetMimeType("data.json"), url = $"https://{qrdto.context.hostname}{qrdto.dataFile}", tags = new string[] { } });

		}

		public QRFile GetFile(string name)
		{
			return files.ContainsKey(name) ? files[name] : null;
		}

		public bool HasFile(string name)
		{
			return files.ContainsKey(name);
		}

		//returns type=>fn
		// if flip then fn=>type
		public Dictionary<string, string> GetMap(bool flip)
		{
			var ret = new Dictionary<string, string>();
			var list = new List<string>() { "bodyFile", "lttrFile", "schemaFile", "dataFile", "oridataFile" };
			list.ForEach(ll =>
			{
				if (flip) {
					if (HasFile(ll)) ret.Add(GetFile(ll).fn, ll);
				}
				else ret.Add(ll, HasFile(ll) ? GetFile(ll).fn : "");
			});
			return ret;
		}

	}

	public class QRSettings
	{
		public QRTimezone timezone { get; set; }
		public bool isDateOffset { get; set; }
		public bool useOldTableNames { get; set; }
		//public bool useJSONDS { get; set; }
	}
	public class QRTimezone
	{
		public bool dst { get; set; }
		public string key { get; set; }
		public int offset { get; set; }
	}

	/* public class QRFile
	{
		public string fn { get; set; }
		public string url { get; set; }
	} */
	public class QRFile
	{
		public string fn { get; set; }
		public string url { get; set; }
		public string id { get; set; }
		public long bytes { get; set; }
		public string mime { get; set; }
		public string[] tags { get; set; }
		public string ffn { get; set; }
		public string hash { get; set; }
	}

	public class QRFileDLResult
	{
		public bool ok { get; set; }
		public string errmsg { get; set; }
		public int statuscode { get; set; }
		public string fn { get; set; }
		public string ffn { get; set; }
		public string url { get; set; }
		public Exception ex { get; set; }

	}
	public class QROpts
	{
		public string title { get; set; }
		public bool refresh { get; set; }
		public string exportas { get; set; }
		public string filename { get; set; }
		public string locale { get; set; }
		public string m4ver { get; set; }
		public bool debug { get; set; }
		public bool noLetterhead { get; set; }
	}
	public class QRContext
	{
		public string hostname { get; set; }
		public string baseUrl { get; set; }
		public string folderId { get; set; }
	}
	public class QRDocOpts
	{
		public string title { get; set; }
		public string m4ver { get; set; }
		public string qrver { get; set; }
		public string author { get; set; }
		public bool useCaching { get; set; }
		public bool debug { get; set; }
		public string locale { get; set; }
		public bool useAltGen { get; set; }
		public bool isPreview { get; set; }
		public JObject jobj { get; set; }
		public QRDirect direct { get; set; }
		public DataSet parquet { get; set; }

	}
	public class QRResult
	{
		public bool ok { get; set; }
		public bool done { get; set; }
		public bool retry { get; set; }
		public string msg { get; set; }
		public string key { get; set; }
		public DateTime ts { get; set; }

		public string appref { get; set; }
		public string fid { get; set; }
		public string hash { get; set; }

		public string filename { get; set; }
		public string mime { get; set; }
		public string fhash { get; set; }
		public long size { get; set; }

		//public string error { get; set; }
		public string stack { get; set; }
		public string qrversion { get; set; }
		public string servicename { get; set; }
		public List<string> warnings { get; set; }
		public bool OOMWarning { get; set; }

		public QRResult()
		{
			ts = DateTime.Now;
			OOMWarning = false;
			retry = false;
		}
	}
	public class QRProgressReport
	{
		public int progressAmt { get; set; }
		public QRDTO data { get; set; }
		public QRResult result { get; set; }
		public string errorlog { get; set; }
		public long elapsed { get; set; }

	}

	public class QRPatterns
	{
		public Dictionary<string, string> dtformat { get; set; }
		public Dictionary<string, string> numformat { get; set; }
	}

	public class QRTest
	{
		public string testpath { get; set; }
		public string testattachpath { get; set; }
		public string bodyffn { get; set; }
		public string letterheadffn { get; set; }
		public string dataffn { get; set; }
		public string dtoffn { get; set; }
		public List<QRFile> attaches { get; set; }

		public QRTest(string path)
		{
			testpath = path;
			Console.WriteLine($"test path: {path}");
			testattachpath = Path.Combine(testpath, "attachs");
			bodyffn = Path.Combine(testpath, "body.repx");
			letterheadffn = Path.Combine(testpath, "letterhead.repx");
			dataffn = Path.Combine(testpath, "data.json");
			dtoffn = Path.Combine(testpath, "qrdto.json");

			if (Directory.Exists(testattachpath)) {
				var attaches = Directory.GetFiles(testattachpath);
				this.attaches = new List<QRFile>();
				foreach (string ffn in attaches)
				{
					this.attaches.Add(new QRFile(){ ffn = ffn, fn = Path.GetFileName(ffn)});
				}

			}

			//validate all files exists

		}
	}

	public class QRDirect {
		//public Dictionary<string, string> map { get; set; }
		//public Dictionary<string, object> tmap { get; set; }
		public Dictionary<string, object> formData { get; set; }
		public string sql { get; set; }
		public string connstring { get; set; }
		public QRDirectConn conn { get; set; }
	}

	public class QRDirectConn {
		public string user { get; set; }
        public string pass { get; set; }
        public string host { get; set; }
        public int port { get; set; }
        public string db { get; set; }

	}
}
