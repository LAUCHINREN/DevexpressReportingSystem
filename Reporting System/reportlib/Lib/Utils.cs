using ICSharpCode.SharpZipLib.Core;
using ICSharpCode.SharpZipLib.GZip;
using Microsoft.Extensions.Configuration;
using Newtonsoft.Json;
using NLog;
using NLog.Config;
using NLog.Targets;
//using Sentry;
//using Sentry.Protocol;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Xml;
using System.Xml.Linq;
using Microsoft.Win32;

namespace ReportLib.Lib
{
	public class Utils
	{
        public static string HashFile(string ffn)
        {
            using var fs = new FileStream(ffn, FileMode.Open, FileAccess.Read);
            using var bs = new BufferedStream(fs);
            using var sha1 = System.Security.Cryptography.SHA1.Create();

            byte[] hash = sha1.ComputeHash(bs);
            StringBuilder formatted = new StringBuilder(2 * hash.Length);
            foreach (byte b in hash)
                formatted.AppendFormat("{0:X2}", b);

            return formatted.ToString();
        }

        public static string HashString(string input)
        {
            using var sha1 = System.Security.Cryptography.SHA1.Create();
            byte[] hash = sha1.ComputeHash(Encoding.UTF8.GetBytes(input));
            StringBuilder formatted = new StringBuilder(2 * hash.Length);
            foreach (byte b in hash)
                formatted.AppendFormat("{0:X2}", b);

            return formatted.ToString();
        }

        public static string GetMimeType(string fileName)
		{
			string mimeType = "application/unknown";
			string ext = System.IO.Path.GetExtension(fileName).ToLower();

			if (OperatingSystem.IsWindows())
			{
				using var regKey = Registry.ClassesRoot.OpenSubKey(ext);
				if (regKey?.GetValue("Content Type") != null)
					mimeType = regKey.GetValue("Content Type")?.ToString();
			}
			else
			{
				// Linux/macOS fallback
				mimeType = ext switch
				{
					".jpg" or ".jpeg" => "image/jpeg",
					".png" => "image/png",
					".gif" => "image/gif",
					".pdf" => "application/pdf",
					".txt" => "text/plain",
					".csv" => "text/csv",
					".json" => "application/json",
					".xml" => "application/xml",
					".zip" => "application/zip",
					_ => "application/octet-stream"
				};
			}

			return mimeType;
		}

		public static string UnGZip(string ffn)
		{
			var path = Path.GetDirectoryName(ffn);
			var fn = Path.GetFileName(ffn) + "_UnZipped";
			var ffn_out = Path.Combine(path, fn);
			byte[] dataBuffer = new byte[4096];
			using (System.IO.Stream fs = new FileStream(ffn, FileMode.Open, FileAccess.Read))
			{
				using (GZipInputStream gzipStream = new GZipInputStream(fs))
				{
					// Change this to your needs

					using (FileStream fsOut = File.Create(ffn_out))
					{
						StreamUtils.Copy(gzipStream, fsOut, dataBuffer);
					}
				}
			}

			return ffn_out;
		}

		public static Tuple<CultureInfo, QRPatterns> GetLocalePatterns(string locale)
		{
			QRPatterns patterns = new QRPatterns();
			Dictionary<string, string> dtformats = new Dictionary<string, string>();
			Dictionary<string, string> numformats = new Dictionary<string, string>();
			CultureInfo culture = CultureInfo.GetCultureInfo(locale);
			DateTimeFormatInfo dtfi = culture.DateTimeFormat;
			PropertyInfo[] props = dtfi.GetType().GetProperties();
			foreach (PropertyInfo prop in props)
			{
				if (prop.Name.Contains("Pattern"))
				{
					string fmt = prop.GetValue(dtfi, null).ToString();
					string key = prop.Name.Replace("Pattern", "");
					if (!dtformats.Keys.Contains(key)) dtformats.Add(key, fmt);
					//Console.WriteLine($"{key}: {fmt} => {DateTime.Now.ToString(fmt)}");

				}
			}
			patterns.dtformat = dtformats;

			/*
			 *NORMAL: '#', // 123456
			NORMAL_SEP: '#,#', // 123,000,000
			MONEY: '#.00', // 124.00
			MONEY_SEP: '#,#.00', // 123,000,343.00
			PERCENT: '0.00%', // 20.00%
			PERCENT_INT: '0%', //30%
			 */
			NumberFormatInfo nfi = culture.NumberFormat;
			numformats.Add("NORMAL", $"#");
			numformats.Add("NORMAL_SEP", $"#{nfi.NumberGroupSeparator}#");
			numformats.Add("NORMAL_DECIMAL", $"#{nfi.NumberDecimalSeparator}{new String('0', nfi.NumberDecimalDigits)}");
			numformats.Add("MONEY", $"#{nfi.CurrencyGroupSeparator}#{nfi.CurrencyDecimalSeparator}{new String('0', nfi.CurrencyDecimalDigits)}");
			numformats.Add("PERCENT", $"0{nfi.NumberDecimalSeparator}{new String('0', nfi.PercentDecimalDigits)}{nfi.PercentSymbol}");
			numformats.Add("PERCENT_INT", $"0{nfi.PercentSymbol}");
			patterns.numformat = numformats;

			return new Tuple<CultureInfo, QRPatterns>(culture, patterns);
		}

