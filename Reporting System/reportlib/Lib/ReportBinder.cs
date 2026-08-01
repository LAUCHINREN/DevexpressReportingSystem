using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Configuration;
using System.IO;
using DevExpress.XtraPrinting;
using DevExpress.XtraReports.UI;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace ReportLib.Lib
{
	public class ReportBinder
	{
		public string RptName { get; set; }
		public string Json { get; set; }
		public string BasePath { get; set; }
		public string RptBasePath { get; set; }
		public string RptPath { get; set; }
		public string OutputPath { get; set; }

		public List<string> OutTypeList { get; set; }

		public Dictionary<string, string> exts; 

		public ReportBinder()
		{
			
		}

		public ReportBinder(string rptName, string json, string[] paths)
		{
			InitReportBinder(rptName, json, paths);
		}

		public void InitReportBinder(string rptName, string json, string[] paths)
		{
			/*BasePath = ConfigurationManager.AppSettings["path"];
			RptBasePath = ConfigurationManager.AppSettings["rptpath"];
			OutputPath = ConfigurationManager.AppSettings["outputpath"];*/
			BasePath = paths[0];
			RptBasePath = paths[1];
			OutputPath = paths[2];
			RptName = rptName;
			RptPath = Path.Combine(RptBasePath, RptName);

			Json = json;

			exts = new Dictionary<string, string>()
			{
				{"pdf", ".pdf"},{"rtf", ".rtf"},{"html", ".html"},{"mht", ".mht"},{"xlsx", ".xlsx"}
			};
			OutTypeList = new List<string>(exts.Keys);

			if (!Directory.Exists(OutputPath)) Directory.CreateDirectory(OutputPath);
		}

		public List<Tuple<string, string>> GenerateReport(string exportType, bool all = false) //PDF,PNG,RTF,HTML,MHT
		{
			//var retval = new List<string>();
			var retval = new List<Tuple<string, string>>();//url,path
			string curdir = Environment.CurrentDirectory;
			Environment.CurrentDirectory = RptPath;

			long epochTicks = new DateTime(1970, 1, 1).Ticks;
			long unixTime = ((DateTime.UtcNow.Ticks - epochTicks) / TimeSpan.TicksPerSecond);
			//var outPath = Path.Combine(OutputPath, RptName + "-" + unixTime);
			var outPath = Path.Combine(OutputPath, RptName);
			if (!Directory.Exists(outPath)) Directory.CreateDirectory(outPath);
			//parse data
			var datasource = new Datasource(Json);

			//parse rptdef
			var rptDefPath = Path.Combine(RptPath, "report.json");
			var rptDefJson = File.ReadAllText(rptDefPath);
			var rptDefFull = JsonConvert.DeserializeObject<dynamic>(rptDefJson);
			var rptDesc = rptDefFull["desc"].ToString();
			var rptSeparately = (bool)rptDefFull["separately"];
			JArray rptDef = (JArray)rptDefFull["rpts"];

			var rptList = new Dictionary<string,XtraReport>();
			//generate reports
			foreach (JObject def in rptDef)
			{
				var rptTplBodyfn = def["repx"].ToString();
				var rptTplBodyffn = Path.Combine(RptPath, rptTplBodyfn);
				var rptTplLayoutfn = def.Properties().Select(p => p.Name).Contains("layout") ? def["layout"].ToString() : "";
				var rptTplLayoutffn = rptTplLayoutfn;
				var rptHasLayout = false;
				if (!string.IsNullOrEmpty(rptTplLayoutfn))
				{
					rptTplLayoutffn = Path.Combine(RptPath, rptTplLayoutfn);
					rptHasLayout = true;
				}
				var rptEnable = def["enable"].Value<bool>();
				if (File.Exists(rptTplBodyffn) && rptEnable)
				{
					var xtraRpt = new XtraReport();
					xtraRpt.LoadLayout(rptTplBodyffn);
					xtraRpt.DataSource = datasource.DS;
					xtraRpt.DataMember = datasource.JsonRoot;
					if (rptHasLayout)
					{
						var xtraRptLayout = new XtraReport();
						xtraRptLayout.LoadLayout(rptTplLayoutffn);
						xtraRptLayout.DataSource = datasource.DS;
						xtraRptLayout.DataMember = datasource.JsonRoot;

						/*var detailBand = xtraRptLayout.Bands[BandKind.Detail];
						XRSubreport subreport = (XRSubreport)detailBand.Controls["body"];
						subreport.ReportSource = xtraRpt;*/
						XRSubreport subreport = null;
						try { subreport = xtraRptLayout.FindControl("body", true) as XRSubreport; }
						catch (Exception) { throw ; }
						if (subreport != null)
						{
							subreport.ReportSource = xtraRpt;
						}

						//Console.WriteLine("5.3:" + rptTplBodyffn);
						xtraRptLayout.CreateDocument();
						//Console.WriteLine("5.4");
						rptList.Add(Path.GetFileNameWithoutExtension(rptTplBodyfn),xtraRptLayout);

					}
					else
					{
						xtraRpt.CreateDocument();
						rptList.Add(Path.GetFileNameWithoutExtension(rptTplBodyfn),xtraRpt);
					}
				}

			}
			//setup export types
			//var urlTpl = "/getreport/{0}/{1}";
			var urlTpl2 = "/getreport/{0}/{1}/{2}";
			var validExportType = new List<string>() {exportType.ToLower()};
			if (all)
			{
				validExportType = OutTypeList.ToList();
			}
			//print compilation or separately
			if (rptSeparately)
			{
				foreach (KeyValuePair<string,XtraReport> rptpair in rptList)
				{
					var rpt = rptpair.Value;
					var rptname2 = rptpair.Key;
					rptname2 = rptname2 + "-" + unixTime;
					foreach (var outtype in validExportType)
					{
						if (rpt != null)
						{
							var outExt = exts[outtype];
							var outfn = rptname2 + outExt;
							var outffn = Path.Combine(outPath, outfn);
							var count = 1;
							while (File.Exists(outffn))
							{
								outfn = rptname2+"-"+count + outExt;
								outffn = Path.Combine(outPath, outfn);
								count++;
							}
							retval.Add(new Tuple<string, string>(string.Format(urlTpl2, RptName, rptname2, outtype), outffn));
							rpt.PrintingSystem.ContinuousPageNumbering = true;
							DoExport(rpt, rptname2, outtype, outffn);
							
						}
					}
					retval.Add(new Tuple<string, string>(string.Format(urlTpl2, RptName, rptname2, "all"),""));	

				}
			}
			else
			{
				//compile reports
				XtraReport masterRpt = null;
				foreach (KeyValuePair<string, XtraReport> rptpair in rptList)
				{
					var rpt = rptpair.Value;
					if (masterRpt == null)
					{
						masterRpt = rpt;
					}
					else
					{
						masterRpt.Pages.AddRange(rpt.Pages);
					}
				}
				var rptname2 = RptName;
				rptname2 = rptname2 + "-" + unixTime;
				foreach (var outtype in validExportType)
				{
					if (masterRpt != null)
					{
						var outExt = exts[outtype];
						var outfn = rptname2 + outExt;
						var outffn = Path.Combine(outPath, outfn);
						var count = 1;
						while (File.Exists(outffn))
						{
							outfn = rptname2 + "-" + count + outExt;
							outffn = Path.Combine(outPath, outfn);
							count++;
						}
						retval.Add(new Tuple<string, string>(string.Format(urlTpl2, RptName, rptname2, outtype),outffn));
						masterRpt.PrintingSystem.ContinuousPageNumbering = true;
						DoExport(masterRpt, RptName, outtype, outffn);
					}
				
				}
				retval.Add(new Tuple<string, string>(string.Format(urlTpl2, RptName, rptname2, "all"),""));	
			}

			Environment.CurrentDirectory = curdir;
			//export report
			return retval;
		}

		private static void DoExport(XtraReport rpt, string rptName, string outtype, string outffn)
		{
			switch (outtype)
			{
				case "pdf":
					var pdfOpts = new PdfExportOptions()
					{
						DocumentOptions = { Title = rptName },
						//ImageQuality = PdfJpegImageQuality.Medium,
						//ConvertImagesToJpeg = true,
					};
					rpt.ExportToPdf(outffn, pdfOpts);
					break;
				case "rtf":
					RtfExportOptions rtfOpts = new RtfExportOptions()
					{
						ExportMode = RtfExportMode.SingleFilePageByPage,
					};
					rpt.ExportToRtf(outffn, rtfOpts);
					break;
				case "html":
					HtmlExportOptions htmlOpts = new HtmlExportOptions()
					{
						Title = rptName,
						ExportMode = HtmlExportMode.SingleFilePageByPage,
						EmbedImagesInHTML = true,
					};
					rpt.ExportToHtml(outffn, htmlOpts);
					break;
				case "mht":
					MhtExportOptions mhtOpts = new MhtExportOptions()
					{
						Title = rptName,
						ExportMode = HtmlExportMode.SingleFilePageByPage,
						EmbedImagesInHTML = true,
					};
					rpt.ExportToMht(outffn, mhtOpts);
					break;
				case "xlsx":

					XlsxExportOptions xlsxOpts = new XlsxExportOptions()
					{
						ExportMode = XlsxExportMode.SingleFilePageByPage,
						ExportHyperlinks = true,

					};
					rpt.ExportToXlsx(outffn, xlsxOpts);
					break;
			}
		}
	}
}
