using System;
using System.Collections.Generic;
using System.Data;
using DevExpress.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using DevExpress.XtraCharts;
using DevExpress.XtraPrinting;
using DevExpress.XtraReports.UI;
using ICSharpCode.SharpZipLib.Core;
using ICSharpCode.SharpZipLib.GZip;
using ReportLib.Models;
using DevExpress.XtraRichEdit.API.Native;
using DevExpress.XtraReports.Security;
using DevExpress.Data.Filtering;
using ReportLib.Lib.CustomFunctions;
using System.Threading;
using DevExpress.XtraPrinting.Caching;
using System.Runtime.InteropServices;
using System.Collections;
using DevExpress.DataAccess.DataFederation;
using DevExpress.DataAccess.Sql;
using DevExpress.DataAccess.ObjectBinding;
using DevExpress.DataAccess.ConnectionParameters;

namespace ReportLib.Lib
{
    public class ReportGen : IDisposable
    {
        public static Dictionary<string, string> _export = new Dictionary<string, string>()
        {
            {"pdf",".pdf" }, {"excel",".xlsx" }, {"xlsx",".xlsx" }, {"xls",".xls" }, {"csv",".csv" }, {"htm", ".html" }, {"html", ".html" }, {"bmp", ".bmp" }, {"jpg", ".jpg" }, {"png", ".png" }, {"prnx", ".prnx" }
        };
        private Datasource _dsource;
        private List<QRFile> _attachs;
        private List<QRFile> _subrpts;
        private bool _raw;