		public static bool IsNumericType(object o)
		{
			switch (Type.GetTypeCode(o.GetType()))
			{
				case TypeCode.Byte:
				case TypeCode.SByte:
				case TypeCode.UInt16:
				case TypeCode.UInt32:
				case TypeCode.UInt64:
				case TypeCode.Int16:
				case TypeCode.Int32:
				case TypeCode.Int64:
				case TypeCode.Decimal:
				case TypeCode.Double:
				case TypeCode.Single:
					return true;
				default:
					return false;
			}
		}

		public static void Heartbeat(TimeSpan interval, CancellationToken ct, IConfigurationRoot conf)
		{
			Console.WriteLine($"Init Heartbeat at {DateTime.Now.ToString()}");
			var task = Task.Factory.StartNew(async () => {
				ct.ThrowIfCancellationRequested();
				while (true)
				{
					if (ct.IsCancellationRequested)
					{
						// Clean up here, then...
						ct.ThrowIfCancellationRequested();
					}
					else
					{
						Console.WriteLine($"Running Heartbeat at {DateTime.Now.ToString()}");
						await SendHeartbeat(conf);
						await Task.Delay(interval, ct);
					}
				}

			}, ct);
		}

		private static async Task SendHeartbeat(IConfigurationRoot conf)
		{
			using (HttpClient client = new HttpClient())
			{
				var alertaConf = conf.GetSection("alerta");
				if (!conf.GetChildren().Any(section => section.Key == "alerta")) return;
				try
				{
					var url = $"{alertaConf["url"]}/heartbeat?api-key={alertaConf["apikey"]}";
					var ttl = 60;
					var parseRes = int.TryParse(alertaConf["ttl"], out ttl);
					var data = new { origin = conf["serviceName"], tags = new string[] { $"environment:{alertaConf["env"]}", $"group:{alertaConf["group"]}"}, timeout = (ttl + 10) * 60  };
					var datastr = JsonConvert.SerializeObject(data);
					var content = new StringContent(datastr, Encoding.UTF8, "application/json");
					Console.WriteLine($"Sending Heartbeat to {url} with {datastr}");
					var result = await client.PostAsync(url, content);
				}
				catch (Exception e)
				{
					Console.WriteLine($"Heartbeat send error: {e.Message}, {e.StackTrace}");
				}

			}
		}

		private async Task CopyFileAsync(string sourceFile, string destinationFile)
		{
			using (var sourceStream = new FileStream(sourceFile, FileMode.Open, FileAccess.Read, FileShare.Read, 4096, FileOptions.Asynchronous | FileOptions.SequentialScan))
			using (var destinationStream = new FileStream(destinationFile, FileMode.CreateNew, FileAccess.Write, FileShare.None, 4096, FileOptions.Asynchronous | FileOptions.SequentialScan))
				await sourceStream.CopyToAsync(destinationStream);
		}
		public static string getExceptionMsgs(Exception e)
		{
			Exception ex = e;
			string tmsg = e.Message;
			int depth = 0;
			do
			{
				ex = ex.InnerException;
				tmsg = ex != null ? $"{tmsg} => {ex.Message }" : tmsg;
				depth++;
			} while (ex != null && depth < 5);
			return tmsg;
		}
		public static async Task<string> ReadTextAsync(string filePath)
		{
			using (FileStream sourceStream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite, bufferSize: 4096, useAsync: true))
			{
				StringBuilder sb = new StringBuilder();

				byte[] buffer = new byte[0x1000];
				int numRead;
				while ((numRead = await sourceStream.ReadAsync(buffer, 0, buffer.Length)) != 0)
				{
					string text = Encoding.UTF8.GetString(buffer, 0, numRead);
					sb.Append(text);
				}

				return sb.ToString();
			}
		}

