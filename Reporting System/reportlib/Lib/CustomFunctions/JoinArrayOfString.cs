using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using DevExpress.Data.Filtering;
using DevExpress.XtraReports.Expressions;
using Newtonsoft.Json.Linq;

namespace ReportLib.Lib.CustomFunctions
{
	public class JoinArrayOfString : ReportCustomFunctionOperatorBase
	{
		public override string Name => "JoinStr";

		public override string FunctionCategory => "Custom";

		public override string Description => "Join array of strings 1";

		public override int MinOperandCount => 1;

		public override int MaxOperandCount => 3;

		public override object Evaluate(params object[] operands)
		{
			string delim = ",";
			//Console.WriteLine($"Join: 01");
			if (operands.Length > 1 && !string.IsNullOrEmpty(operands[1] as string) && operands[1].GetType() == typeof(string))
				delim = operands[1] as string;
			//Console.WriteLine($"Evaluating {operands.Length}");
			//Debug.WriteLine($"Evaluating {operands.Length}");
			//operands.ToList().ForEach(ob => Console.WriteLine("operand" + ob.ToString()));
			//operands.ToList().ForEach(ob => Debug.WriteLine("operand" + ob.ToString()));
			var item = operands[0] ?? new string[] { };
			var result = item.ToString();
			try {
				//Console.WriteLine($"Join: 02, {result}");
				//Console.WriteLine($"Join: 02, {item.GetType().Name}, string[] = {typeof(string[]).Name}");
				if (item != null && (item.GetType() == typeof(string[])))
				{
					result = ((string[])item).Aggregate("", (s, s1) => $"{s}{(s.Length > 0 ? delim : "")}{s1}");
					//Console.WriteLine($"Join: 03, is string[] {result}");
				}
				if (item != null && (item.GetType() == typeof(List<string>)))
				{
					result = ((List<string>)item).Aggregate("", (s, s1) => $"{s}{(s.Length > 0 ? delim : "")}{s1}");
					//Console.WriteLine($"Join: 03, is string[] {result}");
				}
				if (item != null && Utils.IsNumericType(item))
				{
					result = ((object[])item).Aggregate("", (s, s1) => $"{s}{(s.Length > 0 ? delim : "")}{s1.ToString()}");
					//Console.WriteLine($"Join: 04, is numeric {result}");
				}
				var objname = operands.Length > 2 ? operands[2] : null;
				if (item != null && (item.GetType() == typeof(object[])) && objname == null)
				{
					result = ((object[])item).Aggregate("", (s, s1) => $"{s}{(s.Length > 0 ? delim : "")}{s1}");
					//Console.WriteLine($"Join: 03, is object[] {result}");
				}
				if (objname != null)
				{
					//Console.WriteLine($"Join: 05, array of object {item.GetType().Name}");
					//var item2 = JObject.FromObject(((object[])item)[0]);
					try
					{
						var loopObj = item.GetType().Name.Contains("List") ? ((IEnumerable<object>)item).ToArray() : ((object[])item);
						//result = loopObj.Select(i => JObject.FromObject(i)).Aggregate("", (s, s1) => $"{s}{(s.Length > 0 ? delim : "")}{s1[objname].ToString()}");
						result = loopObj.Select(i => JObject.FromObject(i)).Aggregate("", (s, s1) => {
							var tkn = s1 != null ? s1.SelectToken(objname.ToString()) : null;
							var val = tkn != null ? tkn.ToString() : "";
							return !string.IsNullOrEmpty(val) ? $"{s}{(s.Length > 0 ? delim : "")}{val}" : s;
						});
					}
					catch (Exception ex)
					{
						Console.WriteLine($"Join(Inner) Error {ex.Message} {ex.StackTrace}");
					}
	
				}
				//Console.WriteLine($"Join: 06, {result}");
			}
			catch (Exception ex) {
				Console.WriteLine($"Join(Outer) Error {ex.Message} {ex.StackTrace}");
			}

			return result;
		}

		public override Type ResultType(params Type[] operands)
		{
			return typeof(string);
		}
		/*public static bool IsNumericType(object o)
		{
			switch (Type.GetTypeCode(o.GetType()))
			{
				case TypeCode.Byte:
				case TypeCode.SByte:
				case TypeCode.UInt16:
				case TypeCode.UInt32:
				case TypeCode.UInt64:
				case TypeCode.Int16:
				case TypeCode.Int32:
				case TypeCode.Int64:
				case TypeCode.Decimal:
				case TypeCode.Double:
				case TypeCode.Single:
					return true;
				default:
					return false;
			}
		}*/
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