        //public static void Generate(Datasource dsource, string targetffn, string bodyffn, List<Tuple<string, string>> attachs,string title = "", string export = "pdf")
        [Obsolete("Use GenRptEx instead.")]
        public static string Generate(Datasource dsource, string targetffn, string bodyffn, List<QRFile> attachs, string title = "", string export = "pdf")
        {
            //CriteriaOperator.RegisterCustomFunction(new JoinArrayOfString());
            /*var xtraRpt = new XtraReport();
			xtraRpt.LoadLayout(bodyffn);
			xtraRpt.DataSource = dsource.DS;
			xtraRpt.DataMember = dsource.JsonRoot;

			xtraRpt.CreateDocument();
			var pdfOpts = new PdfExportOptions()
			{
				DocumentOptions = { Title = title },
				//ImageQuality = PdfJpegImageQuality.Medium,
				//ConvertImagesToJpeg = true,
			};
			var xlsxOpts = new XlsxExportOptions(TextExportMode.Value, false,true);
			var xlsOpts = new XlsExportOptions(TextExportMode.Value, false,true,true,true);
			if (export == "xls")
				xtraRpt.ExportToXls(targetffn, xlsOpts);
			else if(export == "xlsx")
				xtraRpt.ExportToXlsx(targetffn, xlsxOpts);
			else
				xtraRpt.ExportToPdf(targetffn, pdfOpts);*/
            //var xtraRptLayout = new XtraReport();

            /*var fontList = new List<string>();
			PrivateFontCollection fontcol = new PrivateFontCollection();
			var fontAttachs = attachs.Where(x => Path.GetExtension(x.Item1).ToLower() == ".ttf");
			foreach (var (fontitem, idx) in fontAttachs.Select((v, i) => (v, i)))//<fn, ffn>
			{
				fontcol.AddFontFile(fontitem.Item2);
				fontList.Add(fontcol.Families[idx].Name);
			}*/

            //var xtraRptBody = new XtraReport();
            var xtraRptBody = new CustomReport();

            var traceSource = Tracer.GetSource("DXperience.Reporting", System.Diagnostics.SourceLevels.Error | System.Diagnostics.SourceLevels.Warning);
            var stream = new MemoryStream();
            var listener = new System.Diagnostics.TextWriterTraceListener(stream);
            traceSource.Listeners.Add(listener);

            ScriptPermissionManager.GlobalInstance = new ScriptPermissionManager(ExecutionMode.Unrestricted);
            //var fontAttachs = attachs.Where(x => Path.GetExtension(x.Item1).ToLower() == ".ttf").ToList();
            var fontAttachs = attachs.Where(x => Path.GetExtension(x.fn).ToLower() == ".ttf").ToList();
            /* foreach (var (fontitem, idx) in fontAttachs.Select((v, i) => (v, i)).ToList())//<fn, ffn>
			{
				xtraRptBody.FontCollection.AddFontFile(fontitem.Item2);
			} */
            xtraRptBody.AddFonts(fontAttachs);



            //xtraRptLayout.LoadLayout(layoutffn);
            //xtraRptBody.LoadLayout(bodyffn);
            xtraRptBody.LoadLayoutFromXml(bodyffn);

            //xtraRptLayout.DataSource = dsource.DS;
            //xtraRptLayout.DataMember = dsource.JsonRoot;
            if (dsource.useJSONDS)
            {
                xtraRptBody.DataSource = dsource.jsonDS;
            }
            else
            {
                xtraRptBody.DataSource = dsource.DS;
                xtraRptBody.DataMember = dsource.JsonRoot;
            }


            //var detailBand = xtraRptLayout.Bands[BandKind.Detail];
            //var detailBandLeaflet = xtraRptLayout.Bands[BandKind.Detail];

            //XRSubreport subreport = (XRSubreport)detailBand.Controls["body"];
            //subreport.ReportSource = xtraRptBody;
            var assemblyVersion = typeof(Startup).Assembly.GetName().Version.ToString();

            xtraRptBody.CreateDocument();
            var pdfOpts = new PdfExportOptions()
            {
                DocumentOptions = { Title = title, Application = $"QRWorker v{assemblyVersion}" },
                NeverEmbeddedFonts = ""
                //ImageQuality = PdfJpegImageQuality.Medium,
                //ConvertImagesToJpeg = true,
            };
            var xlsxOpts = new XlsxExportOptions(TextExportMode.Value, false, true);
            var xlsOpts = new XlsExportOptions(TextExportMode.Value, false, true, true, true, WorkbookColorPaletteCompliance.AdjustColorsToDefaultPalette);
            var htmlOpts = new HtmlExportOptions("UTF-8", title);
            var docxOpts = new DocxExportOptions() { ExportMode = DocxExportMode.SingleFilePageByPage };
            if (export == "xls")
                xtraRptBody.ExportToXls(targetffn, xlsOpts);
            else if (export == "xlsx" || export == "excel")
                xtraRptBody.ExportToXlsx(targetffn, xlsxOpts);
            else if (export == "htm" || export == "html")
                xtraRptBody.ExportToHtml(targetffn, htmlOpts);
            else if (export == "bmp")
                xtraRptBody.ExportToImage(targetffn, new ImageExportOptions(DXImageFormat.Bmp));
            else if (export == "jpg")
                xtraRptBody.ExportToImage(targetffn, new ImageExportOptions(DXImageFormat.Jpeg));
            else if (export == "png")
                xtraRptBody.ExportToImage(targetffn, new ImageExportOptions(DXImageFormat.Png));
            else if (export == "docx")
                xtraRptBody.ExportToDocx(targetffn, docxOpts);
            else if (export == "prnx")
                xtraRptBody.PrintingSystem.SaveDocument(targetffn);
            else
                xtraRptBody.ExportToPdf(targetffn, pdfOpts);

            var tracestr = "";
            if (stream.Length > 0)
            {
                tracestr = Encoding.UTF8.GetString(stream.ToArray());
            }
            traceSource.Listeners.Remove(listener);
            return tracestr;
        }
        //public static void GenerateWithLayout(Datasource dsource, string targetffn, string layoutffn, string bodyffn, List<Tuple<string, string>> attachs, string title = "", string export = "pdf")
        [Obsolete("Use GenRptEx instead.")]
        public static string GenerateWithLayout(Datasource dsource, string targetffn, string layoutffn, string bodyffn, List<QRFile> attachs, string title = "", string export = "pdf")
        {
            //CriteriaOperator.RegisterCustomFunction(new JoinArrayOfString());
            //var xtraRptLayout = new XtraReport();
            //var xtraRptBody = new XtraReport();
            var xtraRptLayout = new CustomReport();
            var xtraRptBody = new CustomReport();

            var traceSource = Tracer.GetSource("DXperience.Reporting", System.Diagnostics.SourceLevels.Error | System.Diagnostics.SourceLevels.Warning);
            var stream = new MemoryStream();
            var listener = new System.Diagnostics.TextWriterTraceListener(stream);
            traceSource.Listeners.Add(listener);

            ScriptPermissionManager.GlobalInstance = new ScriptPermissionManager(ExecutionMode.Unrestricted);
            //var fontAttachs = attachs.Where(x => Path.GetExtension(x.Item1).ToLower() == ".ttf").ToList();
            var fontAttachs = attachs.Where(x => Path.GetExtension(x.fn).ToLower() == ".ttf").ToList();
            /* foreach (var (fontitem, idx) in fontAttachs.Select((v, i) => (v, i)))//<fn, ffn>
			{
				xtraRptBody.FontCollection.AddFontFile(fontitem.Item2);
				xtraRptLayout.FontCollection.AddFontFile(fontitem.Item2);
			} */
            xtraRptBody.AddFonts(fontAttachs);
            xtraRptLayout.AddFonts(fontAttachs);

            //xtraRptLayout.LoadLayout(layoutffn);
            xtraRptLayout.LoadLayoutFromXml(layoutffn);
            //xtraRptBody.LoadLayout(bodyffn);
            xtraRptBody.LoadLayoutFromXml(bodyffn);

            if (dsource.useJSONDS)
            {
                xtraRptLayout.DataSource = dsource.jsonDS;
                xtraRptBody.DataSource = dsource.jsonDS;
            }
            else
            {
                xtraRptLayout.DataSource = dsource.DS;
                xtraRptLayout.DataMember = dsource.JsonRoot;
                xtraRptBody.DataSource = dsource.DS;
                xtraRptBody.DataMember = dsource.JsonRoot;
            }


            XRSubreport subreport = null;


            /*var detailBand = xtraRptLayout.Bands[BandKind.Detail];
			var detailBandLeaflet = xtraRptLayout.Bands[BandKind.Detail];

			subreport = (XRSubreport)detailBand.Controls["body"];
			subreport.ReportSource = xtraRptBody;*/

            /*var fontList = new List<string>();
			PrivateFontCollection fontcol = new PrivateFontCollection();
			var fontAttachs = attachs.Where(x => Path.GetExtension(x.Item1).ToLower() == ".ttf");
			foreach (var (fontitem, idx) in fontAttachs.Select((v, i) => (v, i)))//<fn, ffn>
			{
				fontcol.AddFontFile(fontitem.Item2);
				fontList.Add(fontcol.Families[idx].Name);
			}*/

            try { subreport = xtraRptLayout.FindControl("body", true) as XRSubreport; }
            catch (Exception) { throw; }
            if (subreport != null)
            {
                subreport.ReportSource = xtraRptBody;
            }

            var assemblyVersion = typeof(Startup).Assembly.GetName().Version.ToString();

            xtraRptLayout.CreateDocument();
            var pdfOpts = new PdfExportOptions()
            {
                DocumentOptions = { Title = title, Application = $"QRWorker v{assemblyVersion}" },
                NeverEmbeddedFonts = ""
                //ImageQuality = PdfJpegImageQuality.Medium,
                //ConvertImagesToJpeg = true,
            };
            var xlsxOpts = new XlsxExportOptions(TextExportMode.Value, false, true);
            var xlsOpts = new XlsExportOptions(TextExportMode.Value, false, true, true, true, WorkbookColorPaletteCompliance.AdjustColorsToDefaultPalette);
            var htmlOpts = new HtmlExportOptions("UTF-8", title);
            if (export == "xls")
                xtraRptLayout.ExportToXls(targetffn, xlsOpts);
            else if (export == "xlsx")
                xtraRptLayout.ExportToXlsx(targetffn, xlsxOpts);
            else if (export == "htm" || export == "html")
                xtraRptLayout.ExportToHtml(targetffn, htmlOpts);
            else if (export == "bmp")
                xtraRptLayout.ExportToImage(targetffn, new ImageExportOptions(DXImageFormat.Bmp));
            else if (export == "jpg")
                xtraRptLayout.ExportToImage(targetffn, new ImageExportOptions(DXImageFormat.Jpeg));
            else if (export == "png")
                xtraRptLayout.ExportToImage(targetffn, new ImageExportOptions(DXImageFormat.Png));
            else if (export == "prnx")
                xtraRptLayout.PrintingSystem.SaveDocument(targetffn);
            else
                xtraRptLayout.ExportToPdf(targetffn, pdfOpts);

            var tracestr = "";
            if (stream.Length > 0)
            {
                tracestr = Encoding.UTF8.GetString(stream.ToArray());
            }
            traceSource.Listeners.Remove(listener);
            return tracestr;
        }
        public static string GenerateRaw(Datasource dsource, string targetffn, string bodyffn, List<QRFile> attachs, string title = "", string export = "pdf")
        {
            //CriteriaOperator.RegisterCustomFunction(new JoinArrayOfString());
            /*var xtraRpt = new XtraReport();
			xtraRpt.LoadLayout(bodyffn);
			xtraRpt.DataSource = dsource.DS;
			xtraRpt.DataMember = dsource.JsonRoot;

			xtraRpt.CreateDocument();
			var pdfOpts = new PdfExportOptions()
			{
				DocumentOptions = { Title = title },
				//ImageQuality = PdfJpegImageQuality.Medium,
				//ConvertImagesToJpeg = true,
			};
			var xlsxOpts = new XlsxExportOptions(TextExportMode.Value, false,true);
			var xlsOpts = new XlsExportOptions(TextExportMode.Value, false,true,true,true);
			if (export == "xls")
				xtraRpt.ExportToXls(targetffn, xlsOpts);
			else if(export == "xlsx")
				xtraRpt.ExportToXlsx(targetffn, xlsxOpts);
			else
				xtraRpt.ExportToPdf(targetffn, pdfOpts);*/
            //var xtraRptLayout = new XtraReport();

            /*var fontList = new List<string>();
			PrivateFontCollection fontcol = new PrivateFontCollection();
			var fontAttachs = attachs.Where(x => Path.GetExtension(x.Item1).ToLower() == ".ttf");
			foreach (var (fontitem, idx) in fontAttachs.Select((v, i) => (v, i)))//<fn, ffn>
			{
				fontcol.AddFontFile(fontitem.Item2);
				fontList.Add(fontcol.Families[idx].Name);
			}*/

            var xtraRptBody = new XtraReport();

            var traceSource = Tracer.GetSource("DXperience.Reporting", System.Diagnostics.SourceLevels.Error | System.Diagnostics.SourceLevels.Warning);
            var stream = new MemoryStream();
            var listener = new System.Diagnostics.TextWriterTraceListener(stream);
            traceSource.Listeners.Add(listener);

            // var xtraRptBody = new CustomReport();
            ScriptPermissionManager.GlobalInstance = new ScriptPermissionManager(ExecutionMode.Unrestricted);
            //var fontAttachs = attachs.Where(x => Path.GetExtension(x.Item1).ToLower() == ".ttf").ToList();
            //var fontAttachs = attachs.Where(x => Path.GetExtension(x.fn).ToLower() == ".ttf").ToList();
            /* foreach (var (fontitem, idx) in fontAttachs.Select((v, i) => (v, i)).ToList())//<fn, ffn>
			{
				xtraRptBody.FontCollection.AddFontFile(fontitem.Item2);
			} */
            //xtraRptBody.AddFonts(fontAttachs);



            //xtraRptLayout.LoadLayout(layoutffn);
            //xtraRptBody.LoadLayout(bodyffn);
            xtraRptBody.LoadLayoutFromXml(bodyffn);

            //xtraRptLayout.DataSource = dsource.DS;
            //xtraRptLayout.DataMember = dsource.JsonRoot;
            if (dsource.useJSONDS)
            {
                xtraRptBody.DataSource = dsource.jsonDS;

            }
            else
            {
                xtraRptBody.DataSource = dsource.DS;
                xtraRptBody.DataMember = dsource.JsonRoot;

            }


            //var detailBand = xtraRptLayout.Bands[BandKind.Detail];
            //var detailBandLeaflet = xtraRptLayout.Bands[BandKind.Detail];

            //XRSubreport subreport = (XRSubreport)detailBand.Controls["body"];
            //subreport.ReportSource = xtraRptBody;
            var assemblyVersion = typeof(Startup).Assembly.GetName().Version.ToString();

            xtraRptBody.CreateDocument();
            var pdfOpts = new PdfExportOptions()
            {
                DocumentOptions = { Title = title, Application = $"QRWorker v{assemblyVersion}" },
                NeverEmbeddedFonts = ""
                //ImageQuality = PdfJpegImageQuality.Medium,
                //ConvertImagesToJpeg = true,
            };
            var xlsxOpts = new XlsxExportOptions(TextExportMode.Value, false, true);
            var xlsOpts = new XlsExportOptions(TextExportMode.Value, false, true, true, true, WorkbookColorPaletteCompliance.AdjustColorsToDefaultPalette);
            var htmlOpts = new HtmlExportOptions("UTF-8", title);
            if (export == "xls")
                xtraRptBody.ExportToXls(targetffn, xlsOpts);
            else if (export == "xlsx" || export == "excel")
                xtraRptBody.ExportToXlsx(targetffn, xlsxOpts);
            else if (export == "htm" || export == "html")
                xtraRptBody.ExportToHtml(targetffn, htmlOpts);
            else if (export == "bmp")
                xtraRptBody.ExportToImage(targetffn, new ImageExportOptions(DXImageFormat.Bmp));
            else if (export == "jpg")
                xtraRptBody.ExportToImage(targetffn, new ImageExportOptions(DXImageFormat.Jpeg));
            else if (export == "png")
                xtraRptBody.ExportToImage(targetffn, new ImageExportOptions(DXImageFormat.Png));
            else if (export == "prnx")
                xtraRptBody.PrintingSystem.SaveDocument(targetffn);
            else
                xtraRptBody.ExportToPdf(targetffn, pdfOpts);

            var tracestr = "";
            if (stream.Length > 0)
            {
                tracestr = Encoding.UTF8.GetString(stream.ToArray());
            }
            traceSource.Listeners.Remove(listener);
            return tracestr;
        }