		public static async Task WriteTextAsync(string filePath, string text)
		{
			byte[] encodedText = Encoding.Unicode.GetBytes(text);

			using (FileStream sourceStream = new FileStream(filePath, FileMode.Append, FileAccess.Write, FileShare.None, bufferSize: 4096, useAsync: true))
			{
				await sourceStream.WriteAsync(encodedText, 0, encodedText.Length);
			};
		}

        public static async Task<string> Download(string url, string targetpath, bool isData = false, bool refresh = false)
        {
            string fid = Path.GetFileName(url);
            string target = Path.Combine(targetpath, fid);

            if (refresh || isData || !File.Exists(target))
            {
                try
                {
                    using var client = new HttpClient();
                    var data = await client.GetByteArrayAsync(url);
                    await File.WriteAllBytesAsync(target, data);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Download error: {ex.Message}");
                    throw;
                }
            }

            return target;
        }


        public static async Task DownloadFileAsync(string url, string targetffn, bool isData = false, bool throwOnError = true)
		{
			/*try
			{
				using (WebClient webClient = new WebClient())
				{
					webClient.Credentials = System.Net.CredentialCache.DefaultNetworkCredentials;
					await webClient.DownloadFileTaskAsync(new Uri(url), targetffn);

				}
			}
			catch (WebException e)
			{
				throw e;
			}*/
			using (HttpClient client = new HttpClient())
			{
				Stream fStream = null;
				try
				{
					HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Get, url);
					HttpResponseMessage resp = await client.SendAsync(request);
					resp.EnsureSuccessStatusCode();
					Stream cStream = await resp.Content.ReadAsStreamAsync();
					fStream = new FileStream(targetffn, FileMode.Create, FileAccess.Write, FileShare.None, 4096, true);
					await cStream.CopyToAsync(fStream);
				}
				catch (Exception e)
				{
					Console.WriteLine(e);
					if (throwOnError) throw;
				}
				finally
				{
					if (fStream != null)
						fStream.Close();
				}


			}
		}

		public static async Task<QRFileDLResult> DownloadFileAsyncEx(string url, string targetffn, Action<QRFileDLResult> onDL, bool throwOnError = true)
		{
			var ret = new QRFileDLResult() { ok = true, url = url, ffn = targetffn, fn = Path.GetFileName(targetffn) };
			using (HttpClient client = new HttpClient())
			{
				Stream fStream = null;
				HttpResponseMessage resp = null;
				try
				{
					HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Get, url);
					resp = await client.SendAsync(request);
					resp.EnsureSuccessStatusCode();
					Stream cStream = await resp.Content.ReadAsStreamAsync();
					fStream = new FileStream(targetffn, FileMode.Create, FileAccess.Write, FileShare.None, 4096, true);
					await cStream.CopyToAsync(fStream);
					ret.statuscode = (int)resp.StatusCode;
					onDL(ret);
				}
				catch (Exception e)
				{
					Console.WriteLine(e);
					ret.ok = false;
					ret.ex = e;
					if (resp != null) {
						ret.statuscode = (int)resp.StatusCode;
						ret.errmsg = e.Message;
					}
					onDL(ret);
					if (throwOnError) throw;
				}
				finally
				{
					if (fStream != null)
						fStream.Close();
				}


			}
			return ret;
		}
        public static async Task Upload(string url, string targetffn, Logger logger, Action done)
        {
            try
            {
                using var client = new HttpClient();
                using var form = new MultipartFormDataContent();
                await using var fs = new FileStream(targetffn, FileMode.Open, FileAccess.Read);
                form.Add(new StreamContent(fs), "file", Path.GetFileName(targetffn));

                var response = await client.PostAsync(url, form);
                response.EnsureSuccessStatusCode();

                done?.Invoke();
            }
            catch (Exception e)
            {
                Console.WriteLine(e);
                logger?.Debug($"Upload Error: {e.Message}, stack: {e.StackTrace}");
            }
        }

        public static async Task UploadAsync(string url, string targetffn, Logger logger)
		{
			using (HttpClient client = new HttpClient())
			{
				try
				{
					FileStream fstream = new FileStream(targetffn, FileMode.Open, FileAccess.Read, FileShare.Read, 4096, true);
					MultipartFormDataContent multipartContent = new MultipartFormDataContent();
					multipartContent.Add(new StreamContent(fstream), "file", Path.GetFileName(targetffn));
					HttpResponseMessage response = await client.PostAsync(url, multipartContent);
				}
				catch (Exception e)
				{
					if (logger != null) logger.Debug($"UploadAsync Error: {e.Message}, stack: {e.StackTrace}");
					throw;
				}
			}
		}

		public static async Task UploadPutAsync(string url, string targetffn, Logger logger)
		{
			using (HttpClient client = new HttpClient())
			{
				try
				{
					FileStream fstream = new FileStream(targetffn, FileMode.Open, FileAccess.Read, FileShare.Read, 4096, true);
					MultipartFormDataContent multipartContent = new MultipartFormDataContent();
					var boundary = $"----QRWORKER{Guid.NewGuid().ToString()}--";
					//multipartContent.Headers.ContentType = MediaTypeHeaderValue.Parse($"multipart/form-data");
					//multipartContent.Add(new StreamContent(fstream), "file", Path.GetFileName(targetffn));
					//var fileContent = new ByteArrayContent(await File.ReadAllBytesAsync(targetffn));
#if NETCORE
					var fileContent = new ByteArrayContent(await File.ReadAllBytesAsync(targetffn));
#else
					var fileContent = new ByteArrayContent(File.ReadAllBytes(targetffn));
#endif
					multipartContent.Add(fileContent, "file", Path.GetFileName(targetffn));
					//multipartContent.Headers.ContentType = MediaTypeHeaderValue.Parse($"multipart/form-data; boundary={boundary}");
					multipartContent.Headers.ContentType = MediaTypeHeaderValue.Parse($"application/vnd.openxmlformats-officedocument.spreadsheetml.sheet");
					//multipartContent.Headers.Add("boundary", boundary);
					//multipartContent.Headers.ContentDisposition = null;
					/* HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Put, url);
					request.Content = multipartContent;
					request.Headers.Add()
					HttpResponseMessage response = await client.SendAsync(request); */
					HttpResponseMessage response = await client.PutAsync(url, multipartContent);
					response.EnsureSuccessStatusCode();
					//var respstring = response.Content.ReadAsStringAsync();
					//System.Console.WriteLine(respstring);
				}
				catch (Exception e)
				{
					if (logger != null) logger.Debug($"UploadAsync Error: {e.Message}, stack: {e.StackTrace}");
					throw;
				}
			}
		}

		public static async Task UploadPOSTAsync(string url, string targetffn, List<List<string>> formData, QRDTO _info, Logger logger)
		{
			using (HttpClient client = new HttpClient())
			{
				try
				{
					FileStream fstream = new FileStream(targetffn, FileMode.Open, FileAccess.Read, FileShare.Read, 4096, true);
					MultipartFormDataContent multipartContent = new MultipartFormDataContent();
					//multipartContent.Add(new StreamContent(fstream), "file", Path.GetFileName(targetffn));
					//multipartContent.Headers.ContentType = MediaTypeHeaderValue.Parse("multipart/form-data");
					var boundary = $"----QRWORKER{Guid.NewGuid().ToString()}--";
					multipartContent.Headers.ContentType = MediaTypeHeaderValue.Parse($"multipart/form-data; boundary={boundary}");
					multipartContent.Headers.Add("boundary", boundary);
					var fileinfo = new FileInfo(targetffn);
					var range = "bytes=0-" + (fileinfo.Length - 1).ToString();
    				//var fileContent = new ByteArrayContent(await File.ReadAllBytesAsync(targetffn));
#if NETCORE
					var fileContent = new ByteArrayContent(await File.ReadAllBytesAsync(targetffn));
#else
					var fileContent = new ByteArrayContent(File.ReadAllBytes(targetffn));
#endif
					multipartContent.Add(fileContent, "file", Path.GetFileName(targetffn));
					//multipartContent.Add(new StringContent("Content-Range"), range);
                	//multipartContent.Add(new StringContent("Content-Length"), fileinfo.Length.ToString());
					multipartContent.Headers.ContentLength = fileinfo.Length;
					multipartContent.Headers.ContentRange = new ContentRangeHeaderValue(fileinfo.Length);
					multipartContent.Headers.ContentDisposition = new ContentDispositionHeaderValue("form-data");
					multipartContent.Headers.ContentDisposition.Name = "\"file\"";
					multipartContent.Headers.ContentDisposition.FileName = "\"" + Path.GetFileName(targetffn) + "\"";
					if(formData != null) {
						foreach (var fd in formData)
						{
							multipartContent.Add(new StringContent(fd[1]), fd[0]);
						}
					}
					HttpResponseMessage response = await client.PostAsync(url, multipartContent);
					response.EnsureSuccessStatusCode();
					//var respstring = response.Content.ReadAsStringAsync();
					//System.Console.WriteLine(respstring);
				}
				catch (Exception e)
				{
					if (logger != null) logger.Debug($"UploadAsync Error: {e.Message}, stack: {e.StackTrace}");
					throw;
				}
			}
		}

		/* public static System.Windows.Forms.Timer SetTimeout(Action action, int timeout)
		{
			var timer = new System.Windows.Forms.Timer();
			timer.Interval = timeout;
			timer.Tick += delegate (object sender, EventArgs args)
			{
				action();
				timer.Stop();
			};
			timer.Start();
			return timer;
		} */
		public static string schemaSeparator = "<separator name=\"eschema\" />";
		public static string pocoSeparator = "<separator name=\"poco\" />";
		public static Tuple<string, string, string, bool> GetEmbeddedSchema(string content, string schemaffn = "")
		{
			Tuple<string, string, string, bool> ret = null;
			try
			{
				//string separator = "<separator name=\"eschema\" />";
				if (content.Contains(schemaSeparator))
				{
					string[] bodyParts = content.Split(new string[] { schemaSeparator }, StringSplitOptions.None);
					if (bodyParts.Count() > 1 && !string.IsNullOrEmpty(bodyParts[1]))
					{
						string schemaCntnt = bodyParts[1].Trim(new Char[] { '\r', '\n' });
						string bodyNoSchemaCntnt = bodyParts[0].Trim(new Char[] { '\r', '\n' });
						ret = new Tuple<string, string, string, bool>(bodyNoSchemaCntnt, schemaCntnt, null, false);
					}
				}
				else if (content.Contains(pocoSeparator)) 
				{
					string[] bodyParts = content.Split(new string[] { pocoSeparator }, StringSplitOptions.None);
					if (bodyParts.Count() > 1 && !string.IsNullOrEmpty(bodyParts[1]))
					{
						string schemaCntnt = bodyParts[1].Trim(new Char[] { '\r', '\n' });
						string bodyNoSchemaCntnt = bodyParts[0].Trim(new Char[] { '\r', '\n' });
						ret = new Tuple<string, string, string, bool>(bodyNoSchemaCntnt, schemaCntnt, null, true);
					}
				}
				else
				{
					ret = new Tuple<string, string, string, bool>(content, null, null, false);
				}
				if (!string.IsNullOrEmpty(schemaffn) && ret != null && !string.IsNullOrEmpty(ret.Item2))
				{
					File.Delete(schemaffn);
					File.WriteAllText(schemaffn, ret.Item2, Encoding.UTF8);
				}
			}
			catch (Exception e)
			{
				ret = new Tuple<string, string, string, bool>(null, null, e.Message, false);
			}
			return ret;
		}

		public static Dictionary<string, object> getMemoryUsage()
		{
			var dic = new Dictionary<string, object>();
			using (Process proc = Process.GetCurrentProcess())
			{
				proc.Refresh();
				dic.Add("pmu", proc.WorkingSet64 / (1024.0*1024.0)); //in megabytes
				dic.Add("upt", proc.UserProcessorTime );
				dic.Add("ppt", proc.PrivilegedProcessorTime);
				dic.Add("tpt", proc.TotalProcessorTime);
				dic.Add("psm", proc.PagedSystemMemorySize64 / (1024.0*1024.0));
				dic.Add("pms", proc.PagedMemorySize64 / (1024.0*1024.0));

			}
			return dic;
		}

		public static void logMemoryUsage(string prefix)
		{
			try {
				var memory = getMemoryUsage();
				//System.Console.WriteLine($"{prefix} => memory: {memory["mem"]}, GCmemory: {memory["gc"]}");
				Console.WriteLine($"  {prefix} => debug mode:");
				Console.WriteLine($"  Physical memory usage     : {memory["pmu"]}");
				Console.WriteLine($"  User processor time       : {memory["upt"]}");
				//Console.WriteLine($"  Privileged processor time : {memory["ppt"]}");
				Console.WriteLine($"  Total processor time      : {memory["tpt"]}");
				//Console.WriteLine($"  Paged system memory size  : {memory["psm"]}");
				//Console.WriteLine($"  Paged memory size         : {memory["pms"]}");
			}
			catch (Exception ex) {
				System.Console.WriteLine($"logMemoryUsage=>${ex.Message} {ex.StackTrace}");
			}

		}

		public static List<string> extractPaths(string exp, List<string> els)
		{
			exp = exp.Replace("].[", ".");
			string pattern = @"(\[[A-Za-z0-9.]*\])";
			Regex rg = new Regex(pattern);
			MatchCollection matchedlist = rg.Matches(exp);
			for (int count = 0; count < matchedlist.Count; count++)
			{
				var value = matchedlist[count].Value;
				if (value.StartsWith("[")) value = value.TrimStart('[');
				if (value.EndsWith("]")) value = value.TrimEnd(']');
				if (!els.Contains(value)) els.Add(value);
			}
			return els;
		}

		/*public static void SendSentry(string msg, SentryLevel level, QRDTO info, Dictionary<string, string> data)
        {
            SentrySdk.ConfigureScope(scope => {
                scope.SetTag("dbname", info.dbname);
                scope.SetTag("userid", info.requester);
                scope.SetTag("appref", info.appref);
                scope.SetTag("msgkey", info.msgkey);
                scope.SetTag("reqId", info.meta.reqId);

                if (data != null)
                {
                    data.Keys.ToList().ForEach(s => {
                        scope.SetExtra(s, data[s]);
                    });
                }
            });
            SentrySdk.CaptureMessage(msg, level);
        }*/

		public static string PrettyXml(string xml)
		{
			var stringBuilder = new StringBuilder();

			var element = XElement.Parse(xml);

			var settings = new XmlWriterSettings();
			settings.OmitXmlDeclaration = true;
			settings.Indent = true;
			settings.NewLineOnAttributes = true;

			using (var xmlWriter = XmlWriter.Create(stringBuilder, settings))
			{
				element.Save(xmlWriter);
			}

			return stringBuilder.ToString();
		}

		public static async Task UploadPOSTAsCurl(string url, string targetffn, List<List<string>> formData, QRDTO _info, Logger logger)
		{
			logger.Debug($"Sending to minio by curl POST: {url}");
			string curlCommand = "curl -X POST -g ";
			if(formData != null) {
				foreach (var fd in formData)
				{
					//curlCommand = curlCommand + " -F " + fd[0] + "=" + fd[1];
					curlCommand = curlCommand + $" -F \"{fd[0]}={fd[1]}\"";
				}
			}
			curlCommand = curlCommand + $" -F file=\"@{targetffn}\" {url}";

            string result = await Task.Run(() => ExecuteBashCommand(curlCommand));
            logger.Debug($"Curl Result: {result.ToString()}");
			//Console.WriteLine(result);
		}

		public static async Task UploadPUTAsCurl(string url, string targetffn, List<List<string>> formData, QRDTO _info, Logger logger)
		{
			logger.Debug($"Sending to minio by curl PUT: {url}");
			string curlCommand = "curl -X PUT -g ";
			if(formData != null) {
				foreach (var fd in formData)
				{
					//curlCommand = curlCommand + " -F " + fd[0] + "=" + fd[1];
					curlCommand = curlCommand + $" -F \"{fd[0]}={fd[1]}\"";
				}
			}
			curlCommand = curlCommand + $" -F file=\"@{targetffn}\" \"{url}\"";

            string result = await Task.Run(() => ExecuteBashCommand(curlCommand));
            logger.Debug($"Curl Result: {result.ToString()}");
			//Console.WriteLine(result);
		}

		public static string ExecuteBashCommand(string command)
		{
			// according to: https://stackoverflow.com/a/15262019/637142
			// thans to this we will pass everything as one command
			command = command.Replace("\"","\"\"");

			var proc = new Process
			{
				StartInfo = new ProcessStartInfo
				{
					FileName = "/bin/bash",
					//Arguments = "-c \""+ command + "\"",
					Arguments = $"-c \"{command}\"",
					UseShellExecute = false,
					RedirectStandardOutput = true,
					CreateNoWindow = true
				}
			};

			proc.Start();
			proc.WaitForExit();

			return proc.StandardOutput.ReadToEnd();
		}

		/* public static void SendSentry(string msg, SentryLevel level, QSignDTO info, Dictionary<string, string> data)
        {
            SentrySdk.ConfigureScope(scope => {
                scope.SetTag("dbname", info.dbname);
                //scope.SetTag("userid", info.requester);
                //scope.SetTag("appref", info.appref);
                scope.SetTag("msgkey", info.msgkey);
                //scope.SetTag("reqId", info.meta.reqId);

                if (data != null)
                {
                    data.Keys.ToList().ForEach(s => {
                        scope.SetExtra(s, data[s]);
                    });
                }
            });
            SentrySdk.CaptureMessage(msg, level);
        } */

		public static XmlNode mergeNode(XmlNode source, XmlNode target)
        {
            foreach (XmlNode node in source.SelectNodes($"Nodes/JSNode")) {
                string nodeName = node.SelectSingleNode("Name").InnerXml;
				//if (nodeName.Contains("'")) nodeName.Replace("'", @"\'");
                var targetNode = target.SelectSingleNode($"Nodes/JSNode[Name[text()=\"{nodeName}\"]]");
                if (targetNode == null) {
                    XmlNode importedNode = target.OwnerDocument.ImportNode(node, true);
                    target.SelectSingleNode($"Nodes").AppendChild(importedNode);
                    //System.Console.WriteLine(targetNode.InnerXml);
                }
            }
            return target;
        }

		public static Stopwatch startSW()
		{
			var sw = new Stopwatch();
			sw.Start();
			return sw;
		}

		public static string stopSW(Stopwatch sw, bool stop = false, bool reset = false)
		{
			var e = getElapsedStr(sw);
			if (stop) sw.Stop();
			if (reset) sw.Reset();
			return e;
		}

		public static string getElapsedStr(Stopwatch sw) {
			var elapsedSec = "none";
			if (sw != null && sw.IsRunning) {
				elapsedSec = sw.ElapsedMilliseconds < 1000 ?  $"{sw.ElapsedMilliseconds.ToString("0.00")}ms" : $"{sw.Elapsed.TotalSeconds.ToString("0.00")}secs";

			}
			return elapsedSec;
		}

	}
	public class ExtraConf
	{
		public List<string> fonts;
		public bool IsTest;
		public QRTest test { get; set; }

		public ExtraConf()
		{
			fonts = new List<string>();
		}

		public ExtraConf(QRTest test)
		{
			fonts = new List<string>();
			this.IsTest = true;
			this.test = test;
		}
	}
	public static class ArrayExtensions
	{
		public static void Destructure<T>(this T[] items, out T t0)
		{
			t0 = items.Length > 0 ? items[0] : default(T);
		}

		public static void Destructure<T>(this T[] items, out T t0, out T t1)
		{
			t0 = items.Length > 0 ? items[0] : default(T);
			t1 = items.Length > 1 ? items[1] : default(T);
		}
		public static void Destructure<T>(this T[] items, out T t0, out T t1, out T t2)
		{
			t0 = items.Length > 0 ? items[0] : default(T);
			t1 = items.Length > 1 ? items[1] : default(T);
			t2 = items.Length > 2 ? items[2] : default(T);
		}

		public static void Destructure<T>(this T[] items, out T t0, out T t1, out T t2, out T t3)
		{
			t0 = items.Length > 0 ? items[0] : default(T);
			t1 = items.Length > 1 ? items[1] : default(T);
			t2 = items.Length > 2 ? items[2] : default(T);
			t3 = items.Length > 3 ? items[3] : default(T);
		}
		public static void Destructure<T>(this T[] items, out T t0, out T t1, out T t2, out T t3, out T t4)
		{
			t0 = items.Length > 0 ? items[0] : default(T);
			t1 = items.Length > 1 ? items[1] : default(T);
			t2 = items.Length > 2 ? items[2] : default(T);
			t3 = items.Length > 3 ? items[3] : default(T);
			t4 = items.Length > 4 ? items[4] : default(T);
		}

		// .. etc.
	}




}
