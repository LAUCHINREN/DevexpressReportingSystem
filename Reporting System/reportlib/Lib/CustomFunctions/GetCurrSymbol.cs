using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using DevExpress.Data.Filtering;
using DevExpress.XtraReports.Expressions;
using Newtonsoft.Json.Linq;

namespace ReportLib.Lib.CustomFunctions
{
	public class GetCurrencySymbol : ReportCustomFunctionOperatorBase
	{
		public override string Name => "CurrSymbol";

		public override string FunctionCategory => "Custom";

		public override string Description => "Get currency symbol";

		public override int MinOperandCount => 1;

		public override int MaxOperandCount => 2;

		public override object Evaluate(params object[] operands)
		{

			string currcode = operands.Count() > 0 && operands[0] != null ? (string)(operands[0]) : "";
			var result = currcode;
			try
			{
				var ISOCurrenciesToACultureMap = DecimalExtension.ISOCurrenciesToACultureMap;
				CultureInfo culture = ISOCurrenciesToACultureMap.ContainsKey(currcode) ? ISOCurrenciesToACultureMap[currcode] : null;
				if (culture != null)
				{
					result = culture.NumberFormat.CurrencySymbol;
				}
				else {
					Console.WriteLine($"[FormatCurrency] Culture not found: {currcode}");
				}
			}
			catch (Exception ex)
			{
				Console.WriteLine($"FormatCurrency Error {ex.Message} {ex.StackTrace}");
			}

			return result;
		}

		public override Type ResultType(params Type[] operands)
		{
			return typeof(string);
		}


	}

	

}