        public static void GenerateForDataSet(DataSet ds, string targetffn, string layoutffn, ProlineRequest req, string export = "pdf")
        {
            var title = req.RptTitle;
            var unzipLayoutffn = Utils.UnGZip(layoutffn);
            var unzipList = new List<string>() { unzipLayoutffn };
            using (XtraReport xtraRpt = new XtraReport())
            {
                xtraRpt.LoadLayout(unzipLayoutffn);
                xtraRpt.DataSource = ds;
                //xtraRpt.DataMember = "DET";
                //xtraRpt.DataMember = "Detail";
                //xtraRpt.DataMember = ds.Tables[0].TableName;

                foreach (XRSubreport cc in xtraRpt.AllControls<XRSubreport>())
                {
                    var srid = cc.ReportSourceUrl.Substring(cc.ReportSourceUrl.LastIndexOf("\\", StringComparison.Ordinal));
                    var subffn = Path.Combine(Path.GetDirectoryName(layoutffn) ?? "", srid);
                    if (!string.IsNullOrEmpty(srid) && !string.IsNullOrEmpty(subffn))
                    {
                        var subqr = new XtraReport();
                        var unzip_subffn = Utils.UnGZip(subffn);
                        unzipList.Add(unzip_subffn);
                        subqr.LoadLayout(unzip_subffn);
                        subqr.DataSource = ds;
                        cc.ReportSource = subqr;
                    }
                }

                xtraRpt.CreateDocument();

                var pdfOpts = new PdfExportOptions()
                {
                    DocumentOptions = { Title = title },
                    //ImageQuality = PdfJpegImageQuality.Medium,
                    //ConvertImagesToJpeg = true,
                };
                var xlsxOpts = new XlsxExportOptions(TextExportMode.Value, false, true);
                var xlsOpts = new XlsExportOptions(TextExportMode.Value, false, true, true, true, WorkbookColorPaletteCompliance.AdjustColorsToDefaultPalette);

                if (!string.IsNullOrEmpty(req.TemplateId))
                {
                    var tplffn = Path.Combine(Path.GetDirectoryName(layoutffn) ?? "", req.TemplateId);
                    var unzip_tplffn = Utils.UnGZip(tplffn);
                    unzipList.Add(unzip_tplffn);
                    var tplqr = new XtraReport();
                    tplqr.LoadLayout(unzip_tplffn);
                    tplqr.DataSource = ds;
                    var detailband = tplqr.Bands[BandKind.Detail];

                    XRSubreport sub = (XRSubreport)detailband.Controls["body"];
                    sub.ReportSource = xtraRpt;

                    if (export == "xls")
                        tplqr.ExportToXls(targetffn, xlsOpts);
                    else if (export == "xlsx")
                        tplqr.ExportToXlsx(targetffn, xlsxOpts);
                    else
                        tplqr.ExportToPdf(targetffn, pdfOpts);
                }
                else
                {
                    if (export == "xls")
                        xtraRpt.ExportToXls(targetffn, xlsOpts);
                    else if (export == "xlsx")
                        xtraRpt.ExportToXlsx(targetffn, xlsxOpts);
                    else
                        xtraRpt.ExportToPdf(targetffn, pdfOpts);
                }

            }
            unzipList.ForEach(s => File.Delete(s));
        }

        public Datasource Dsource { get => _dsource; set => _dsource = value; }
        public List<QRFile> Attachs { get => _attachs; set => _attachs = value; }
        public List<QRFile> Subrpts { get => _subrpts; set => _subrpts = value; }
        public bool Raw { get => _raw; set => _raw = value; }

        public CustomReport XtraRptBody { get; set; }
        public CustomReport XtraRptLayout { get; set; }

        //public string GenRpt(string targetffn, string bodyffn, string title = "", string export = "pdf")
        [Obsolete("Use GenRptEx instead.")]
        public string GenRpt(string targetffn, string bodyffn, QRDocOpts docOpts, string export = "pdf")
        {
            //CriteriaOperator.RegisterCustomFunction(new JoinArrayOfString());
            //var xtraRptBody = new CustomReport();
            XtraRptBody = new CustomReport();

            var traceSource = Tracer.GetSource("DXperience.Reporting", System.Diagnostics.SourceLevels.Error | System.Diagnostics.SourceLevels.Warning);
            var stream = new MemoryStream();
            var listener = new System.Diagnostics.TextWriterTraceListener(stream);
            traceSource.Listeners.Add(listener);

            ScriptPermissionManager.GlobalInstance = new ScriptPermissionManager(ExecutionMode.Unrestricted);
            if (!_raw)
            {
                //var fontAttachs = attachs.Where(x => Path.GetExtension(x.Item1).ToLower() == ".ttf").ToList();
                var fontAttachs = _attachs?.Where(x => Path.GetExtension(x.fn).ToLower() == ".ttf").ToList() ?? new List<QRFile>();
                /* foreach (var (fontitem, idx) in fontAttachs.Select((v, i) => (v, i)).ToList())//<fn, ffn>
				{
					xtraRptBody.FontCollection.AddFontFile(fontitem.Item2);
				} */
                XtraRptBody.AddFonts(fontAttachs);
            }

            //xtraRptLayout.LoadLayout(layoutffn);
            //xtraRptBody.LoadLayout(bodyffn);
            XtraRptBody.LoadLayoutFromXml(bodyffn);

            //if got subreports for body
            if (_subrpts != null && _subrpts.Count > 0)
            {
                List<XRSubreport> srpts = XtraRptBody.AllControls<XRSubreport>().ToList();
                foreach (XRSubreport srpt in srpts)
                {
                    string oriffn = srpt.ReportSourceUrl;
                    string orifn = !string.IsNullOrEmpty(oriffn) ? Path.GetFileName(oriffn) : "";
                    if (!string.IsNullOrEmpty(orifn))
                    {
                        QRFile realSrpt = _subrpts.FirstOrDefault(ss => ss.fn == orifn);
                        if (realSrpt != null)
                            srpt.ReportSourceUrl = realSrpt.ffn;
                    }
                }
            }

            //xtraRptLayout.DataSource = dsource.DS;
            //xtraRptLayout.DataMember = dsource.JsonRoot;
            if (_dsource.useJSONDS)
            {
                XtraRptBody.DataSource = _dsource.jsonDS;
            }
            else
            {
                XtraRptBody.DataSource = _dsource.DS;
                XtraRptBody.DataMember = _dsource.JsonRoot;
            }


            //var detailBand = xtraRptLayout.Bands[BandKind.Detail];
            //var detailBandLeaflet = xtraRptLayout.Bands[BandKind.Detail];

            //XRSubreport subreport = (XRSubreport)detailBand.Controls["body"];
            //subreport.ReportSource = xtraRptBody;
            var assemblyName = typeof(Startup).Assembly.GetName().Name;
            var assemblyVersion = typeof(Startup).Assembly.GetName().Version.ToString();

            XtraRptBody.CreateDocument();
            var pdfOpts = new PdfExportOptions()
            {
                DocumentOptions = { Title = docOpts.title, Application = docOpts.m4ver, Producer = docOpts.qrver, Author = docOpts.author },
                //application m4 ver
                //producer qrd/qrworker ver
                //author requester
                NeverEmbeddedFonts = ""
                //ImageQuality = PdfJpegImageQuality.Medium,
                //ConvertImagesToJpeg = true,
            };
            var xlsxOpts = new XlsxExportOptions(TextExportMode.Value, false, true);
            var xlsOpts = new XlsExportOptions(TextExportMode.Value, false, true, true, true, WorkbookColorPaletteCompliance.AdjustColorsToDefaultPalette);
            var htmlOpts = new HtmlExportOptions("UTF-8", docOpts.title) { EmbedImagesInHTML = true, ExportMode = HtmlExportMode.SingleFile, InlineCss = true, TableLayout = true, ExportWatermarks = true };
            if (!string.IsNullOrEmpty(targetffn))
            {
                if (export == "xls")
                    XtraRptBody.ExportToXls(targetffn, xlsOpts);
                else if (export == "xlsx" || export == "excel")
                    XtraRptBody.ExportToXlsx(targetffn, xlsxOpts);
                else if (export == "htm" || export == "html")
                    XtraRptBody.ExportToHtml(targetffn, htmlOpts);
                else if (export == "bmp")
                    XtraRptBody.ExportToImage(targetffn, new ImageExportOptions(DXImageFormat.Bmp));
                else if (export == "jpg")
                    XtraRptBody.ExportToImage(targetffn, new ImageExportOptions(DXImageFormat.Jpeg));
                else if (export == "png")
                    XtraRptBody.ExportToImage(targetffn, new ImageExportOptions(DXImageFormat.Png));
                else if (export == "prnx")
                    XtraRptBody.PrintingSystem.SaveDocument(targetffn);
                else
                    XtraRptBody.ExportToPdf(targetffn, pdfOpts);
            }

            var tracestr = "";
            if (stream.Length > 0)
            {
                tracestr = Encoding.UTF8.GetString(stream.ToArray());
            }
            traceSource.Listeners.Remove(listener);

            //XtraRptBody.Dispose();

            return tracestr;
        }

