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
	public class FormatCurrency : ReportCustomFunctionOperatorBase
	{
		public override string Name => "FormatCurrency";

		public override string FunctionCategory => "Custom";

		public override string Description => "Format currency by currency code";

		public override int MinOperandCount => 2;

		public override int MaxOperandCount => 6;

		private static Action<object> CW = x => Console.WriteLine(x.ToString());

		public override object Evaluate(params object[] operands)
		{

			double value = operands.Count() > 0 && operands[0] != null ? Convert.ToDouble(operands[0]) : 0D;
			string currcode = operands.Count() > 1 && operands[1] != null ? (string)(operands[1]) : "";
			bool useSymbol = operands.Count() > 2 && operands[2] != null ? (bool)(operands[2]) : true;
			bool valueOnly = operands.Count() > 3 && operands[3] != null ? (bool)(operands[3]) : true;
			bool ISOSymbol = operands.Count() > 4 && operands[4] != null ? (bool)(operands[4]) : false;
			bool acct = operands.Count() > 5 && operands[5] != null ? (bool)(operands[5]) : true;
			var result = value.ToString("0.00");
			try
			{
				//CW($"FormatCurrency value: {value}, currcode: {currcode}, useSymbol: {useSymbol}, valueOnly: {value}");
				result = value.FormatCurrency(currcode, useSymbol, valueOnly, acct, ISOSymbol);
				//CW($"FormatCurrency Result: {result}");
			}
			catch (Exception ex)
			{
				CW($"FormatCurrency Error {ex.Message} {ex.StackTrace}");
			}

			return result;
		}

		public override Type ResultType(params Type[] operands)
		{
			return typeof(string);
		}


	}

	public static class DecimalExtension
	{
		private static Action<object> CW = x => Console.WriteLine(x.ToString());
		public static readonly Dictionary<string, CultureInfo> ISOCurrenciesToACultureMap =
			CultureInfo.GetCultures(CultureTypes.SpecificCultures)
				.Where(c => c.LCID != 4096 && !c.IsNeutralCulture)
				.Select(c => new { c, new RegionInfo(c.LCID).ISOCurrencySymbol })
				.GroupBy(x => x.ISOCurrencySymbol)
				.ToDictionary(g => g.Key, g => g.First().c, StringComparer.OrdinalIgnoreCase);


		public static string FormatCurrency(this double amount, string currencyCode, bool useSymbol = true, bool valueOnly = false, bool acct = true, bool ISOSymbol = false)
		{
			string result = amount.ToString("0.00");
			bool isNegative = amount < 0;
			CultureInfo culture = ISOCurrenciesToACultureMap.ContainsKey(currencyCode) ? ISOCurrenciesToACultureMap[currencyCode] : null;
			if (culture != null)
			{
				//if (valueOnly || !useSymbol) culture.NumberFormat.CurrencySymbol = "";
				result = string.Format(culture, "{0:C}", amount);
				result = result.Replace(culture.NumberFormat.CurrencySymbol, "");
				/* if (valueOnly || !useSymbol)
				{
					//CW($"[FormatCurrency] Using value only");
					result = result.Replace(culture.NumberFormat.CurrencySymbol, "");
				} */
				/* if (!useSymbol && !valueOnly)
				{
					//CW($"FormatCurrency !useSymbol && !valueOnly");
					//result = $"{currencyCode} {result.Trim()}";
					if (isNegative) {
						result = FormatNegative(culture, result.Trim());
						//CW($"FormatCurrency format negative, result: {result}");
					}
					else {
						result = FormatPositive(culture, result.Trim());
						//CW($"FormatCurrency format positive, result: {result}");
					}

				} */
				if (isNegative) {
					result = FormatNegative(culture, result.Trim(), useSymbol, valueOnly, acct, ISOSymbol);
					//CW($"FormatCurrency format negative, result: {result}");
				}
				else {
					result = FormatPositive(culture, result.Trim(), useSymbol, valueOnly, ISOSymbol);
					//CW($"FormatCurrency format positive, result: {result}");
				}

				//CW($"FormatCurrency Result: {result}");
			}
			else {
				Console.WriteLine($"[FormatCurrency] Culture not found: {currencyCode}");
			}
			return result;
		}

		public static string FormatPositive(CultureInfo culture, string val, bool useSymbol = true, bool valueOnly = false, bool ISOSymbol = false)
		{
			int pattern = culture.NumberFormat.CurrencyPositivePattern;
			var ri = new RegionInfo(culture.Name);
			string result;
			//string symbol = ri.ISOCurrencySymbol;
			string symbol = ISOSymbol ? ri.ISOCurrencySymbol : culture.NumberFormat.CurrencySymbol;
			if (!useSymbol || valueOnly) symbol = "";
			//if (!useSymbol) symbol = "";
			switch (pattern)
			{
				case 1:
					result = $"{val}{symbol}";
					break;
				case 2:
					result = $"{(!string.IsNullOrEmpty(symbol) ? $"{symbol} " : "")}{val}"; //symbol val
					break;
				case 3:
					result = $"{val}{(!string.IsNullOrEmpty(symbol) ? $" {symbol}" : "")}";//val symbol
					break;
				case 0:
				default:
					result = $"{symbol}{val}"; //symbolval
					break;
			}

			return result;
		}

		public static string FormatNegative(CultureInfo culture, string val, bool useSymbol = true, bool valueOnly = false, bool acct = true, bool ISOSymbol = false)
		{
			int pattern = culture.NumberFormat.CurrencyNegativePattern;
			var ri = new RegionInfo(culture.Name);
			if (val.EndsWith("-") || val.EndsWith(")")) val = val.Substring(0, val.Length-1).Trim();
			if (val.StartsWith("-") || val.StartsWith("(")) val = val.Substring(1).Trim();
			string result;
			//string symbol = ri.ISOCurrencySymbol;
			string symbol = ISOSymbol ? ri.ISOCurrencySymbol : culture.NumberFormat.CurrencySymbol;
			if (!useSymbol || valueOnly) symbol = "";
			//m4-stdpack#1063
			if (acct) {
				result = $"({(!string.IsNullOrEmpty(symbol) ? $"{symbol} " : "")}{val})"; //(symbol val)
			}
			else {
				switch (pattern)
				{
					case 1: 
						result = $"-{symbol}{val}"; //-symbolval
						break;
					case 2: 
						result = $"{symbol}-{val}"; //symbol-val
						break;
					case 3: 
						result = $"{symbol}{val}-"; //symbolval-
						break;
					case 4: 
						result = $"({val}{symbol})"; //(valsymbol)
						break;
					case 5: 
						result = $"-{val}{symbol}"; //-valsymbol
						break;
					case 6: 
						result = $"{val}-{symbol}"; //val-symbol
						break;
					case 7: 
						result = $"{val}{symbol}-"; //valsymbol-
						break;
					case 8: 
						result = $"-{val}{(!string.IsNullOrEmpty(symbol) ? $" {symbol}" : "")}"; //-val symbol
						break;
					case 9: 
						result = $"-{(!string.IsNullOrEmpty(symbol) ? $"{symbol} " : "")}{val}"; //-symbol val
						break;
					case 10: 
						result = $"{val}{(!string.IsNullOrEmpty(symbol) ? $" {symbol}" : "")}-"; //val symbol-
						break;
					case 11: 
						result = $"{(!string.IsNullOrEmpty(symbol) ? $"{symbol} " : "")} {val}-"; //symbol val-
						break;
					case 12: 
						result = $"{(!string.IsNullOrEmpty(symbol) ? $"{symbol} " : "")} -{val}"; //symbol -val
						break;
					case 13: 
						result = $"{val}-{(!string.IsNullOrEmpty(symbol) ? $" {symbol}" : "")}"; //val- symbol
						break;
					case 14: 
						result = $"({(!string.IsNullOrEmpty(symbol) ? $"{symbol} " : "")}{val})"; //(symbol val)
						break;
					case 15: 
						result = $"({val}{(!string.IsNullOrEmpty(symbol) ? $" {symbol}" : "")})"; //(val symbol)
						break;
					case 0:
					default:
						result = $"({symbol}{val})"; //(symbolval)
						break;
				}				
			}


			return result;
		}
	}

}
