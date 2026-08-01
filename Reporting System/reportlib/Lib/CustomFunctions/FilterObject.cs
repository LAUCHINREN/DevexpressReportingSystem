using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using DevExpress.Data.Filtering;
using DevExpress.XtraReports.Expressions;
using Newtonsoft.Json.Linq;

namespace ReportLib.Lib.CustomFunctions
{
	public class FilterObject : ReportCustomFunctionOperatorBase
	{
		public override string Name => "Filter";

		public override string FunctionCategory => "Custom";

		public override string Description => "Filter Object";

		public override int MinOperandCount => 4;

		public override int MaxOperandCount => 4;

		public override object Evaluate(params object[] operands)
		{
			//Console.WriteLine($"Evaluating {operands.Length}");
			//Debug.WriteLine($"Evaluating {operands.Length}");
			//operands.ToList().ForEach(ob => Console.WriteLine("operand" + ob.ToString()));
			//operands.ToList().ForEach(ob => Debug.WriteLine("operand" + ob.ToString()));
			object result = "";
			try {
				var arr = (IEnumerable<object>) operands[0];
				var conditionKey = (string) operands[1];
				var conditionVal = operands[2];
				var fieldKey = (string) operands[3];
				var sel = arr.FirstOrDefault(aaa => {
					Type aaaType = aaa.GetType();
					PropertyInfo prop = aaaType.GetProperty(conditionKey);
					if (prop != null)
					{
						var propVal = prop.GetValue(aaa, null);
						//if (propVal == conditionVal) return true;
						if (propVal.GetType() == typeof(string))
                        {
							if (String.Equals((string)propVal, (string)conditionVal, StringComparison.InvariantCulture)) return true;
                        }
						else if (propVal.GetType() == typeof(int))
						{
							if (int.Equals((int)propVal, (int)conditionVal)) return true;
						}
						else if (propVal.GetType() == typeof(double))
						{
							if (double.Equals((double)propVal, (double)conditionVal)) return true;
						}
						else if (propVal.GetType() == typeof(float))
						{
							if (float.Equals((float)propVal, (float)conditionVal)) return true;
						}
					}
					return false;
				});
				if (sel != null)
				{
					PropertyInfo prop = sel.GetType().GetProperty(fieldKey);
					if (prop != null)
					{
						result = prop.GetValue(sel, null);
					}
				}
			}
			catch (Exception ex) {
				Console.WriteLine($"Filter Error {ex.Message} {ex.StackTrace}");
			}

			return result;
		}

		public override Type ResultType(params Type[] operands)
		{
			return typeof(object);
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