        //public string GenRptWithLetterhead(string targetffn, string layoutffn, string bodyffn, string title = "", string export = "pdf")
        [Obsolete("Use GenRptEx instead.")]
        public string GenRptWithLetterhead(string targetffn, string layoutffn, string bodyffn, QRDocOpts docOpts, string export = "pdf")
        {
            //CriteriaOperator.RegisterCustomFunction(new JoinArrayOfString());
            //var xtraRptLayout = new CustomReport();
            XtraRptLayout = new CustomReport();
            //var xtraRptBody = new CustomReport();
            XtraRptBody = new CustomReport();

            var traceSource = Tracer.GetSource("DXperience.Reporting", System.Diagnostics.SourceLevels.Error | System.Diagnostics.SourceLevels.Warning);
            var stream = new MemoryStream();
            var listener = new System.Diagnostics.TextWriterTraceListener(stream);
            traceSource.Listeners.Add(listener);

            ScriptPermissionManager.GlobalInstance = new ScriptPermissionManager(ExecutionMode.Unrestricted);
            if (!_raw)
            {
                //var fontAttachs = attachs.Where(x => Path.GetExtension(x.Item1).ToLower() == ".ttf").ToList();
                var fontAttachs = _attachs.Where(x => Path.GetExtension(x.fn).ToLower() == ".ttf").ToList();
                /* foreach (var (fontitem, idx) in fontAttachs.Select((v, i) => (v, i)))//<fn, ffn>
				{
					xtraRptBody.FontCollection.AddFontFile(fontitem.Item2);
					xtraRptLayout.FontCollection.AddFontFile(fontitem.Item2);
				} */
                XtraRptBody.AddFonts(fontAttachs);
                XtraRptLayout.AddFonts(fontAttachs);
            }

            //xtraRptLayout.LoadLayout(layoutffn);
            XtraRptLayout.LoadLayoutFromXml(layoutffn);
            //xtraRptBody.LoadLayout(bodyffn);
            XtraRptBody.LoadLayoutFromXml(bodyffn);

            //if got subreports for body
            if (_subrpts != null && _subrpts.Count > 0)
            {
                List<XRSubreport> srpts = XtraRptBody.AllControls<XRSubreport>().ToList();
                foreach (XRSubreport srpt in srpts)
                {
                    string oriffn = srpt.ReportSourceUrl;
                    string orifn = !string.IsNullOrEmpty(oriffn) ? Path.GetFileName(oriffn) : "";
                    if (!string.IsNullOrEmpty(orifn))
                    {
                        QRFile realSrpt = _subrpts.FirstOrDefault(ss => ss.fn == orifn);
                        if (realSrpt != null)
                            srpt.ReportSourceUrl = realSrpt.ffn;
                    }
                }
            }

            if (_dsource.useJSONDS)
            {
                XtraRptLayout.DataSource = _dsource.jsonDS;
                XtraRptBody.DataSource = _dsource.jsonDS;
            }
            else
            {
                XtraRptLayout.DataSource = _dsource.DS;
                XtraRptLayout.DataMember = _dsource.JsonRoot;
                XtraRptBody.DataSource = _dsource.DS;
                XtraRptBody.DataMember = _dsource.JsonRoot;
            }


            XRSubreport subreport = null;


            /*var detailBand = xtraRptLayout.Bands[BandKind.Detail];
			var detailBandLeaflet = xtraRptLayout.Bands[BandKind.Detail];

			subreport = (XRSubreport)detailBand.Controls["body"];
			subreport.ReportSource = xtraRptBody;*/

            /*var fontList = new List<string>();
			PrivateFontCollection fontcol = new PrivateFontCollection();
			var fontAttachs = attachs.Where(x => Path.GetExtension(x.Item1).ToLower() == ".ttf");
			foreach (var (fontitem, idx) in fontAttachs.Select((v, i) => (v, i)))//<fn, ffn>
			{
				fontcol.AddFontFile(fontitem.Item2);
				fontList.Add(fontcol.Families[idx].Name);
			}*/

            try { subreport = XtraRptLayout.FindControl("body", true) as XRSubreport; }
            catch (Exception) { throw; }
            if (subreport != null)
            {
                subreport.ReportSource = XtraRptBody;
            }

            var assemblyVersion = typeof(Startup).Assembly.GetName().Version.ToString();

            XtraRptLayout.CreateDocument();
            var pdfOpts = new PdfExportOptions()
            {
                DocumentOptions = { Title = docOpts.title, Application = docOpts.m4ver, Producer = docOpts.qrver, Author = docOpts.author },
                NeverEmbeddedFonts = ""
                //ImageQuality = PdfJpegImageQuality.Medium,
                //ConvertImagesToJpeg = true,
            };
            var xlsxOpts = new XlsxExportOptions(TextExportMode.Value, false, true);
            var xlsOpts = new XlsExportOptions(TextExportMode.Value, false, true, true, true, WorkbookColorPaletteCompliance.AdjustColorsToDefaultPalette);
            var htmlOpts = new HtmlExportOptions("UTF-8", docOpts.title) { EmbedImagesInHTML = true, ExportMode = HtmlExportMode.SingleFile, InlineCss = true, TableLayout = true, ExportWatermarks = true };
            if (!string.IsNullOrEmpty(targetffn))
            {
                if (export == "xls")
                    XtraRptLayout.ExportToXls(targetffn, xlsOpts);
                else if (export == "xlsx")
                    XtraRptLayout.ExportToXlsx(targetffn, xlsxOpts);
                else if (export == "htm" || export == "html")
                    XtraRptLayout.ExportToHtml(targetffn, htmlOpts);
                else if (export == "bmp")
                    XtraRptLayout.ExportToImage(targetffn, new ImageExportOptions(DXImageFormat.Bmp));
                else if (export == "jpg")
                    XtraRptLayout.ExportToImage(targetffn, new ImageExportOptions(DXImageFormat.Jpeg));
                else if (export == "png")
                    XtraRptLayout.ExportToImage(targetffn, new ImageExportOptions(DXImageFormat.Png));
                else if (export == "prnx")
                    XtraRptLayout.PrintingSystem.SaveDocument(targetffn);
                else
                    XtraRptLayout.ExportToPdf(targetffn, pdfOpts);
            }

            var tracestr = "";
            if (stream.Length > 0)
            {
                tracestr = Encoding.UTF8.GetString(stream.ToArray());
            }
            traceSource.Listeners.Remove(listener);

            //XtraRptBody.Dispose();
            //XtraRptLayout.Dispose();
            return tracestr;
        }

