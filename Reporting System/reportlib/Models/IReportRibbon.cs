using ReportLib.Lib;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ReportLib.Models
{
	public interface IReportRibbon
	{
	}
	public interface IReportStd
	{
        ReportGroup currRptDef { get; set; }
		ReportItem currRptSel { get; set; }
		Datasource Source { get; set; }
        Version Version { get; }

		bool UseJsonDS { get; }
		string AppPath { get; }
    }
}
