using System;
using System.Collections.Generic;
using System.Dynamic;
using System.Linq;
using DevExpress.XtraReports.Expressions;
using Scriban;
using Scriban.Runtime;

namespace ReportLib.Lib.CustomFunctions
{
	public class Tpl : ReportCustomFunctionOperatorBase
	{
		public override string Name => "Tpl";

		public override string FunctionCategory => "Custom";

		public override string Description => "Mail-merge with template";

		public override int MinOperandCount => 2;

		public override int MaxOperandCount => 99;

		public override object Evaluate(params object[] operands)
		{
			//Console.WriteLine($"TPL: 01");
			string result = "";
			string tpl = operands[0] as string;
			object[] oridatalist = operands.Skip(1).ToArray();
			object[] datalist = new object[oridatalist.Length];

            oridatalist.CopyTo(datalist, 0);

			object[] pnames = datalist.Where((n, idx) => idx % 2 == 0).ToArray();

			//var data = new ScriptObject();
			var data = new TplCustomFunc();
			if (datalist.Length > 1 && pnames.All(n => n.GetType() == typeof(string)) )
			{
				object[] pdata = datalist.Where((n, idx) => idx % 2 != 0).ToArray();
				for (int i = 0; i < pdata.Length; i++)
				{
					data.Add(pnames[i] as string, pdata[i]);
				}
			}
			else
			{
				for (int i = 0; i < datalist.Length; i++)
				{
					data.Add($"data{i + 1}", datalist[i]);
				} 
			}

			var context = new TemplateContext() { MemberRenamer = member => member.Name };
			context.PushGlobal(data);

			var template = Template.Parse(tpl);
			result = template.Render(context);

			return result;
		}

		public override Type ResultType(params Type[] operands)
		{
			return typeof(string);
		}
	}

	public class TplCustomFunc : ScriptObject
	{
		public static string formatcurrency(double value, string currcode, bool useSymbol = false, bool valueOnly = false)
        {
			string result = "";
			try
			{
				var fc = new FormatCurrency();
				result = (string)fc.Evaluate(value, currcode, useSymbol, valueOnly);
			}
			catch (Exception ex)
			{
				Console.WriteLine($"FormatCurrency TPL helper error: {ex.Message} {ex.StackTrace}");
			}

			return result;
        }

		public static string currsymbol(string currcode)
		{
			string result = "";
			try
			{
				var cs = new GetCurrencySymbol();
				result = (string)cs.Evaluate(currcode);
			}
			catch (Exception ex)
			{
				Console.WriteLine($"CurrSymbol TPL helper error: {ex.Message} {ex.StackTrace}");
			}
			return result;
		}

		public static DateTime tz(DateTime ts, string tzcode)
		{
			var result = ts;
            try
            {
				var cs = new SetDateTimezone();
				result = (DateTime)cs.Evaluate(ts, tzcode);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"TZ TPL helper error: {ex.Message} {ex.StackTrace}");
            }
			return result;
		}
	}


	/*public class JoinArrayOfString : ICustomFunctionOperatorBrowsable
		{
			public int MinOperandCount => 1;

			public int MaxOperandCount => 1;

			public string Description => "Join array of strings";

			public FunctionCategory Category => FunctionCategory.All;

			public string Name => "JoinStr";

			public object Evaluate(params object[] operands)
			{
				Console.WriteLine($"Evaluating ${operands.Length}");
				Debug.WriteLine($"Evaluating ${operands.Length}");
				operands.ToList().ForEach(ob => Console.WriteLine("operand" + ob.ToString()));
				operands.ToList().ForEach(ob => Debug.WriteLine("operand" + ob.ToString()));
				return "fffff";
			}

			public bool IsValidOperandCount(int count)
			{
				return true;
			}

			public bool IsValidOperandType(int operandIndex, int operandCount, Type type)
			{
				return true;
			}

			public Type ResultType(params Type[] operands)
			{
				return typeof(string);
			}
		}*/
	/*public class JoinArrayOfString : ICustomFunctionOperator
	{
		public string Name => "JoinStr";

		public object Evaluate(params object[] operands)
		{
			Console.WriteLine($"Evaluating ${operands.Length}");
			Debug.WriteLine($"Evaluating ${operands.Length}");
			operands.ToList().ForEach(ob => Console.WriteLine("operand" + ob.ToString()));
			operands.ToList().ForEach(ob => Debug.WriteLine("operand" + ob.ToString()));
			return "fffff";
		}

		public Type ResultType(params Type[] operands)
		{
			return typeof(string);
		}
	}*/
}
