#nullable enable
using DevExpress.DataAccess;
using DevExpress.DataAccess.Json;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace ReportLib.Lib
{
	public static class StringHelper
	{
		public static string MakeValidFileName(string name)
		{
			string invalidChars = System.Text.RegularExpressions.Regex.Escape(new string(System.IO.Path.GetInvalidFileNameChars()));
			string invalidRegStr = string.Format(@"([{0}]*\.+$)|([{0}]+)", invalidChars);

			return System.Text.RegularExpressions.Regex.Replace(name, invalidRegStr, "_");
		}

        public static string SHA1(string text, Encoding enc)
        {
            byte[] buffer = enc.GetBytes(text);
            using (var c = System.Security.Cryptography.SHA1.Create())
            {
                string hash = BitConverter.ToString(c.ComputeHash(buffer)).Replace("-", "");
                return hash.ToLowerInvariant();
            }
        }

        public static string ToSHA1(this string text, Encoding enc)
        {
            byte[] buffer = enc.GetBytes(text);
            using (var c = System.Security.Cryptography.SHA1.Create())
            {
                var chash = c.ComputeHash(buffer);
                string hash = BitConverter.ToString(chash).Replace("-", "");
                return hash.ToLowerInvariant();
            }
        }

        public static string EncodeTo64(string toEncode)
		{
			byte[] toEncodeAsBytes = Encoding.UTF8.GetBytes(toEncode);
			string returnValue = System.Convert.ToBase64String(toEncodeAsBytes);
			return returnValue;
		}

		public static string DecodeFrom64(string encodedData)
		{
			byte[] encodedDataAsBytes = System.Convert.FromBase64String(encodedData);
			string returnValue = Encoding.UTF8.GetString(encodedDataAsBytes);
			return returnValue;

		}

		public static string TruncateAtWord(this string? input, int length)
		{
			if (string.IsNullOrEmpty(input) || input.Length < length)
				return input ?? string.Empty;
			int iNextSpace = input.LastIndexOf(" ", length);
			return $"{input.Substring(0, (iNextSpace > 0 ? iNextSpace : length)).Trim()}...";
		}

        public static string MakeRelative(string filePath, string referencePath)
        {
            var fileUri = new Uri(filePath);
            var referenceUri = new Uri(referencePath);
            return referenceUri.MakeRelativeUri(fileUri).ToString().Replace('/', Path.DirectorySeparatorChar);
        }

		public static string ShrinkPath(this string absolutepath, int limit, string delimiter = "...")
		{
			//no path provided
			if (string.IsNullOrEmpty(absolutepath))
			{
				return "";
			}

			var name = Path.GetFileName(absolutepath);
			int namelen = name.Length;
			int pathlen = absolutepath.Length;
			var dir = absolutepath.Substring(0, pathlen - namelen);

			int delimlen = delimiter.Length;
			int idealminlen = namelen + delimlen;

			var slash = (absolutepath.IndexOf("/") > -1 ? "/" : "\\");

			//less than the minimum amt
			if (limit < ((2 * delimlen) + 1))
			{
				return "";
			}

			//fullpath
			if (limit >= pathlen)
			{
				return absolutepath;
			}

			//file name condensing
			if (limit < idealminlen)
			{
				return delimiter + name.Substring(0, (limit - (2 * delimlen))) + delimiter;
			}

			//whole name only, no folder structure shown
			if (limit == idealminlen)
			{
				return delimiter + name;
			}

			return dir.Substring(0, (limit - (idealminlen + 1))) + delimiter + slash + name;
		}

		public static string HumanizeSize(double len)
		{
			string[] sizes = { "B", "KB", "MB", "GB" };
			int order = 0;
			while (len >= 1024 && order + 1 < sizes.Length)
			{
				order++;
				len = len / 1024;
			}

			// Adjust the format string to your preferences. For example "{0:0.#}{1}" would
			// show a single decimal place, and no space.
			string result = String.Format("{0:0.##} {1}", len, sizes[order]);
			return result;
		}

		public static Dictionary<string, dynamic> FilterList(string fn)
		{
			string[] lines = File.ReadAllLines(fn);
			List<string[]> filterList = new List<string[]>();
			string[] nodeList = { };

			var dic = new Dictionary<string, dynamic>();
			foreach (string line in lines)
			{
				var parts = line.Split('.');
				var dic1 = dic;
				foreach (var p in parts)
				{
					var dic2 = new Dictionary<string, dynamic>();
					//dic1.TryAdd(p, dic2);
					if(!string.IsNullOrEmpty(p) && !dic1.ContainsKey(p))
                    {
						dic1.Add(p, dic2);
                    }
					dic1 = dic1[p];
				}
			}
			// Console.WriteLine(JsonSerializer.Serialize(dic));
			return dic;
		}

		public static Dictionary<string, dynamic> FilterListEx(string fn)
        {
			var dic = new Dictionary<string, dynamic>();
			string[] lines = File.ReadAllLines(fn);
			foreach (string line in lines)
            {

            }

			return dic;
		}

		public static void FilterXml(ref JsonSchemaNode node, Dictionary<string, dynamic> filter, string parent)
		{
			List<string>? toRemoves = null;
			FilterXml(ref node, filter, parent, out toRemoves);
			FilterNodes(parent, node, toRemoves);
		}

		public static void FilterXml(ref JsonSchemaNode node, Dictionary<string, dynamic> filter, string parent, out List<string>? toRemove)
		{
			toRemove = null;
			if (node.Name != "root" && !filter.ContainsKey(node.Name))
			{
				toRemove = new List<string>() { node.Name };
				node.AbandonChildren();
				Console.WriteLine($"NUKE {parent}");
				return;
			}
			if (node.Name != "root") filter = filter[node.Name];
			if (filter.Keys.Count < 1) return; // skip filter as we'll take all under it

			List<string>? siblingRemoves = new List<string>();
			foreach (var ch in node.Children)
			{
				var path = parent.Length > 0 ? $"{parent}." : "";
				path += $"{ch.Value.Name}";

				/*if (ch.Value.NodeType == JsonNodeType.Array)
				{
					// Console.WriteLine($"ARR> {parent}.{ch.Value.Name}");
					List<string>? toRemoves = null;
					FilterXml(ref ch2, filter, path, out toRemoves);
					//if (toRemoves != null) siblingRemoves = siblingRemoves.Concat(toRemoves).ToArray();
					if (toRemoves != null) siblingRemoves.AddRange(toRemoves);
				}*/
				if (ch.Value.NodeType == JsonNodeType.Array || ch.Value.NodeType == JsonNodeType.Object)
				{
					// Console.WriteLine($"OBJ> {parent}.{ch.Value.Name} - {filter.Keys.Count}");
					List<string>? toRemoves = null;
					if (ch is JsonSchemaNode ch2)
					{ 
						FilterXml(ref ch2, filter, path, out toRemoves);
					}
					if (toRemoves != null)
					{
						if (ch.Children.Count() > 0) FilterNodes(parent, ch, toRemoves);
						else siblingRemoves = siblingRemoves.Concat(toRemoves).ToList();
					}
				}
				else if (ch.Value.NodeType == JsonNodeType.Object)
				{
					// Console.WriteLine($"OBJ> {parent}.{ch.Value.Name} - {filter.Keys.Count}");
					List<string>? toRemoves = null;
					if (ch is JsonSchemaNode ch2)
					{
						FilterXml(ref ch2, filter, path, out toRemoves);
						FilterNodes(parent, ch, toRemoves);
					}
				}
				else
				{
					if (!filter.ContainsKey(ch.Value.Name))
					{
						// Console.WriteLine($"DROP {parent}.{ch.Value.Name}");
						if (toRemove == null) toRemove = new List<string>() { };
						toRemove.Add(ch.Value.Name);
						ch.AbandonChildren();
					}
					else Console.WriteLine($"KEEP {parent}.{ch.Value.Name}");
				}
			}
			FilterNodes(parent, node, siblingRemoves);
		}

		private static void FilterNodes(string parent, Node<JsonNode> ch, List<string>? toRemoves)
		{
			if (toRemoves == null || toRemoves.Count < 1) return;

			var exclude = toRemoves.ToDictionary(r => r, r => "");
			// var oldCount = ch.Children.Count();
			// var logs = "";
			var filtered = ch.Children.Where(c =>
			{
				// logs += $"X      ?? {c.Value.Name} = {exclude.ContainsKey(c.Value.Name)}\n";
				return !exclude.ContainsKey(c.Value.Name);
			}).ToArray();
			// if (ch.Value.Name != "lang")
			// {
			//     Console.WriteLine(JsonSerializer.Serialize(toRemoves));
			//     Console.WriteLine(logs);
			// }
			ch.AbandonChildren();
			ch.AddChildren(filtered);
			// Console.WriteLine($"TRIM {parent}.{ch.Value.Name} {oldCount} -> {ch.Children.Count()}");
		}
	}

	public class SlugHelper
	{
		protected Config _config { get; set; }

		public SlugHelper() :
			this(new SlugHelper.Config())
		{

		}

		public SlugHelper(Config config)
		{
			if (config != null)
				_config = config;
			else
				throw new ArgumentNullException("config", "can't be null use default config or empty construct.");
		}

		public String GenerateSlug(String str)
		{
			if (_config.ForceLowerCase)
				str = str.ToLower();

			str = CleanWhiteSpace(str, _config.CollapseWhiteSpace);
			str = ApplyReplacements(str, _config.CharacterReplacements);
			str = RemoveDiacritics(str);
			str = DeleteCharacters(str, _config.DeniedCharactersRegex);

			return str;
		}

		protected String CleanWhiteSpace(String str, Boolean collapse)
		{
			return Regex.Replace(str, collapse ? @"\s+" : @"\s", " ");
		}

		// Thanks http://stackoverflow.com/a/249126!
		protected String RemoveDiacritics(String str)
		{
			string stFormD = str.Normalize(NormalizationForm.FormD);
			StringBuilder sb = new StringBuilder();

			for (int ich = 0; ich < stFormD.Length; ich++)
			{
				UnicodeCategory uc = CharUnicodeInfo.GetUnicodeCategory(stFormD[ich]);
				if (uc != UnicodeCategory.NonSpacingMark)
				{
					sb.Append(stFormD[ich]);
				}
			}

			return (sb.ToString().Normalize(NormalizationForm.FormC));
		}

		protected String ApplyReplacements(String str, Dictionary<string, string> replacements)
		{
			StringBuilder sb = new StringBuilder(str);

			foreach (KeyValuePair<string, string> replacement in replacements)
				sb.Replace(replacement.Key, replacement.Value);

			return sb.ToString();
		}

		protected String DeleteCharacters(String str, String regex)
		{
			return Regex.Replace(str, regex, "");
		}

		public class Config
		{
			public Dictionary<String, String> CharacterReplacements { get; set; }
			public Boolean ForceLowerCase { get; set; }
			public Boolean CollapseWhiteSpace { get; set; }
			public String DeniedCharactersRegex { get; set; }

			public Config()
			{
				CharacterReplacements = new Dictionary<string, string>();
				CharacterReplacements.Add(" ", "-");

				ForceLowerCase = true;
				CollapseWhiteSpace = true;
				DeniedCharactersRegex = @"[^a-zA-Z0-9\-\._]";
			}
		}

	}
}
