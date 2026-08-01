using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ReportLib.Models
{
	public class ProlineRequest
	{
		public string @type { get; set; }
		public int Id { get; set; }
		public int DocId { get; set; }

		public int RptId { get; set; }
		public int OGID { get; set; }
		public DateTime? PrintDT { get; set; }
		public DateTime? DateFrom { get; set; }
		public DateTime? DateTo { get; set; }
		public int? AccMth { get; set; }

		public int? FrAcc { get; set; }
		public int? ToAcc { get; set; }
		public string AccType { get; set; }
		public int? ContractType { get; set; }

		public string RptName { get; set; }
		public string TemplateId { get; set; }
		public string RptTitle { get; set; }

	}

	public class ProlineResponse
	{
		public string status { get; set; }
		public string error { get; set; }
		public string logs { get; set; }
		public string File { get; set; }
	}
	public class ProlineToken
	{
		public int AccId { get; set; }
		public string UserName { get; set; }
		public string Password { get; set; }
		public string DBToken { get; set; }
		public string LogInTime { get; set; }//25 Jun 2012 10:58 AM
	}
	public class ProlineCommand
	{
		public string DB { get; set; }
		public string CMD { get; set; }
		public int PDF { get; set; }
		public int DEBUG { get; set; }
		public string TOKEN { get; set; }

	}

	public class ProlineDocumentCommand : ProlineCommand
	{
		public int DocID { get; set; }
		public int ID { get; set; }
		public int SetNo { get; set; }
		public int OptNo { get; set; }

	}

	public class ProlineReportCommand : ProlineCommand
	{
		public int RptID { get; set; }
		public int OGID { get; set; }
		public string PrintDT { get; set; }
		public string DateFrom { get; set; }
		public string DateTo { get; set; }
		public int? AccMth { get; set; }

		public int? FrAcc { get; set; }
		public int? ToAcc { get; set; }
		public string AccType { get; set; }
		public int? ContractType { get; set; }
	}
}
