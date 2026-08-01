using ICSharpCode.SharpZipLib.Zip;
using Microsoft.Win32;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace ReportLib.Lib
{
    public class QRClient
    {
        private string _dtopackUrl;
        private QRClientOpts _opts;
        private string _tempPath;

        public QRClient(string url)
        {
            this._dtopackUrl = url;

            string assloc = typeof(QRClient).Assembly.Location;
			string appdir = Path.GetDirectoryName(assloc);
            _tempPath = Path.Combine(appdir, "temp");
            if (!Directory.Exists(_tempPath)) Directory.CreateDirectory(_tempPath);

        }

        public async Task GenReport()
        {
            _opts = await GetDTO();
            var qrworker = new QRWorker(_opts.dto);
            Progress<QRProgressReport> progressIndicator = new Progress<QRProgressReport>();
            var progressCount = 1;
            progressIndicator.ProgressChanged += (ss, e) =>
            {
                e.data = null;
                progressCount++;
                var resp = JsonConvert.SerializeObject(e);
                Console.WriteLine(resp);

            };
            qrworker._clientMode = true;
            await qrworker.BuildQR(progressIndicator);
        }

        private async Task<QRClientOpts> GetDTO()
        {
            var opts = new QRClientOpts();
            string fn = "";
            string ffn = "";
            using (var client = new HttpClient())
            {
                var PostTask = await client.PostAsync(_dtopackUrl, new StringContent(""));

                if (!PostTask.IsSuccessStatusCode)
                {
                    System.Console.WriteLine($"Error");
                }
                else 
                {
                    //System.Console.WriteLine("Downloaded");
                    opts.path = Path.Combine(_tempPath, Guid.NewGuid().ToString("n"));
                    if (!Directory.Exists(opts.path)) Directory.CreateDirectory(opts.path);
                    fn = PostTask.Content.Headers.ContentDisposition.FileNameStar;
                    ffn = Path.Combine(opts.path, fn);
                    using (var fs = new FileStream(ffn, FileMode.CreateNew))
                        await PostTask.Content.CopyToAsync(fs);
                }
            }
            if (File.Exists(ffn)) {
                System.Console.WriteLine($"ffn: {ffn}");
                using (ZipInputStream s = new ZipInputStream(File.OpenRead(ffn)))
                {
                    ZipEntry theEntry;
                    while ((theEntry = s.GetNextEntry()) != null)
                    {

                        //Console.WriteLine(theEntry.Name);
                        string directoryName = Path.Combine(opts.path, Path.GetDirectoryName(theEntry.Name));
                        string fileName      = Path.GetFileName(theEntry.Name);
                        string zffn = Path.Combine(directoryName, fileName);

                        // create directory
                        if ( directoryName.Length > 0 )Directory.CreateDirectory(directoryName);

                        if (fileName != String.Empty)
                        {
                            using (FileStream streamWriter = File.Create(zffn))
                            {
                                int size = 2048;
                                byte[] data = new byte[2048];
                                while (true)
                                {
                                    size = s.Read(data, 0, data.Length);
                                    if (size > 0) streamWriter.Write(data, 0, size);
                                    else break;
                                }
                            }
                        }
                    }
                }
            }
            var list = Directory.GetFiles(opts.path);
            var dtoffn = list.Where(ddto => ddto.Contains("qrdto.json")).FirstOrDefault();
            if(File.Exists(dtoffn))
            {
                var dtostr = File.ReadAllText(dtoffn);
                opts.dto = JsonConvert.DeserializeObject<QRDTO>(dtostr);
                System.Console.WriteLine("Read qrdto");

                //data
                
            }
            return opts;
        }

        //private void 
    }
}