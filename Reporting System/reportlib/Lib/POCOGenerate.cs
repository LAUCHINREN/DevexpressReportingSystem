using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ReportLib.Lib
{
	public class POCODef
	{
		public string Name { get; set; }
		public string PType { get; set; }
	}

	public class POCOGenerate
	{
		public static string BuildPOCO(JToken data, ref List<string> allclass, ref JSNode nodes)
		{
			var ret = "";
			try
			{
				if (data != null && data.GetType() == typeof(JObject)) //data is JObject
				{
					foreach (JToken tok in data)
					{
						if (tok.GetType() == typeof(JValue))
						{
							Console.WriteLine("token is JValue");
						}
						else if (tok.GetType() == typeof(JObject) || tok.GetType() == typeof(JArray))
						{
							Console.WriteLine("token is JObject or JArray, do recusive");
						}
						else if (tok.GetType() == typeof(JProperty))
						{
							Console.WriteLine("token is JProperty");
							var theKey = ((JProperty)tok).Name;
							var val = ((JProperty)tok).Value;

							if (val.GetType() != typeof(JValue))
							{
								Console.WriteLine("Property is not JValue, do recursive");
							}
							else
							{
								
								Console.WriteLine("token is JValue ");
							}

						}
						
					}
				}
				else if (data != null && data.GetType() == typeof(JArray))
				{
					foreach (JToken tok in data)// iterate thru all data, recursive
					{

					}
				}
				else if (data != null && data.GetType() == typeof(JValue))
				{
					var valType = ((JValue)data).Value.GetType();
					var valTypeName = valType.FullName;
				}

			}
			catch (Exception e1)
			{
				Console.WriteLine("BuildPOCO Error building POCO: {0} {1}", e1.Message, e1.StackTrace);
			}

			return ret;
		}
		

	}
}
