using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;

namespace ReportLib.Models
{
	public class Access
	{
		public string name { get; set; }
		public string accesskey { get; set; }

		public Access()
		{
		}
	}

	public class ReportRequest
	{
		public string data { get; set; }
		public string name { get; set; }
		public string accesskey { get; set; }

		public ReportRequest()
		{
		}

		public ReportRequest(JObject j)
		{
			name = j["name"].ToString();
			accesskey = j["accesskey"].ToString();
			data = j["data"].ToString();
		}
	}


}