        //public string GenRptEx(string targetffn, string layoutffn, string bodyffn, string title = "", string export = "pdf")
        public async Task<string> GenRptEx(string targetffn, string layoutffn, string bodyffn, QRDocOpts docOpts, CancellationToken ct, string export = "pdf")
        {
            if (docOpts.debug) Utils.logMemoryUsage("GEN01");
            XtraRptLayout = new CustomReport();
            XtraRptBody = new CustomReport();
            var isLttrhead = !string.IsNullOrEmpty(layoutffn);

            /* var refl = new ProgressReflector();
			refl.PositionChanged += (sndr, evnt) => {
				System.Console.WriteLine($"reflector position changed");
			};
			XtraRptBody.PrintingSystem.ProgressReflector = refl; */

            System.Diagnostics.TraceSource traceSource = null;
            System.Diagnostics.TextWriterTraceListener listener = null;
            var stream = new MemoryStream();

            if (docOpts.debug)
            {
                traceSource = Tracer.GetSource("DXperience.Reporting", System.Diagnostics.SourceLevels.Error | System.Diagnostics.SourceLevels.Warning);
                listener = new System.Diagnostics.TextWriterTraceListener(stream);
                traceSource.Listeners.Add(listener);
                if (docOpts.debug) Utils.logMemoryUsage("GEN02");
            }

            ScriptPermissionManager.GlobalInstance = new ScriptPermissionManager(ExecutionMode.Unrestricted);
            if (!_raw)
            {
                var fontAttachs = _attachs?.Where(x => Path.GetExtension(x.fn).ToLower() == ".ttf").ToList();
                if (fontAttachs?.Count() > 0)
                {
                    XtraRptBody.AddFonts(fontAttachs);
                    if (isLttrhead) XtraRptLayout.AddFonts(fontAttachs);

                }
            }

            if (isLttrhead) XtraRptLayout.LoadLayoutFromXml(layoutffn);
            XtraRptBody.LoadLayoutFromXml(bodyffn);
            if (docOpts.debug) Utils.logMemoryUsage("GEN03");

            //if got subreports for body
            if (_subrpts != null && _subrpts.Count > 0)
            {
                List<XRSubreport> srpts = XtraRptBody.AllControls<XRSubreport>().ToList();
                foreach (XRSubreport srpt in srpts)
                {
                    string oriffn = srpt.ReportSourceUrl;
                    string orifn = !string.IsNullOrEmpty(oriffn) ? Path.GetFileName(oriffn) : "";
                    if (!string.IsNullOrEmpty(orifn))
                    {
                        QRFile realSrpt = _subrpts.FirstOrDefault(ss => ss.fn == orifn);
                        if (realSrpt != null)
                            srpt.ReportSourceUrl = realSrpt.ffn;
                    }
                }
            }
            if (docOpts.debug) Utils.logMemoryUsage("GEN04");

            if (isLttrhead)
            {
                try
                {
                    //subreport = XtraRptLayout.FindControl("body", true) as XRSubreport;
                    /* for (int i = 0; i < XtraRptLayout.Bands.Count; i++)
					{
						var band = XtraRptLayout.Bands[i];
						System.Console.WriteLine($"band {band.GetType()}");
						if (band is ReportHeaderBand || band is PageHeaderBand || band is PageFooterBand || band is ReportFooterBand)
						{
							//var rptHeadBand = (ReportHeaderBand)band;
							if (band is ReportHeaderBand && XtraRptBody.Bands.Any(b => b is ReportHeaderBand))
							{	
								XtraRptBody.Bands.RemoveAt(XtraRptBody.Bands.ToList().FindIndex(b => b is ReportHeaderBand));
								System.Console.WriteLine($"Add ReportHeaderBand");
							}
							if (band is PageHeaderBand && XtraRptBody.Bands.Any(b => b is PageHeaderBand))
							{	
								XtraRptBody.Bands.RemoveAt(XtraRptBody.Bands.ToList().FindIndex(b => b is PageHeaderBand));
								System.Console.WriteLine($"Add PageHeaderBand");
							}
							if (band is PageFooterBand && XtraRptBody.Bands.Any(b => b is PageFooterBand))
							{	
								XtraRptBody.Bands.RemoveAt(XtraRptBody.Bands.ToList().FindIndex(b => b is PageFooterBand));
								System.Console.WriteLine($"Add PageFooterBand");
							}
							if (band is ReportFooterBand && XtraRptBody.Bands.Any(b => b is ReportFooterBand))
							{	
								XtraRptBody.Bands.RemoveAt(XtraRptBody.Bands.ToList().FindIndex(b => b is ReportFooterBand));
								System.Console.WriteLine($"Add ReportFooterBand");
							}
							XtraRptBody.Bands.Add(band);
						}
					} */

                    //ReportHeaderBand
                    var rptHeadBand = XtraRptLayout.Bands.FirstOrDefault(b => b is ReportHeaderBand);
                    if (rptHeadBand != null)
                    {
                        if (XtraRptBody.Bands.Any(b => b is ReportHeaderBand))
                            XtraRptBody.Bands.RemoveAt(XtraRptBody.Bands.ToList().FindIndex(b => b is ReportHeaderBand));
                        if (rptHeadBand.Controls.Count > 0) RenameControls(rptHeadBand.Controls, "lth");
                        XtraRptBody.Bands.Add(rptHeadBand);
                    }

                    //PageHeaderBand
                    var pgHeadBand = XtraRptLayout.Bands.FirstOrDefault(b => b is PageHeaderBand);
                    if (pgHeadBand != null)
                    {
                        if (XtraRptBody.Bands.Any(b => b is PageHeaderBand))
                            XtraRptBody.Bands.RemoveAt(XtraRptBody.Bands.ToList().FindIndex(b => b is PageHeaderBand));
                        if (pgHeadBand.Controls.Count > 0) RenameControls(pgHeadBand.Controls, "lth");
                        XtraRptBody.Bands.Add(pgHeadBand);
                    }

                    //PageFooterBand
                    var pgFootBand = XtraRptLayout.Bands.FirstOrDefault(b => b is PageFooterBand);
                    if (pgFootBand != null)
                    {
                        if (XtraRptBody.Bands.Any(b => b is PageFooterBand))
                            XtraRptBody.Bands.RemoveAt(XtraRptBody.Bands.ToList().FindIndex(b => b is PageFooterBand));
                        if (pgFootBand.Controls.Count > 0) RenameControls(pgFootBand.Controls, "lth");
                        XtraRptBody.Bands.Add(pgFootBand);
                    }

                    //ReportFooterBand
                    var rptFootBand = XtraRptLayout.Bands.FirstOrDefault(b => b is ReportFooterBand);
                    if (rptFootBand != null)
                    {
                        if (XtraRptBody.Bands.Any(b => b is ReportFooterBand))
                            XtraRptBody.Bands.RemoveAt(XtraRptBody.Bands.ToList().FindIndex(b => b is ReportFooterBand));
                        if (rptFootBand.Controls.Count > 0) RenameControls(rptFootBand.Controls, "lth");
                        XtraRptBody.Bands.Add(rptFootBand);
                    }

                }
                catch (Exception) { throw; }
            }
            if (docOpts.debug) Utils.logMemoryUsage("GEN05");

            if (_dsource.useJSONDS)
            {
                // possible _dsource.jsonDS is null?
                XtraRptBody.DataSource = _dsource.jsonDS;
            }
            else
            {
                XtraRptBody.DataSource = _dsource.DS;
                XtraRptBody.DataMember = _dsource.JsonRoot;
            }

            var assemblyVersion = typeof(Startup).Assembly.GetName().Version.ToString();

            if (XtraRptBody.Parameters.Count > 0 && Dsource != null)
            {
                DataHelpers.PopulateParamsEx(XtraRptBody.Parameters, Dsource);
                XtraRptBody.RequestParameters = false;
            }

#if NETCORE
			//object engine = new DevExpress.CrossPlatform.Printing.DrawingEngine.PangoCrossPlatformEngine();
			//DevExpress.XtraReports.Native.CrossPlatform.CrossPlatformCustomEngineHelper.RegisterCustomEngine(XtraRptBody, engine);
			//DevExpress.Printing.CrossPlatform.CustomEngineHelper.RegisterCustomDrawingEngine(typeof(DevExpress.CrossPlatform.Printing.DrawingEngine.PangoCrossPlatformEngine));
			if(!RuntimeInformation.IsOSPlatform(OSPlatform.Windows)) {
				DevExpress.Printing.CrossPlatform.CustomEngineHelper.RegisterCustomDrawingEngine(typeof(DevExpress.CrossPlatform.Printing.DrawingEngine.PangoCrossPlatformEngine));
			}
#endif

            var pdfOpts = new PdfExportOptions()
            {
                DocumentOptions = { Title = docOpts.title, Application = docOpts.m4ver, Producer = docOpts.qrver, Author = docOpts.author },
                NeverEmbeddedFonts = ""
                //ImageQuality = PdfJpegImageQuality.Medium,
                //ConvertImagesToJpeg = true,
            };
            var csvOpts = new CsvExportOptions(",", Encoding.UTF8, TextExportMode.Text);
            var xlsxOpts = new XlsxExportOptions(TextExportMode.Value, false, true);
            var xlsOpts = new XlsExportOptions(TextExportMode.Value, false, true, true, true, WorkbookColorPaletteCompliance.AdjustColorsToDefaultPalette);
            var htmlOpts = new HtmlExportOptions("UTF-8", docOpts.title) { EmbedImagesInHTML = true, ExportMode = HtmlExportMode.SingleFile, InlineCss = true, TableLayout = true, ExportWatermarks = true };

            if (!string.IsNullOrEmpty(docOpts.locale)) XtraRptBody.ApplyLocalization(docOpts.locale);
            if (export == "pdf") docOpts.useCaching = false;
            if (docOpts.isPreview)
            {
                await XtraRptBody.CreateDocumentAsync(ct);
                return "";
            }
            if (!docOpts.useCaching)
            {
                if (docOpts.debug) Utils.logMemoryUsage("GEN06");
                if (export == "pdf")
                {
                    new PdfStreamingExporter(XtraRptBody, true).Export(targetffn, pdfOpts);
                }
                else
                {
                    await XtraRptBody.CreateDocumentAsync(ct);
                    if (!string.IsNullOrEmpty(targetffn))
                    {
                        if (export == "xls")
                            XtraRptBody.ExportToXls(targetffn, xlsOpts);
                        else if (export == "xlsx")
                            XtraRptBody.ExportToXlsx(targetffn, xlsxOpts);
                        else if (export == "csv")
                            XtraRptBody.ExportToCsv(targetffn, csvOpts);
                        else if (export == "htm" || export == "html")
                            XtraRptBody.ExportToHtml(targetffn, htmlOpts);
                        else if (export == "bmp")
                            XtraRptBody.ExportToImage(targetffn, new ImageExportOptions(DXImageFormat.Bmp));
                        else if (export == "jpg")
                            XtraRptBody.ExportToImage(targetffn, new ImageExportOptions(DXImageFormat.Jpeg));
                        else if (export == "png")
                            XtraRptBody.ExportToImage(targetffn, new ImageExportOptions(DXImageFormat.Png));
                        else if (export == "prnx")
                            XtraRptBody.PrintingSystem.SaveDocument(targetffn);
                        else
                            XtraRptBody.ExportToPdf(targetffn, pdfOpts);
                    }

                }
            }
            else
            {
                if (docOpts.debug) Utils.logMemoryUsage("GEN07");
                var fDSpath = Path.Combine(Path.GetDirectoryName(targetffn), "fds");
                var storage = new FileDocumentStorage(fDSpath);
                var cachedReportSource = new CachedReportSource(XtraRptBody, storage);
                await cachedReportSource.CreateDocumentAsync();

                if (!string.IsNullOrEmpty(targetffn))
                {
                    if (export == "xls")
                        cachedReportSource.PrintingSystem.ExportToXls(targetffn, xlsOpts);
                    else if (export == "xlsx")
                        cachedReportSource.PrintingSystem.ExportToXlsx(targetffn, xlsxOpts);
                    else if (export == "csv")
                        cachedReportSource.PrintingSystem.ExportToCsv(targetffn, csvOpts);
                    else if (export == "htm" || export == "html")
                        cachedReportSource.PrintingSystem.ExportToHtml(targetffn, htmlOpts);
                    else if (export == "bmp")
                        cachedReportSource.PrintingSystem.ExportToImage(targetffn, new ImageExportOptions(DXImageFormat.Bmp));
                    else if (export == "jpg")
                        cachedReportSource.PrintingSystem.ExportToImage(targetffn, new ImageExportOptions(DXImageFormat.Jpeg));
                    else if (export == "png")
                        cachedReportSource.PrintingSystem.ExportToImage(targetffn, new ImageExportOptions(DXImageFormat.Png));
                    else if (export == "prnx")
                        cachedReportSource.PrintingSystem.SaveDocument(targetffn);
                    else
                        cachedReportSource.PrintingSystem.ExportToPdf(targetffn, pdfOpts);
                }
                cachedReportSource.Dispose();
            }

            if (docOpts.debug) Utils.logMemoryUsage("GEN08");

            var tracestr = "";
            if (docOpts.debug && traceSource != null && listener != null)
            {
                if (stream.Length > 0)
                {
                    tracestr = Encoding.UTF8.GetString(stream.ToArray());
                }
                if (traceSource != null && listener != null)
                {
                    traceSource.Listeners.Remove(listener);
                    listener.Dispose();
                }
            }

            //XtraRptBody.PrintingSystem.ResetProgressReflector();

            if (docOpts.debug) Utils.logMemoryUsage("GEN09");

            return tracestr;
        }

