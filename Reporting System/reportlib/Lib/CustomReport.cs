using System.Collections.Generic;
using System.Data;
using System.Linq;
using DevExpress.XtraReports.UI;
using DevExpress.Drawing;

namespace ReportLib.Lib
{
	public class CustomReport : XtraReport
    {
        private readonly List<QRFile> _fontFiles = new List<QRFile>();
        public CustomReport()
        {
			//this.LoadLayoutFromXml(@"E:\devel\Reports\service report\Report1.repx");
        }

        //public void AddFonts(List<Tuple<string, string>> fonts) { //<fn, ffn>
        public void AddFonts(List<QRFile> fonts)
        {
            _fontFiles.AddRange(fonts);

            // For each font file, create DXFont safely
            var styles = new List<XRControlStyle>();

            foreach (var f in fonts)
            {
                // Example: Extract font name from file name
                var fontName = System.IO.Path.GetFileNameWithoutExtension(f.ffn);

                // Create DXFont (uses Skia cross-platform, no GDI+)
                var dxFont = new DXFont(fontName, 12f, DXFontStyle.Regular);

                // Add style to XtraReport stylesheet
                var style = new XRControlStyle()
                {
                    Name = $"{fontName}_Style",
                    Font = dxFont
                };

                styles.Add(style);
            }

            this.StyleSheet.AddRange(styles.ToArray());
        }

    }
}
