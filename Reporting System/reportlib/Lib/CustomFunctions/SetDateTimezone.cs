using System;
using DevExpress.XtraReports.Expressions;
using TimeZoneConverter;

namespace ReportLib.Lib.CustomFunctions
{
	public class SetDateTimezone : ReportCustomFunctionOperatorBase
	{
		public override string Name => "TZ";

		public override string FunctionCategory => "Custom";

		public override string Description => "Set timezone for date";

		public override int MinOperandCount => 1;

		public override int MaxOperandCount => 3;

		public override object Evaluate(params object[] operands)//date,tz
		{
			//Console.WriteLine($"TZ: 01");
			if (operands == null) {
				System.Console.WriteLine($"SetDateTimezone: operands is null");
				return null;
			}
			var dt = operands[0];
			if (dt != null)
			{
				try
				{
					DateTime result = DateTime.Now;
					if (dt.GetType()?.Name == "String") result = DateTime.Parse((string)dt, null, System.Globalization.DateTimeStyles.RoundtripKind);
					else result = (DateTime)dt;
					string tz = (string)operands[1];
					if (string.IsNullOrEmpty(tz))
					{
						System.Console.WriteLine($"SetDateTimezone: 'tz' is empty or null");
						return null;
					}
					TimeZoneInfo tzi = TZConvert.GetTimeZoneInfo(tz);
					result = TimeZoneInfo.ConvertTimeFromUtc(result.ToUniversalTime(), tzi);
					return result;
				}
				catch (Exception ex)
				{
					System.Console.WriteLine($"TZ error: {ex.Message}");
				}
			}

			return null;
		}

		public override Type ResultType(params Type[] operands)
		{
			return typeof(DateTime);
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