        public ArrayList alist;
        public object list;



        public async Task<string> GenRptPoco(string targetffn, string layoutffn, string bodyffn, QRDocOpts docOpts, CancellationToken ct, string export = "pdf")
        {
            if (docOpts.debug) Utils.logMemoryUsage("GEN01");
            XtraRptLayout = new CustomReport();
            XtraRptBody = new CustomReport();
            var isLttrhead = !string.IsNullOrEmpty(layoutffn);

            /* var refl = new ProgressReflector();
			refl.PositionChanged += (sndr, evnt) => {
				System.Console.WriteLine($"reflector position changed");
			};
			XtraRptBody.PrintingSystem.ProgressReflector = refl; */

            System.Diagnostics.TraceSource traceSource = null;
            System.Diagnostics.TextWriterTraceListener listener = null;
            var stream = new MemoryStream();

            if (docOpts.debug)
            {
                traceSource = Tracer.GetSource("DXperience.Reporting", System.Diagnostics.SourceLevels.Error | System.Diagnostics.SourceLevels.Warning);
                listener = new System.Diagnostics.TextWriterTraceListener(stream);
                traceSource.Listeners.Add(listener);
                if (docOpts.debug) Utils.logMemoryUsage("GEN02");
            }

            ScriptPermissionManager.GlobalInstance = new ScriptPermissionManager(ExecutionMode.Unrestricted);
            if (!_raw)
            {
                var fontAttachs = _attachs.Where(x => Path.GetExtension(x.fn).ToLower() == ".ttf").ToList();
                XtraRptBody.AddFonts(fontAttachs);
                if (isLttrhead) XtraRptLayout.AddFonts(fontAttachs);
            }

            if (isLttrhead) XtraRptLayout.LoadLayoutFromXml(layoutffn);
            XtraRptBody.LoadLayoutFromXml(bodyffn);
            if (docOpts.debug) Utils.logMemoryUsage("GEN03");

            //if got subreports for body
            if (_subrpts != null && _subrpts.Count > 0)
            {
                List<XRSubreport> srpts = XtraRptBody.AllControls<XRSubreport>().ToList();
                foreach (XRSubreport srpt in srpts)
                {
                    string oriffn = srpt.ReportSourceUrl;
                    string orifn = !string.IsNullOrEmpty(oriffn) ? Path.GetFileName(oriffn) : "";
                    if (!string.IsNullOrEmpty(orifn))
                    {
                        QRFile realSrpt = _subrpts.FirstOrDefault(ss => ss.fn == orifn);
                        if (realSrpt != null)
                            srpt.ReportSourceUrl = realSrpt.ffn;
                    }
                }
            }
            if (docOpts.debug) Utils.logMemoryUsage("GEN04");

            if (isLttrhead)
            {
                try
                {
                    //subreport = XtraRptLayout.FindControl("body", true) as XRSubreport;
                    /* for (int i = 0; i < XtraRptLayout.Bands.Count; i++)
					{
						var band = XtraRptLayout.Bands[i];
						System.Console.WriteLine($"band {band.GetType()}");
						if (band is ReportHeaderBand || band is PageHeaderBand || band is PageFooterBand || band is ReportFooterBand)
						{
							//var rptHeadBand = (ReportHeaderBand)band;
							if (band is ReportHeaderBand && XtraRptBody.Bands.Any(b => b is ReportHeaderBand))
							{	
								XtraRptBody.Bands.RemoveAt(XtraRptBody.Bands.ToList().FindIndex(b => b is ReportHeaderBand));
								System.Console.WriteLine($"Add ReportHeaderBand");
							}
							if (band is PageHeaderBand && XtraRptBody.Bands.Any(b => b is PageHeaderBand))
							{	
								XtraRptBody.Bands.RemoveAt(XtraRptBody.Bands.ToList().FindIndex(b => b is PageHeaderBand));
								System.Console.WriteLine($"Add PageHeaderBand");
							}
							if (band is PageFooterBand && XtraRptBody.Bands.Any(b => b is PageFooterBand))
							{	
								XtraRptBody.Bands.RemoveAt(XtraRptBody.Bands.ToList().FindIndex(b => b is PageFooterBand));
								System.Console.WriteLine($"Add PageFooterBand");
							}
							if (band is ReportFooterBand && XtraRptBody.Bands.Any(b => b is ReportFooterBand))
							{	
								XtraRptBody.Bands.RemoveAt(XtraRptBody.Bands.ToList().FindIndex(b => b is ReportFooterBand));
								System.Console.WriteLine($"Add ReportFooterBand");
							}
							XtraRptBody.Bands.Add(band);
						}
					} */

                    //ReportHeaderBand
                    var rptHeadBand = XtraRptLayout.Bands.FirstOrDefault(b => b is ReportHeaderBand);
                    if (rptHeadBand != null)
                    {
                        if (XtraRptBody.Bands.Any(b => b is ReportHeaderBand))
                            XtraRptBody.Bands.RemoveAt(XtraRptBody.Bands.ToList().FindIndex(b => b is ReportHeaderBand));
                        if (rptHeadBand.Controls.Count > 0) RenameControls(rptHeadBand.Controls, "lth");
                        XtraRptBody.Bands.Add(rptHeadBand);
                    }

                    //PageHeaderBand
                    var pgHeadBand = XtraRptLayout.Bands.FirstOrDefault(b => b is PageHeaderBand);
                    if (pgHeadBand != null)
                    {
                        if (XtraRptBody.Bands.Any(b => b is PageHeaderBand))
                            XtraRptBody.Bands.RemoveAt(XtraRptBody.Bands.ToList().FindIndex(b => b is PageHeaderBand));
                        if (pgHeadBand.Controls.Count > 0) RenameControls(pgHeadBand.Controls, "lth");
                        XtraRptBody.Bands.Add(pgHeadBand);
                    }

                    //PageFooterBand
                    var pgFootBand = XtraRptLayout.Bands.FirstOrDefault(b => b is PageFooterBand);
                    if (pgFootBand != null)
                    {
                        if (XtraRptBody.Bands.Any(b => b is PageFooterBand))
                            XtraRptBody.Bands.RemoveAt(XtraRptBody.Bands.ToList().FindIndex(b => b is PageFooterBand));
                        if (pgFootBand.Controls.Count > 0) RenameControls(pgFootBand.Controls, "lth");
                        XtraRptBody.Bands.Add(pgFootBand);
                    }

                    //ReportFooterBand
                    var rptFootBand = XtraRptLayout.Bands.FirstOrDefault(b => b is ReportFooterBand);
                    if (rptFootBand != null)
                    {
                        if (XtraRptBody.Bands.Any(b => b is ReportFooterBand))
                            XtraRptBody.Bands.RemoveAt(XtraRptBody.Bands.ToList().FindIndex(b => b is ReportFooterBand));
                        if (rptFootBand.Controls.Count > 0) RenameControls(rptFootBand.Controls, "lth");
                        XtraRptBody.Bands.Add(rptFootBand);
                    }

                }
                catch (Exception) { throw; }
            }
            if (docOpts.debug) Utils.logMemoryUsage("GEN05");

            if (docOpts.direct != null)
            {
                try
                {
                    /*var fd = new FederationDataSource();
					Source sqlSource = new Source(sqlDS.Name, sqlDS, "body");
					Source obSource = new Source(obDS.Name, obDS, "data");
					*//* var qq = sqlSource.From().SelectAllColumns().Build("body")
							.UnionAll(obSource.From().SelectAll().Build("data"))
							.Build("data"); *//*
					var qq1 = obSource.From().SelectAll().Build("data");
					var qq2 = sqlSource.From().SelectAll().Build("body");
					fd.Queries.Add(qq1);
					fd.Queries.Add(qq2);
					fd.RebuildResultSchema();
					XtraRptBody.DataSource = fd;*/
                    //var (sqlDS, obDS) = await GetDataSources(list, docOpts.direct);
                    var dsRes = await GetDataSources(list, docOpts.direct);
                    var sqlDS = dsRes.Item1;
                    var obDS = dsRes.Item2;
                    var fd = await GetFederationDataSource(sqlDS, obDS);
                    XtraRptBody.DataSource = fd;

                }
                catch (Exception fdEx)
                {
                    System.Console.WriteLine(fdEx.Message);
                }
            }
            else if (docOpts.parquet != null)
            {
                try
                {

                    var dsRes = await GetDataSources(list, null);
                    var obDS = dsRes.Item2;
                    var fd = await GetFederationDataSource(docOpts.parquet, obDS);
                    XtraRptBody.DataSource = fd;

                }
                catch (Exception fdEx)
                {
                    System.Console.WriteLine(fdEx.Message);
                }
            }
            else
            {
                if (alist != null) XtraRptBody.DataSource = alist;
                if (list != null) XtraRptBody.DataSource = list;

            }

            var assemblyVersion = typeof(Startup).Assembly.GetName().Version.ToString();

            if (XtraRptBody.Parameters.Count > 0 && docOpts.jobj != null)
            {
                DataHelpers.PopulateParamsEx(XtraRptBody.Parameters, docOpts.jobj);
                XtraRptBody.RequestParameters = false;
            }

#if NETCORE
			//object engine = new DevExpress.CrossPlatform.Printing.DrawingEngine.PangoCrossPlatformEngine();
			//DevExpress.XtraReports.Native.CrossPlatform.CrossPlatformCustomEngineHelper.RegisterCustomEngine(XtraRptBody, engine);
			//DevExpress.Printing.CrossPlatform.CustomEngineHelper.RegisterCustomDrawingEngine(typeof(DevExpress.CrossPlatform.Printing.DrawingEngine.PangoCrossPlatformEngine));
			if(!RuntimeInformation.IsOSPlatform(OSPlatform.Windows)) {
				DevExpress.Printing.CrossPlatform.CustomEngineHelper.RegisterCustomDrawingEngine(typeof(DevExpress.CrossPlatform.Printing.DrawingEngine.PangoCrossPlatformEngine));
			}
#endif

            var pdfOpts = new PdfExportOptions()
            {
                DocumentOptions = { Title = docOpts.title, Application = docOpts.m4ver, Producer = docOpts.qrver, Author = docOpts.author },
                NeverEmbeddedFonts = ""
                //ImageQuality = PdfJpegImageQuality.Medium,
                //ConvertImagesToJpeg = true,
            };
            var csvOpts = new CsvExportOptions(",", Encoding.UTF8, TextExportMode.Text);
            var xlsxOpts = new XlsxExportOptions(TextExportMode.Value, false, true);
            var xlsOpts = new XlsExportOptions(TextExportMode.Value, false, true, true, true, WorkbookColorPaletteCompliance.AdjustColorsToDefaultPalette);
            var htmlOpts = new HtmlExportOptions("UTF-8", docOpts.title) { EmbedImagesInHTML = true, ExportMode = HtmlExportMode.SingleFile, InlineCss = true, TableLayout = true, ExportWatermarks = true };

            if (!string.IsNullOrEmpty(docOpts.locale)) XtraRptBody.ApplyLocalization(docOpts.locale);
            if (export == "pdf") docOpts.useCaching = false;
            if (docOpts.isPreview)
            {
                await XtraRptBody.CreateDocumentAsync(ct);
                return "";
            }
            if (!docOpts.useCaching)
            {
                if (docOpts.debug) Utils.logMemoryUsage("GEN06");
                if (export == "pdf")
                {
                    new PdfStreamingExporter(XtraRptBody, true).Export(targetffn, pdfOpts);
                }
                else
                {
                    await XtraRptBody.CreateDocumentAsync(ct);
                    if (!string.IsNullOrEmpty(targetffn))
                    {
                        if (export == "xls")
                            XtraRptBody.ExportToXls(targetffn, xlsOpts);
                        else if (export == "xlsx")
                            XtraRptBody.ExportToXlsx(targetffn, xlsxOpts);
                        else if (export == "csv")
                            XtraRptBody.ExportToCsv(targetffn, csvOpts);
                        else if (export == "htm" || export == "html")
                            XtraRptBody.ExportToHtml(targetffn, htmlOpts);
                        else if (export == "bmp")
                            XtraRptBody.ExportToImage(targetffn, new ImageExportOptions(DXImageFormat.Bmp));
                        else if (export == "jpg")
                            XtraRptBody.ExportToImage(targetffn, new ImageExportOptions(DXImageFormat.Jpeg));
                        else if (export == "png")
                            XtraRptBody.ExportToImage(targetffn, new ImageExportOptions(DXImageFormat.Png));
                        else if (export == "prnx")
                            XtraRptBody.PrintingSystem.SaveDocument(targetffn);
                        else
                            XtraRptBody.ExportToPdf(targetffn, pdfOpts);
                    }

                }
            }
            else
            {
                if (docOpts.debug) Utils.logMemoryUsage("GEN07");
                var fDSpath = Path.Combine(Path.GetDirectoryName(targetffn), "fds");
                var storage = new FileDocumentStorage(fDSpath);
                var cachedReportSource = new CachedReportSource(XtraRptBody, storage);
                await cachedReportSource.CreateDocumentAsync();

                if (!string.IsNullOrEmpty(targetffn))
                {
                    if (export == "xls")
                        cachedReportSource.PrintingSystem.ExportToXls(targetffn, xlsOpts);
                    else if (export == "xlsx")
                        cachedReportSource.PrintingSystem.ExportToXlsx(targetffn, xlsxOpts);
                    else if (export == "csv")
                        cachedReportSource.PrintingSystem.ExportToCsv(targetffn, csvOpts);
                    else if (export == "htm" || export == "html")
                        cachedReportSource.PrintingSystem.ExportToHtml(targetffn, htmlOpts);
                    else if (export == "bmp")
                        cachedReportSource.PrintingSystem.ExportToImage(targetffn, new ImageExportOptions(DXImageFormat.Bmp));
                    else if (export == "jpg")
                        cachedReportSource.PrintingSystem.ExportToImage(targetffn, new ImageExportOptions(DXImageFormat.Jpeg));
                    else if (export == "png")
                        cachedReportSource.PrintingSystem.ExportToImage(targetffn, new ImageExportOptions(DXImageFormat.Png));
                    else if (export == "prnx")
                        cachedReportSource.PrintingSystem.SaveDocument(targetffn);
                    else
                        cachedReportSource.PrintingSystem.ExportToPdf(targetffn, pdfOpts);
                }
                cachedReportSource.Dispose();
            }

            if (docOpts.debug) Utils.logMemoryUsage("GEN08");

            var tracestr = "";
            if (docOpts.debug && traceSource != null && listener != null)
            {
                if (stream.Length > 0)
                {
                    tracestr = Encoding.UTF8.GetString(stream.ToArray());
                }
                if (traceSource != null && listener != null)
                {
                    traceSource.Listeners.Remove(listener);
                    listener.Dispose();
                }
            }
            stream.Dispose();
            stream = null;

            //XtraRptBody.PrintingSystem.ResetProgressReflector();

            if (docOpts.debug) Utils.logMemoryUsage("GEN09");

            return tracestr;
        }


