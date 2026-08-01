using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ReportLib.Models
{
	public class ReportItem
	{
		public string repx { get; set; }
		public string layout { get; set; }
		public bool enable { get; set; }

		public bool usejsonds { get; set; }
		public bool useOldTableNames { get; set; }
		public override string ToString()
		{
			return repx;
		}
	}

	public class ReportGroup
	{

		public string desc { get; set; }
		public bool separately { get; set; }
		public List<ReportItem> rpts { get; set; }
		public List<string> layouts { get; set; }

		public string letterhead { get; set; }
		public Dictionary<string, object> options { get; set; }
		public bool isDateOffset { get; set; }
		//public bool useOldTableNames { get; set; }
		public string attachLocation { get; set; }
		public bool useExpMethod;

		public ReportGroup()
		{
			desc = "";
			rpts = new List<ReportItem>();
			layouts = new List<string>();
			options=new Dictionary<string, object>();
		}
	}

	public class ReportResponse
	{
		public string url { get; set; }
	}
}
