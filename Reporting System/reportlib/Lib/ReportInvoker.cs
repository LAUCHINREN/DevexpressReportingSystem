using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using DevExpress.Data.Linq;

namespace ReportLib.Lib
{
	public class Person
	{
		public int anInteger = 1;
		public double aNumber = 3.1415;
		public string aString = "foo";
		public bool aBoolean = true;
		public byte[] aBuffer = new byte[10];
		public object[] anArray = new object[] { 1, "foo" };
		public object anObject = new { a = "foo", b = 12 };
		public object input;
		public int a;
		public string b;
		public bool c;
	}

	public class ReportInvoker
	{
		public async Task<object> Invoke(dynamic input)
		{
			return await Task.Run(() =>
			{
				var accesskey = (string)input.accesskey;
				var name = (string)input.name;
				var data = (string)input.data;
				var exportas = (string)input.exportas;
				var paths = new string[] { @"C:\Devel\Configs\ReportServerEx\", @"C:\Devel\Configs\ReportServerEx\Reports", @"C:\Devel\Configs\ReportServerEx\Output\" };

				//return string.Format("{0} {1} {2} {3}", name, accesskey, exportas, data);
				if (!string.IsNullOrEmpty(accesskey) && Helpers.VerifyAccess2(accesskey))
				{
					var rptbind = new ReportBinder(name, data, paths);
					bool allFlag = exportas == "all";
					//Console.WriteLine("Hello from .NET");
					List<Tuple<string, string>> result = rptbind.GenerateReport(exportas, allFlag);

					return result;
				}
				return null;
			});
		}
	}

	public class Startup
	{
		public async Task<object> Invoke(dynamic input)
		{
			return await Task.Run(() =>
			{
				Person person = new Person();
				person.input = input;
				person.a = input.a;
				person.b = input.b;
				person.c = input.c;
				return person;
			});
		}
	}
}