        public DataSet set;
        //internal SqlDataSource sqlDS;
        //internal ObjectDataSource obDS;

        public static async Task<Tuple<SqlDataSource, ObjectDataSource>> GetDataSources(object data, QRDirect direct)
        {
            await Task.Yield();
            SqlDataSource sqlDS = null;
            if (direct != null)
            {
                //create sqlDataSource
                var conn = direct.conn;
                var pgConnParam = new PostgreSqlConnectionParameters()
                {
                    ServerName = conn.host,
                    PortNumber = conn.port,
                    UserName = conn.user,
                    Password = conn.pass,
                    DatabaseName = conn.db
                };
                sqlDS = new SqlDataSource(pgConnParam) { Name = "body" };
                var query = new CustomSqlQuery("body", direct.sql);
                sqlDS.ValidateCustomSqlQuery += (a, b) =>
                {
                    b.Valid = true;
                };
                sqlDS.Queries.Add(query);
                sqlDS.RebuildResultSchema();

            }

            //create objectDataSource
            var obDS = new ObjectDataSource() { Name = "data", DataSource = data };
            obDS.RebuildResultSchema();
            obDS.Fill();

            return new Tuple<SqlDataSource, ObjectDataSource>(sqlDS, obDS);
        }

        public static async Task<FederationDataSource> GetFederationDataSource(SqlDataSource sqlDS, ObjectDataSource obDS)
        {
            await Task.Yield();
            var fd = new FederationDataSource() { Name = "M4Data" };

            //add to federationDS
            Source sqlSource = new Source(sqlDS.Name, sqlDS, "body");
            Source obSource = new Source(obDS.Name, obDS, "data");

            //var qq1 = obSource.From().SelectAll().Build("data");
            var qq1 = obSource.From().SelectAllColumns().Build("head");
            //var qq2 = sqlSource.From().SelectAll().Build("body");
            var qq2 = sqlSource.From().SelectAllColumns().Build("body");

            fd.Queries.AddRange(new[] { qq1, qq2 });
            fd.RebuildResultSchema();


            return fd;
        }

