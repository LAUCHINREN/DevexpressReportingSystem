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
	public class FilterArray : ReportCustomFunctionOperatorBase
	{
		public override string Name => "FilterArr";

		public override string FunctionCategory => "Custom";

		public override string Description => "Filter Array";

		public override int MinOperandCount => 3;

		public override int MaxOperandCount => 3;

		public override object Evaluate(params object[] operands)
		{
			//Console.WriteLine($"Evaluating {operands.Length}");
			//Debug.WriteLine($"Evaluating {operands.Length}");
			//operands.ToList().ForEach(ob => Console.WriteLine("operand" + ob.ToString()));
			//operands.ToList().ForEach(ob => Debug.WriteLine("operand" + ob.ToString()));
			object result = "";
			try
			{
				var arr = (IEnumerable<object>)operands[0];
				var conditionKey = (string)operands[1];
				var conditionVal = operands[2];
				//var fieldKey = (string)operands[3];
				var sel = arr.Where(aaa => {
					Type aaaType = aaa.GetType();
					//PropertyInfo prop = aaaType.GetProperty(conditionKey);
					object propVal = GetPropertyValue(aaa, conditionKey);
					/*if (prop != null)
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
					}*/
					if (propVal != null)
					{
						var conditionValType = conditionVal.GetType();
						if (conditionValType == typeof(string))
						{
							var valStr = (string)propVal.ToString();
							return valStr.Contains((string)conditionVal.ToString());
						}
					}
					return false;
				});
				result = sel;
				/*if (sel != null)
				{
					if (fieldKey == ".") result = sel;
					else
					{
						PropertyInfo prop = sel.GetType().GetProperty(fieldKey);
						if (prop != null)
						{
							result = prop.GetValue(sel, null);
						}

					}
				}*/
			}
			catch (Exception ex)
			{
				Console.WriteLine($"Filter Error {ex.Message} {ex.StackTrace}");
			}

			return result;
		}

		public static object GetPropertyValue(object src, string propName)
		{
			if (src == null) throw new ArgumentException("Value cannot be null.", "src");
			if (propName == null) throw new ArgumentException("Value cannot be null.", "propName");

			if (propName.Contains("."))//complex type nested
			{
				var temp = propName.Split(new char[] { '.' }, 2);
				return GetPropertyValue(GetPropertyValue(src, temp[0]), temp[1]);
			}
			else
			{
				var prop = src.GetType().GetProperty(propName);
				return prop != null ? prop.GetValue(src, null) : null;
			}
		}

		public static object GetProperty(object src, string propName)
		{
			if (src == null) throw new ArgumentException("Value cannot be null.", "src");
			if (propName == null) throw new ArgumentException("Value cannot be null.", "propName");

			if (propName.Contains("."))//complex type nested
			{
				var temp = propName.Split(new char[] { '.' }, 2);
				return GetProperty(GetProperty(src, temp[0]), temp[1]);
			}
			else
			{
				var prop = src.GetType().GetProperty(propName);
				//return prop != null ? prop.GetValue(src, null) : null;
				return prop != null ? prop : null;
			}
		}

		public override Type ResultType(params Type[] operands)
		{
			return typeof(object);
		}
	}

	
}
