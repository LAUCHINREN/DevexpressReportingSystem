using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using Newtonsoft.Json.Linq;
using System.Text.RegularExpressions;

namespace ReportLib.Lib
{
	public class JSONFlattener
	{
		private enum JSONType
		{
			OBJECT, ARRAY
		}
		public static Dictionary<string, JToken> Flatten(JObject jsonObject)
		{
			Regex ptrn = new Regex("\\[[0-9]+\\]");

			var dic = jsonObject.Descendants()
				.Where(j => j.Children().Count() == 0)
				.Aggregate(
					new Dictionary<string, JToken>(),
					(props, jtoken) =>
					{
						string oripath = jtoken.Path;
						string dPath = ptrn.Replace(oripath, "[0]");
						if (props.Keys.Contains(dPath))
						{
							JToken existing = props[dPath];
							if ((existing.Type == JTokenType.Null && jtoken.Type != JTokenType.Null) || (existing.Type == JTokenType.Array && !existing.HasValues && jtoken.HasValues))
							{
								props[dPath] = jtoken;
							}
						}
						else
						{
							if (oripath.StartsWith("data.attachs"))
							{
								var jpath = oripath;
								Regex reg = new Regex(@"(.*)\['(.*)'\](.*)");
								foreach (Match match in reg.Matches(oripath))
								{
									jpath = $"{match.Groups[1].Value}.{match.Groups[2].Value}";
								}
								props.Add(jpath, jtoken);
							}
							else props.Add(dPath, jtoken);
						}
						return props;
					});
			return dic;
		}

		public static JObject Unflatten(IDictionary<string, JToken> keyValues)
		{
			JContainer result = null;
			JsonMergeSettings setting = new JsonMergeSettings();
			setting.MergeArrayHandling = MergeArrayHandling.Merge;
			foreach (var pathValue in keyValues)
			{
				if (result == null)
				{
					result = UnflatenSingle(pathValue);
				}
				else
				{
					result.Merge(UnflatenSingle(pathValue), setting);
				}
			}
			return result as JObject;
		}

		private static JContainer UnflatenSingle(KeyValuePair<string, JToken> keyValue)
		{
			string path = keyValue.Key;
			JToken value = keyValue.Value;
			var pathSegments = SplitPath(path);

			JContainer lastItem = null;
			//build from leaf to root
			foreach (var pathSegment in pathSegments.Reverse())
			{
				var type = GetJSONType(pathSegment);
				switch (type)
				{
					case JSONType.OBJECT:
						var obj = new JObject();
						if (null == lastItem)
						{
							obj.Add(pathSegment, value);
						}
						else
						{
							obj.Add(pathSegment, lastItem);
						}
						lastItem = obj;
						break;
					case JSONType.ARRAY:
						var array = new JArray();
						int index = GetArrayIndex(pathSegment);
						array = FillEmpty(array, index);
						if (lastItem == null)
						{
							array[index] = value;
						}
						else
						{
							array[index] = lastItem;
						}
						lastItem = array;
						break;
				}
			}
			return lastItem;
		}

		public static IList<string> SplitPath(string path)
		{
			IList<string> result = new List<string>();
			Regex reg = new Regex(@"(?!\.)([^. ^\[\]]+)|(?!\[)(\d+)(?=\])");
			foreach (Match match in reg.Matches(path))
			{
				result.Add(match.Value);
			}
			if (path.StartsWith("data.attachs"))
			{
				var nname = result.Skip(2).Aggregate<string, string>("", (i, j) => $"{i}{(!string.IsNullOrEmpty(i) ? "." : "")}{j}").Trim(new char[] { '\''});
				result = result.Take(2).ToList();
				result.Add(nname);
			}
			return result;
		}

		private static JArray FillEmpty(JArray array, int index)
		{
			for (int i = 0; i <= index; i++)
			{
				array.Add(null);
			}
			return array;
		}

		private static JSONType GetJSONType(string pathSegment)
		{
			int x;
			return int.TryParse(pathSegment, out x) ? JSONType.ARRAY : JSONType.OBJECT;
		}

		private static int GetArrayIndex(string pathSegment)
		{
			int result;
			if (int.TryParse(pathSegment, out result))
			{
				return result;
			}
			throw new Exception("Unable to parse array index: " + pathSegment);
		}

	}
}