        public static async Task<FederationDataSource> GetFederationDataSource(DataSet ds, ObjectDataSource obDS)
        {
            await Task.Yield();
            var fd = new FederationDataSource() { Name = "M4Data" };

            //add to federationDS
            Source sqlSource = new Source("body", ds, "body");
            Source obSource = new Source(obDS.Name, obDS, "data");

            //var qq1 = obSource.From().SelectAll().Build("data");
            var qq1 = obSource.From().SelectAllColumns().Build("head");
            //var qq2 = sqlSource.From().SelectAll().Build("body");
            var qq2 = sqlSource.From().SelectAllColumns().Build("body");

            fd.Queries.AddRange(new[] { qq1, qq2 });
            fd.RebuildResultSchema();


            return fd;
        }

        public void Dispose()
        {
            XtraRptBody?.Dispose();
            XtraRptLayout?.Dispose();
            GC.SuppressFinalize(this);
        }

        public void RenameControls(XRControlCollection controls, string prefix)
        {
            foreach (XRControl item in controls)
            {
                if (!item.Name.StartsWith(prefix, StringComparison.Ordinal))
                    item.Name = $"{prefix}_{item.Name}";
                if (item.Controls.Count > 0)
                    RenameControls(item.Controls, prefix);
            }
        }
    }
}
