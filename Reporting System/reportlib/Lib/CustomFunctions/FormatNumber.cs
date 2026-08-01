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
	public class FormatNumber : ReportCustomFunctionOperatorBase
	{
		public override string Name => "FormatNumber";

		public override string FunctionCategory => "Custom";

		public override string Description => "Format number by decimal places";

		public override int MinOperandCount => 2;

		public override int MaxOperandCount => 2;

		private static Action<object> CW = x => Console.WriteLine(x.ToString());

		public override object Evaluate(params object[] operands)
		{

			double value = operands.Count() > 0 && operands[0] != null ? Convert.ToDouble(operands[0]) : 0D;
			int decimalplace = operands.Count() > 1 && operands[1] != null ? Convert.ToInt32(operands[1]) : 2;
			var result = value.ToString("0.00");
			try
			{
				//CW($"FormatCurrency value: {value}, currcode: {currcode}, useSymbol: {useSymbol}, valueOnly: {value}");
				var dp = "";
				for (int i = 0; i < decimalplace; i++) 
				{
					dp = dp + "0";
				}
				result = value.ToString($"0.{dp}");
				//CW($"FormatCurrency Result: {result}");
			}
			catch (Exception ex)
			{
				CW($"FormatNumber Error {ex.Message} {ex.StackTrace}");
			}

			return result;
		}

		public override Type ResultType(params Type[] operands)
		{
			return typeof(string);
		}


	}

	

}
