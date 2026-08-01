/* using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using DevExpress.Data.Filtering;
using DevExpress.XtraReports.Expressions;
using Newtonsoft.Json.Linq;
using Humanizer;

namespace ReportLib.Lib.CustomFunctions
{
	public class NumberToText : ReportCustomFunctionOperatorBase
	{
		public override string Name => "Num2Text";

		public override string FunctionCategory => "Custom";

		public override string Description => "Convert number to human readable text";

		public override int MinOperandCount => 1;

		public override int MaxOperandCount => 2;

		public override object Evaluate(params object[] operands)
		{

			
			var result = 0.ToWords();
			try
			{
				int value = 0;
				string locale = null;
				if (operands.Count() > 0 && operands[0] != null){
					value = Convert.ToInt32(operands[0]);
				}
				if (operands.Count() > 1 && operands[1] != null) locale = (string)operands[1];
				result = value.ToWords();
				if (!string.IsNullOrEmpty(locale)) {
					var culture = CultureInfo.GetCultureInfo(locale);
					result = value.ToWords(culture);
				}
			}
			catch (Exception ex)
			{
				Console.WriteLine($"NumberToText Error {ex.Message} {ex.StackTrace}");
			}

			return result;
		}

		public override Type ResultType(params Type[] operands)
		{
			return typeof(string);
		}


	}

}
 */