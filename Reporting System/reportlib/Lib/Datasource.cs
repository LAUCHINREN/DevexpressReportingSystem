using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Xml;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System.Globalization;
using System.ComponentModel;
using DevExpress.DataAccess.Json;
using System.Diagnostics;
using System.Text.RegularExpressions;
using System.Xml.Serialization;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Formatters.Binary;

namespace ReportLib.Lib
{
	public class Datasource
	{
		public string Json { get; set; }
		public string JsonRoot { get; set; }
		public DataSet DS { get; set; }
		public IBindingList ts { get; set; }
		public bool isValid { get { return DS != null; } }
		public object data { get; set; }
		public bool xmlParser { get; set; }
		public bool m4data { get; set; }
		public bool isDateOffset { get; set; }
		//public List<Tuple<string, string>> attachs { get; set; } //<fn, ffn>
		public List<QRFile> attachs { get; set; } //<fn, ffn>
		public bool useOldTableNames { get; set; }
		public string qrversion { get; set; }
		public string m4version { get; set; }
		public string requester { get; set; }

		public string DataMember { get { return JsonRoot;} }

		public bool useJSONDS { get; set; }
		public bool inferJSONSchema { get; set; }
		public JsonDataSource jsonDS { get; set; }
		public JsonSchemaNode jsonSchema { get; set; }

		public string locale { get; set; }

		public QRPatterns patterns { get; set; }
		public CultureInfo culture { get; set; }

		public string attachNodeStr { get; set; }
		public string attachPath { get; set; }
		public bool _debug { get; set; }
		public bool isQRD { get; set; }
		public bool useSchemaFilter { get; set; }
		public List<string> warnings { get; set; }


		public Datasource()
		{
			this.qrversion = "";
			this.locale = "en-MY";
			warnings = new List<string>();
		}

		//public Datasource(string json,bool xmlparser = false, bool m4data = false, bool isdateoffset = false, List<Tuple<string,string>> _attachs = null)
		public Datasource(string json,bool xmlparser = false, bool m4data = false, bool isdateoffset = false, List<QRFile> _attachs = null)
		{
			this.Json = json;
			this.xmlParser = xmlparser;
			this.m4data = m4data;
			this.isDateOffset = isdateoffset;
			if (_attachs == null) { _attachs = new List<QRFile>(); }
			this.attachs = _attachs;
			this.qrversion = "";
			this.locale = "en-MY";
			warnings = new List<string>();

			//if (!string.IsNullOrEmpty(Json)) ParseToDataSet();
		}

		//public Datasource(string json, string test, bool isdateoffset = false, List<Tuple<string, string>> _attachs = null)
		public Datasource(string json, string test, bool isdateoffset = false, List<QRFile> _attachs = null)
		{
			this.Json = json;
			this.isDateOffset = isdateoffset;
			if (_attachs == null) { _attachs = new List<QRFile>(); }
			this.attachs = _attachs;
			this.qrversion = "";
			this.locale = "en-MY";
			warnings = new List<string>();
		}

		//public Datasource(DataSet ds, string dmember, bool isdateoffset = false, List<Tuple<string, string>> _attachs = null)
		public Datasource(DataSet ds, string dmember, bool isdateoffset = false, List<QRFile> _attachs = null)
		{
			DS = ds;
			JsonRoot = dmember;
			this.isDateOffset = isdateoffset;
			if (_attachs == null) { _attachs = new List<QRFile>(); }
			this.attachs = _attachs;
			this.qrversion = "";
			this.locale = "en-MY";
			warnings = new List<string>();
		}

		public void ParseToDataSet()
		{
			if (string.IsNullOrEmpty(Json)) throw new Exception("JSON Data is empty!");

			var ptrn = Utils.GetLocalePatterns(this.locale);
			culture = ptrn.Item1;
			patterns = ptrn.Item2;

			DeserializeJson();
			//DeserializeJsonFast();
			try
			{
				if (data != null)
				{
					m4version = (string) ((JObject)data).SelectToken("data.meta.m4ver") ?? "";
					var rname = (string) ((JObject)data).SelectToken("data.requester.name") ?? "";
					var rid = (string) ((JObject)data).SelectToken("data.requester.id") ?? "";
					requester = $"{rname ?? "unknown"}({rid ?? "none"})";

				}
			}
			catch (Exception e)
			{
				Console.WriteLine(e.Message);
			}

			var ds = new DataSet();
			//ds.EnforceConstraints = false;
			//datasetTest();

			var success = false;
			if (xmlParser)
			{
				//success = XMLToDSParse(Json, ref ds);//do xml parse
				ds = ReadDataFromJson(Json);
				success = true;
			}
			else
			{
				success = useJSONDS ? jsonDatasource(JsonConvert.SerializeObject(data)) : ManualDSParse(ref ds);
			}
			if (_debug) Utils.logMemoryUsage("DS07");
			/*var jsonb = JsonConvert.SerializeObject(obj);
			if(File.Exists(@"C:\devel\Reports\ReconReport\dump.json"))
				File.Delete(@"C:\devel\Reports\ReconReport\dump.json");
			File.WriteAllText(@"C:\devel\Reports\ReconReport\dump.json", jsonb);*/
			if (!success) throw new Exception("Unable to parse Json to Dataset");

			//JsonRoot = "root";
			ds.DataSetName = "M4Data_DataSet";
			DS = ds;
		}

		private void DeserializeJson()
		{
			if (_debug) Utils.logMemoryUsage("DS01");
			JsonSerializerSettings jsettings = new JsonSerializerSettings() {
				DateTimeZoneHandling = isDateOffset ? DateTimeZoneHandling.RoundtripKind : DateTimeZoneHandling.Local
			};
			var jsonStr = Json;
			if (!string.IsNullOrEmpty(attachPath) && Directory.Exists(attachPath))
            {
				var basedirStr = "___BASEDIR___";
				jsonStr = jsonStr.Replace(basedirStr, attachPath.Replace("\\", "/"));
			}

			var obj = JsonConvert.DeserializeObject<dynamic>(jsonStr, jsettings);
			if (_debug) Utils.logMemoryUsage("DS02");
			//var attobjstr = JsonConvert.SerializeObject(attachs.Select(a => new { fn = a.Item1, ffn = a.Item2}));
			//var attobj = JsonConvert.DeserializeObject<dynamic>(attobjstr);
			//var attlist = attachs.Select(a => new JObject() { [a.Item1] = a.Item2}).ToArray();
			//var jattlist = new JArray(attlist);
			JObject attobj = new JObject();
			StringBuilder attstr = new StringBuilder();
			//attachs.ForEach(a => attobj.Add(a.Item1, a.Item2));
			if (obj["data"] != null)
			{
				attachs.ForEach(a => {
					var fnNoExt = Path.GetFileNameWithoutExtension(a.fn);
					var ext = Path.GetExtension(a.fn).TrimStart(new char[] { '.'});
					var pkey = !string.IsNullOrEmpty(ext) ? $"{fnNoExt}.{ext}" : $"{fnNoExt}";
					var newfn = pkey;
					if (attobj.ContainsKey(newfn))
					{
						int cnt = 1;
						do
						{
							newfn = $"{pkey}({cnt})";
							cnt++;
						} while (attobj.ContainsKey(newfn));
					}
					attobj.Add(newfn, a.ffn);
					attstr.Append($@"<JSNode>
                            <Name>{newfn}</Name>
                            <DisplayName>{newfn}</DisplayName>
                            <NodeType>Property</NodeType>
                            <Type>System.String, mscorlib, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089</Type>
                            <Nodes />
                        </JSNode>");
				});
				attachNodeStr = $@"<JSNode>
                    <Name>attachs</Name>
                    <DisplayName>attachs</DisplayName>
                    <NodeType>Object</NodeType>
                    <Nodes>
                        {attstr.ToString()}
                    </Nodes>
                </JSNode>";
				if (attobj.Count > 0)
				{
					if (((JObject)obj["data"]).ContainsKey("attachs") )
					{
						((JObject)obj["data"])["attachs"] = attobj;
					}
					else
					{
						((JObject)obj["data"]).Add("attachs", attobj);
					}

				}
				if (_debug) Utils.logMemoryUsage("DS03");
				JArray imgarr = new JArray();
				//StringBuilder imgstr = new StringBuilder();
				attachs.Where(qrf => qrf.tags != null && qrf.tags.Contains("images")).ToList().ForEach(qrf =>
				{
					JObject item = new JObject(
						new JProperty("fn", qrf.fn ?? ""),
						new JProperty("ffn", qrf.ffn ?? ""),
						new JProperty("mime", qrf.mime ?? ""),
						new JProperty("bytes", qrf.bytes),
						new JProperty("tags", new JArray(from q in qrf.tags select new JValue(q))),
						new JProperty("id", qrf.id ?? ""));
					imgarr.Add(item);

				});
				if (((JObject)obj["data"]).ContainsKey("images"))
				{
					((JObject)obj["data"])["images"] = imgarr;
				}
				else
				{
					((JObject)obj["data"]).Add("images", imgarr);
				}
				if (_debug) Utils.logMemoryUsage("DS04");
				try
				{
					if (((JObject)obj["data"]).ContainsKey("meta"))
					{
						if (!((JObject)((JObject)obj["data"])["meta"]).ContainsKey("qrversion"))
							((JObject)((JObject)obj["data"])["meta"]).Add("qrversion", qrversion ?? "");
						else ((JObject)((JObject)obj["data"])["meta"])["qrversion"] = qrversion ?? "";

					}
					else
					{
						JObject meta = new JObject(new JProperty("qrversion", qrversion ?? ""));
						((JObject)obj["data"]).Add("meta", meta);
					}
				}
				catch (Exception ex)
				{
					Console.WriteLine($"Error adding qrversion: {ex.Message}, {ex.StackTrace}");
				}

				if (((JObject)obj["data"]).ContainsKey("locale"))	((JObject)obj["data"])["locale"] = new JValue(locale);
				else ((JObject)obj["data"]).Add("locale", new JValue(locale));
				
				if (patterns != null)
				{
					JObject dtformat = new JObject();
					if (((JObject)obj["data"]).ContainsKey("dtformat")) dtformat = (JObject)((JObject)obj["data"])["dtformat"];

					foreach (KeyValuePair<string, string> pair in patterns.dtformat)
					{
						if (dtformat.ContainsKey(pair.Key))	dtformat[pair.Key] = pair.Value;
						else dtformat.Add(new JProperty(pair.Key, pair.Value));
					}
					if (((JObject)obj["data"]).ContainsKey("dtformat"))	((JObject)obj["data"])["dtformat"] = dtformat;
					else ((JObject)obj["data"]).Add("dtformat", dtformat);

					JObject numformat = new JObject();
					if (((JObject)obj["data"]).ContainsKey("numformat")) numformat = (JObject)((JObject)obj["data"])["numformat"];
					foreach (KeyValuePair<string, string> pair in patterns.numformat)
					{
						if (numformat.ContainsKey(pair.Key)) numformat[pair.Key] = pair.Value;
						else numformat.Add(new JProperty(pair.Key, pair.Value));
					}
					if (((JObject)obj["data"]).ContainsKey("numformat")) ((JObject)obj["data"])["numformat"] = numformat;
					else ((JObject)obj["data"]).Add("numformat", numformat);

				}
				if (_debug) Utils.logMemoryUsage("DS05");
				if (((JObject)obj["data"])["lang"] != null)
				{
					var newlang = new JObject();
					foreach (JProperty jval in ((JObject)obj["data"])["lang"])
					{
						var tt = jval.GetType();
						Console.WriteLine(tt);
						var slugname = Regex.Replace(jval.Name, @"[\s\.]", "_", RegexOptions.Compiled);
						newlang.Add(slugname, jval.Value);
					}
					((JObject)obj["data"])["lang"] = newlang;
					Console.WriteLine("Done");
				}
			}
			//ts = (IBindingList)obj;
			if (obj.GetType() == typeof(JArray))
				data = (JArray) obj;
			else
				data = (JObject) obj;

			JsonRoot = ((string)obj.GetType().ToString()).Contains("JObject")
					? ((JProperty)((JToken)obj).First).Name
					: "root";
		}

		public void AltParseJsonData() {
			var ptrn = Utils.GetLocalePatterns(this.locale);
			culture = ptrn.Item1;
			patterns = ptrn.Item2;

			AltDeserializeJson();
			//DeserializeJsonFast();

			var ds = new DataSet();
			var success = jsonDatasource(Json);
			if (_debug) Utils.logMemoryUsage("aDS07");

			if (!success) throw new Exception("Unable to parse Json to Dataset");

			//JsonRoot = "root";
			ds.DataSetName = "M4Data_DataSet";
			DS = ds;
		}

		private void AltDeserializeJson() {
			if (_debug) Utils.logMemoryUsage("DS01");
			JsonSerializerSettings jsettings = new JsonSerializerSettings() {
				DateTimeZoneHandling = isDateOffset ? DateTimeZoneHandling.RoundtripKind : DateTimeZoneHandling.Local
			};
			var jsonStr = Json;
			if (!string.IsNullOrEmpty(attachPath) && Directory.Exists(attachPath))
            {
				var basedirStr = "___BASEDIR___";
				jsonStr = jsonStr.Replace(basedirStr, attachPath.Replace("\\", "/"));
			}

			//build `attach` schema
			StringBuilder attstr = new StringBuilder();
			var attfns = new List<string>();
			attachs.ForEach(a => {
				var fnNoExt = Path.GetFileNameWithoutExtension(a.fn);
					var ext = Path.GetExtension(a.fn).TrimStart(new char[] { '.'});
					var pkey = !string.IsNullOrEmpty(ext) ? $"{fnNoExt}.{ext}" : $"{fnNoExt}";
					var newfn = pkey;
					if (attfns.Contains(newfn))
					{
						int cnt = 1;
						do
						{
							newfn = $"{pkey}({cnt})";
							cnt++;
						} while (attfns.Contains(newfn));
					}
					attfns.Add(newfn);
					attstr.Append($@"<JSNode>
                            <Name>{newfn}</Name>
                            <DisplayName>{newfn}</DisplayName>
                            <NodeType>Property</NodeType>
                            <Type>System.String, mscorlib, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089</Type>
                            <Nodes />
                        </JSNode>");
			});
			attachNodeStr = $@"<JSNode>
                    <Name>attachs</Name>
                    <DisplayName>attachs</DisplayName>
                    <NodeType>Object</NodeType>
                    <Nodes>
                        {attstr.ToString()}
                    </Nodes>
                </JSNode>";

			if (_debug) Utils.logMemoryUsage("DS02");
			//locale
			var localePlaceholder = "%locale%";
			jsonStr = jsonStr.Replace(localePlaceholder, locale);
			//qrversion
			var qrversionPlaceholder = "%qrversion%";
			jsonStr = jsonStr.Replace(qrversionPlaceholder, qrversion);

			//dtformat
			var dtformatPlaceholder = "\"%dtformat%\"";
			//numformat
			var numformatPlaceholder = "\"%numformat%\"";
			var tempjson = "{dtformat: \"%dtformat%\",numformat: \"%numformat%\"}";
			if (patterns != null) {
				JObject dtformat = new JObject();
				foreach (KeyValuePair<string, string> pair in patterns.dtformat)
				{
					if (dtformat.ContainsKey(pair.Key))	dtformat[pair.Key] = pair.Value;
					else dtformat.Add(new JProperty(pair.Key, pair.Value));
				}
				var dtformatStr = dtformat.ToString(Newtonsoft.Json.Formatting.None);
				tempjson = tempjson.Replace(dtformatPlaceholder, dtformatStr);
				jsonStr = jsonStr.Replace(dtformatPlaceholder, dtformatStr);

				JObject numformat = new JObject();
				foreach (KeyValuePair<string, string> pair in patterns.numformat)
				{
					if (numformat.ContainsKey(pair.Key)) numformat[pair.Key] = pair.Value;
					else numformat.Add(new JProperty(pair.Key, pair.Value));
				}
				var numformatStr = numformat.ToString(Newtonsoft.Json.Formatting.None);
				tempjson = tempjson.Replace(numformatPlaceholder, numformatStr);
				jsonStr = jsonStr.Replace(numformatPlaceholder, numformatStr);
			}

			Json = jsonStr;
			//var obj = JsonConvert.DeserializeObject<dynamic>(jsonStr, jsettings);
			JsonRoot = "data";
		}
		private bool ManualDSParse(ref DataSet ds)
		{
			var sw = Stopwatch.StartNew();
			var retval = false;
			if (data.GetType() == typeof (JObject))
			{
				var dat = ((JObject) data)[JsonRoot];
				//DataHelpers.useOldTableNames = useOldTableNames;
				if (useOldTableNames)
				{
					DataHelpersOld.BuildDataSet(dat, JsonRoot, ref ds);
					DataHelpersOld.FillDataSet(dat, JsonRoot, ref ds, "");
				}
				else
				{
					DataHelpers.BuildDataSet(dat, JsonRoot, JsonRoot, ref ds);
					DataHelpers.FillDataSet(dat, JsonRoot, JsonRoot, ref ds,"");
				}



				var dat2 = ((JObject)data)["Detail"];
				if (dat2 != null)
				{
					DataHelpers.BuildDataSet(dat2, "Detail", "Detail", ref ds);
					DataHelpers.FillDataSet(dat2, "Detail", "Detail", ref ds, "");
				}

			}
			Console.WriteLine($"DataSet parse finished in {sw.Elapsed.TotalSeconds.ToString("#.#")}s");
			return retval;
		}

		private bool jsonDatasource(string json)
		{
			var sw = Stopwatch.StartNew();
			try
			{
				if (_debug) Utils.logMemoryUsage("DS06");
				if (inferJSONSchema) jsonDatasourceInfer(json);
				else
				{
					jsonDS = new JsonDataSource() { Name = "M4Data_JSON", SchemaDiscoveryMaxItemCount = 1 };
					jsonDS.JsonSource = new CustomJsonSource(json);

					if (jsonSchema != null)
					{
						if (!string.IsNullOrEmpty(attachNodeStr))
						{
							var nn = JSNode.Deserialize(attachNodeStr, false);
							DevExpress.DataAccess.Node<JsonNode>[] jsonNode = new DevExpress.DataAccess.Node<JsonNode>[] { nn };
							var childs = jsonSchema.Children.ElementAt(0).Children.Where(pp => pp.Value.Name != "attachs").ToArray();
							jsonSchema.Children.ElementAt(0).AbandonChildren();
							jsonSchema.Children.ElementAt(0).AddChildren(childs);
							jsonSchema.Children.ElementAt(0).AddChildren(jsonNode);
						}
						jsonDS.Schema = jsonSchema;
					}

					jsonDS.Fill();
					if (_debug) Utils.logMemoryUsage("DS07");
				}

			}
			catch (Exception ex)
			{
				var errorMsg = $"[jsonDatasource] Error when creating JSON datasource\n  =>{ex.Message}";
				throw new JsonException(errorMsg, ex);
			}
			Console.WriteLine($"jsonDatasource finished in {sw.Elapsed.TotalSeconds.ToString("#.#")}s");
			return true;
		}

		private bool jsonDatasourceInfer(string json)
		{
			var sw = Stopwatch.StartNew();
			try
			{
				var sw1 = Stopwatch.StartNew();
				if (isQRD)
                {
					JObject jobject = JObject.Parse(json);
					var flat = JSONFlattener.Flatten(jobject);
					Console.WriteLine($"Flatten finished {flat.Keys.Count} in {sw1.Elapsed.TotalSeconds.ToString("#.#")}s");
					sw1 = Stopwatch.StartNew();
					JObject unflat = JSONFlattener.Unflatten(flat);
					Console.WriteLine($"UnFlatten finished in {sw1.Elapsed.TotalSeconds.ToString("#.#")}s");
					sw1 = Stopwatch.StartNew();
					string flatJson = JsonConvert.SerializeObject(unflat);
					Console.WriteLine($"Serialize finished in {sw1.Elapsed.TotalSeconds.ToString("#.#")}s");

					jsonDS = new JsonDataSource() { Name = "M4Data_JSON", SchemaDiscoveryMaxItemCount = 10 };
					jsonDS.JsonSource = new CustomJsonSource(flatJson);

					//var newjson = JsonConvert.SerializeObject(JObject.Parse(json));
					//jsonDS.JsonSource = new CustomJsonSource(newjson);

					/*JsonSerializerSettings jsettings = new JsonSerializerSettings()
					{
						DateTimeZoneHandling = isDateOffset ? DateTimeZoneHandling.RoundtripKind : DateTimeZoneHandling.Local
					};
					var obj = JsonConvert.DeserializeObject<dynamic>(Json, jsettings);
					JsonSchemaNode schema = Json2SchemaEx(obj, "root");
					var flat = DeserializeAndFlatten(Json);*/
					//jsonDS.Schema = schema;
					//jsonDS.Name = "sssss";
					/*var root = new JsonSchemaNode(new JsonNode("root", true));
					var customers = new JsonSchemaNode(new JsonNode("data", true, JsonNodeType.Object));
					root.AddChildren(new[] { customers });
					jsonDS.Schema = root;*/

					//var schema = JsonSchema4.FromSampleJson(json);
					//var schemaStr = schema.ToJson(Newtonsoft.Json.Formatting.Indented);

                }
				else
                {
					jsonDS = new JsonDataSource() { Name = "M4Data_JSON", SchemaDiscoveryMaxItemCount = 1 };
					jsonDS.JsonSource = new CustomJsonSource(json);
                }


				jsonDS.Fill();
				Console.WriteLine($"Fill jsonds finished in {sw1.Elapsed.TotalSeconds.ToString("#.#")}s");

				try
				{
					if (jsonDS.Schema != null)
					{
						sw1 = Stopwatch.StartNew();
						var jjds = new JsonDataSource() { Name = "M4Data_JSON", SchemaDiscoveryMaxItemCount = 10 };
						jjds.FillError += (s, e) => {
							e.Handled = true;
							if (e.Exception != null) {
								warnings.Add($"[jsonDSInfer] {e.Exception.Message}");
							}
						};
						jjds.JsonSource = new CustomJsonSource(json);
						var schema = UpdateSchema(jsonDS.Schema);
						Console.WriteLine($"update schema finished in {sw1.Elapsed.TotalSeconds.ToString("#.#")}s");

						//var flat = FlattenJson(json);
						//SerializeSchema(schema);
						sw1 = Stopwatch.StartNew();
						jjds.Schema = schema;
						jjds.Fill();
						jsonDS = jjds;
						Console.WriteLine($"fill jsonds with schema finished in {sw1.Elapsed.TotalSeconds.ToString("#.#")}s");

					}
				}
				catch (Exception ex)
				{
					var errorMsg = $"[jsonDSInfer] Error when creating JSON datasource with schema\n  =>{ex.Message}";
					Console.WriteLine(errorMsg);
					throw new JsonException(errorMsg, ex);
				}

			}
			catch (Exception ex)
			{
				if (ex.GetType().Name == "JsonException") throw;
				var errorMsg = $"[jsonDaSInfer] Error when creating JSON datasource\n  =>{ex.Message}";
				throw new JsonException(errorMsg, ex);
			}
			Console.WriteLine($"jsonDSInfer finished in {sw.Elapsed.TotalSeconds.ToString("#.#")}s");
			return true;
		}

		/*public void SerializeSchema(JsonSchemaNode jsnode)
		{
			var xmlstr = JSNode.Serialize(jsnode);
			Console.WriteLine(xmlstr);

			var schema = JSNode.Deserialize(xmlstr, false);
			Console.WriteLine("schema");
			//XmlSerializer x = new XmlSerializer(typeof(JsonSchemaNode));
			//MemoryStream st = new MemoryStream();
			//TextWriter writer = new StreamWriter(st);
			//x.Serialize(writer, jsnode);

			//XmlSerializer x2 = new XmlSerializer(typeof(JsonSchemaNode));
			//JsonSchemaNode dd = (JsonSchemaNode)x.Deserialize(st);

			//st.ToString();

			//IFormatter f1 = new BinaryFormatter();
			//MemoryStream st = new MemoryStream();
			//f1.Serialize(st, jsnode);

			//IFormatter f2 = new BinaryFormatter();
			//JsonSchemaNode nn = (JsonSchemaNode)f2.Deserialize(st);
			//st.ToString();
		}*/

		private JsonSchemaNode UpdateSchema(JsonSchemaNode node)
		{
			if (node.Nodes != null)
			{
				foreach (JsonSchemaNode subnode in node.Nodes)
				{
					//Console.WriteLine(subnode.Name);
					if (subnode.NodeType != JsonNodeType.Property) UpdateSchema(subnode);
					else
					{
						//Console.WriteLine($"Property:{subnode.Name}, type: {subnode.Type.Name}");
						if (isNumberType(subnode.Type.FullName))
							subnode.Type = typeof(double?);
						else if (subnode.Type.FullName.Contains("DateTime"))
							subnode.Type = typeof(DateTime?);
						else if (subnode.Type == typeof(bool))
							subnode.Type = typeof(bool?);
					}
				}
			}
			return node;
		}

		private bool isNumberType(string fullname)
		{
			return fullname.Contains("Int16") || fullname.Contains("Int32") || fullname.Contains("Int64");
		}

		private static Dictionary<string, JToken> FlattenJson(string jsonstr)
		{
			Regex ptrn = new Regex("(\\[[0-9]+\\])");
			JObject jobject = JObject.Parse(jsonstr);

			return jobject.Descendants()
				.Where(j => j.Children().Count() == 0)
				.Aggregate(
					new Dictionary<string, JToken>(),
					(props, jtoken) =>
					{
						string dPath = ptrn.Replace(jtoken.Path, "[0]");
						if (props.Keys.Contains(dPath))
						{
							JToken existing = props[dPath];
							if ((existing.Type == JTokenType.Null && jtoken.Type != JTokenType.Null) || (existing.Type == JTokenType.Array && !existing.HasValues && jtoken.HasValues))
							{
								props[dPath] = jtoken;
							}
						}
						else props.Add(jtoken.Path, jtoken);
						return props;
					});
		}

		public static List<Tuple<string,string>> GetCultureList(){
			List<Tuple<string,string>> ret = new List<Tuple<string,string>>();
			List<string> priority = new List<string>(){"ms-MY","en-GB","en-US","en-MY"};
			CultureInfo[] cinfo = CultureInfo.GetCultures(CultureTypes.AllCultures & ~CultureTypes.NeutralCultures);
			foreach (CultureInfo cul in cinfo)
			{
				ret.Add(new Tuple<string, string>(cul.Name, cul.DisplayName));
			}
			foreach (string name in priority)
			{
				int idx = ret.FindIndex(c => c.Item1 == name);
				if (idx > -1)
				{
					var item = ret[idx];
					ret.RemoveAt(idx);
					ret.Insert(0, item);
				}
			}
			return ret;
		}
		public static Dictionary<string, string> GetCultureListAlt()
		{
			Dictionary<string, string> ret = new Dictionary<string, string>();
			List<string> priority = new List<string>() { "ms-MY", "en-GB", "en-US", "en-MY" };
			CultureInfo[] cinfo = CultureInfo.GetCultures(CultureTypes.AllCultures & ~CultureTypes.NeutralCultures);
			foreach (CultureInfo cul in cinfo)
			{
				ret.Add(cul.Name, cul.DisplayName);
			}
			return ret;
		}

		public DataSet test()
		{
			/*var ds = new DataSet();
			if (!string.IsNullOrEmpty(Json))
			{
				var obj = JsonConvert.DeserializeObject<dynamic>(Json);
				data = (JObject)obj;
				JsonRoot = ((string)obj.GetType().ToString()).Contains("JObject")
					? ((JProperty)((JToken)obj).First).Name
					: "root";
				DataHelpers.BuildNFillDataset(((JObject)data)[JsonRoot], JsonRoot, ref ds);
			}*/
			DeserializeJson();

			var ds1 = ReadDataFromJson(Json);
			var ds2 = new DataSet();
			var success = ManualDSParse(ref ds2);

			return ds1;
		}

		private static DataSet ReadDataFromJson(String jsonString)
		{
			//// Using XML as an interface of deserializing
			var xd = new XmlDocument();

			//// Note:Json convertor needs a json with one node as root
			jsonString = "{ \"rootNode\": {" + jsonString.Trim().TrimStart('{').TrimEnd('}') + @"} }";
			//// Now it is secure that we have always a Json with one node as root
			xd = JsonConvert.DeserializeXmlNode(jsonString);

			//// DataSet is able to read from XML and return a proper DataSet
			var result = new DataSet();
			var node = new XmlNodeReader(xd);
			result.ReadXml(node);
			return result;
		}

		/* public static TreeNode Json2Tree(string json)
		{
			var obj = JsonConvert.DeserializeObject<dynamic>(json);
			return Json2Tree(obj);
		}

		public static TreeNode Json2Tree(JObject obj)
		{
			//create the parent node
			TreeNode parent = new TreeNode();
			//loop through the obj. all token should be pair<key, value>
			foreach (var token in obj)
			{
				//change the display Content of the parent
				parent.Text = token.Key.ToString();
				//create the child node
				TreeNode child = new TreeNode();
				child.Text = token.Key.ToString();
				//check if the value is of type obj recall the method
				if (token.Value.Type.ToString() == "Object")
				{
					// child.Text = token.Key.ToString();
					//create a new JObject using the the Token.value
					JObject o = (JObject)token.Value;
					//recall the method
					child = Json2Tree(o);
					child.Text = token.Key.ToString();
					//add the child to the parentNode
					parent.Nodes.Add(child);
				}
				//if type is of array
				else if (token.Value.Type.ToString() == "Array")
				{
					int ix = -1;
					//  child.Text = token.Key.ToString();
					//loop though the array
					foreach (var itm in token.Value)
					{
						//check if value is an Array of objects
						if (itm.Type.ToString() == "Object")
						{
							TreeNode objTN = new TreeNode();
							//child.Text = token.Key.ToString();
							//call back the method
							ix++;

							JObject o = (JObject)itm;
							objTN = Json2Tree(o);
							objTN.Text = token.Key.ToString() + "[" + ix + "]";
							child.Nodes.Add(objTN);
							//parent.Nodes.Add(child);
						}
						//regular array string, int, etc
						else if (itm.Type.ToString() == "Array")
						{
							ix++;
							TreeNode dataArray = new TreeNode();
							foreach (var data in itm)
							{
								dataArray.Text = token.Key.ToString() + "[" + ix + "]";
								dataArray.Nodes.Add(data.ToString());
							}
							child.Nodes.Add(dataArray);
						}

						else
						{
							child.Nodes.Add(itm.ToString());
						}
					}
					parent.Nodes.Add(child);
				}
				else
				{
					//if token.Value is not nested
					// child.Text = token.Key.ToString();
					//change the value into N/A if value == null or an empty string
					if (token.Value.ToString() == "")
						child.Nodes.Add("N/A");
					else
					{
						child.Nodes.Add(token.Value.ToString());
						//child.Nodes.Add($"{token.Value.ToString()} <{token.Value.Type.ToString()}>");
					}
					parent.Nodes.Add(child);
				}
			}
			return parent;
		} */

		public static JsonSchemaNode Json2Schema(JObject obj, string key = "data")
		{
			JsonSchemaNode parent = new JsonSchemaNode();
			try
			{
				parent.NodeType = JsonNodeType.Object;
				parent.Name = parent.DisplayName = key;

				foreach (var token in obj)
				{
					JsonSchemaNode child = new JsonSchemaNode();
					child.Name = child.DisplayName = token.Key.ToString();
					if (token.Value.Type.ToString() == "Object")
					{

					}
					else if (token.Value.Type.ToString() == "Array")
					{

					}
					else //token is value
					{

					}

				}
			}
			catch (Exception ex)
			{
				Console.WriteLine($"Json2Schema: {ex.Message}, stack: {ex.StackTrace}");
			}

			return parent;
		}

		public static JsonSchemaNode Json2SchemaEx(JToken obj, string key = "data")
		{
			JsonSchemaNode parent = new JsonSchemaNode();
			try
			{
				bool isObject = obj.Type == JTokenType.Object, isArray = obj.Type == JTokenType.Array, isNull = obj.Type == JTokenType.Null;
				bool isValue = !isObject && !isArray && !isNull;
				parent.Name = parent.DisplayName = key;

				if (isObject)
				{
					parent.NodeType = JsonNodeType.Object;
					foreach (var token in (obj as JObject))
					{
						JsonSchemaNode child = Json2SchemaEx(token.Value, token.Key);
						parent.AddChildren(new[] { child });
					}
				}
				else if (isArray)
				{
					parent.NodeType = JsonNodeType.Array;
					var arr = (obj as JArray).First;
					if (arr != null)
					{
						JsonSchemaNode child = Json2SchemaEx(arr, "aaa");
						parent.AddChildren(new[] { child });
					}
				}
				else
				{

					parent.NodeType = JsonNodeType.Property;
					var val = (obj as JValue).Value;
					parent.Type = val != null ? val.GetType() : typeof(string);
				}
			}
			catch (Exception ex)
			{
				Console.WriteLine($"Json2SchemaEx: {ex.Message}, stack: {ex.StackTrace}");
			}

			return parent;
		}

		public static Dictionary<string, object> DeserializeAndFlatten(string json)
		{
			Dictionary<string, object> dict = new Dictionary<string, object>();
			JToken token = JToken.Parse(json);
			FillDictionaryFromJToken(dict, token, "");
			return dict;
		}

		private static void FillDictionaryFromJToken(Dictionary<string, object> dict, JToken token, string prefix)
		{
			switch (token.Type)
			{
				case JTokenType.Object:
					foreach (JProperty prop in token.Children<JProperty>())
					{
						FillDictionaryFromJToken(dict, prop.Value, Join(prefix, prop.Name));
					}
					break;

				case JTokenType.Array:
					int index = 0;
					foreach (JToken value in token.Children())
					{
						FillDictionaryFromJToken(dict, value, Join(prefix, index.ToString()));
						index++;
					}
					break;

				default:
					dict.Add(prefix, ((JValue)token).Value);
					break;
			}
		}

		private static string Join(string prefix, string name)
		{
			return (string.IsNullOrEmpty(prefix) ? name : prefix + "." + name);
		}


		private bool XMLToDSParse(string json, ref DataSet ds)
		{
			var retval = false;
			try
			{
				XmlDocument doc = JsonConvert.DeserializeXmlNode(Json);
				/*var stringWriter = new StringWriter();
				var xmlTextWriter = XmlWriter.Create(stringWriter);
				doc.WriteTo(xmlTextWriter);
				xmlTextWriter.Flush();
				var xmlStr = stringWriter.GetStringBuilder().ToString();*/

				XmlReader xmlReader = new XmlNodeReader(doc);

				ds.ReadXml(xmlReader, XmlReadMode.InferSchema);
				retval = true;
			}
			catch (Exception e)
			{
				Console.WriteLine(e);
			}

			return retval;
		}
		//private void DeserializeJsonFast()
		//{
		//	//dynamic obj = fastJSON.JSON.ToDynamic(Json);
		//	//var obj2 = fastJSON.JSON.ToObject<DataSet>($"[{Json}]");
		//}

		private void datasetTest()
		{
			try
			{
				var dst = new DataSet();

				var root = new DataTable("root");
				root.Columns.Add(new DataColumn("Id", typeof(int)));
				root.Columns.Add(new DataColumn("name", typeof(string)));
				dst.Tables.Add(root);

				root.Rows.Add(1, "root1");
				root.Rows.Add(2, "root2");

				var dt1 = new DataTable("dt1");
				dt1.Columns.Add(new DataColumn("Id", typeof(int)));
				dt1.Columns.Add(new DataColumn("pId", typeof(int)));
				dt1.Columns.Add(new DataColumn("name", typeof(string)));
				dst.Tables.Add(dt1);
				dst.Relations.Add("root-dt1", dt1.Columns["pId"], root.Columns["Id"]);

				var dt2 = new DataTable("dt2");
				dt2.Columns.Add(new DataColumn("Id", typeof(int)));
				dt2.Columns.Add(new DataColumn("pId", typeof(int)));
				dt2.Columns.Add(new DataColumn("name", typeof(string)));
				dst.Tables.Add(dt2);
				dst.Relations.Add("root-dt2", dt2.Columns["pId"], root.Columns["Id"]);

				dt1.Rows.Add(1, 1, "dt1-1");
			}
			catch (Exception e)
			{
				Console.WriteLine(e);
				throw;
			}
		}
	}

	public class M4Data : JsonDataSource
	{
		public override string Name { get => base.Name; set => base.Name = value; }
	}

	[Serializable]
	public class JSNode
	{
		public string Name { get; set; }
		public string DisplayName { get; set; }
		public string NodeType { get; set; }
		public string Type { get; set; }
		public List<JSNode> Nodes { get; set; }

		/*public static string Serialize(JsonSchemaNode jschemanode)
		{
			JSNode node = ToJSNode(jschemanode);
			XmlSerializer x = new XmlSerializer(typeof(JSNode));
			MemoryStream st = new MemoryStream();
			TextWriter writer = new StreamWriter(st);
			x.Serialize(writer, node);

			//XmlSerializer x2 = new XmlSerializer(typeof(JSNode));
			//JSNode dd = (JSNode)x.Deserialize(st);

			return Encoding.UTF8.GetString(st.ToArray());
		}*/

		/*public static void Serialize(JsonSchemaNode jschemanode, string ffn)
		{
			JSNode node = ToJSNode(jschemanode);
			XmlSerializer x = new XmlSerializer(typeof(JSNode));
			using (TextWriter writer = new StreamWriter(ffn))
				x.Serialize(writer, node);
		}*/

		public static void Serialize(JSNode jsnode, string ffn)
		{
			//var jschemanode = FromJSNode(jsnode);
			//JSNode node = ToJSNode(jschemanode);
			XmlSerializer x = new XmlSerializer(typeof(JSNode));
			using (TextWriter writer = new StreamWriter(ffn))
				x.Serialize(writer, jsnode);
		}

		/*public static void Serialize(JsonSchemaNode jschemanode, JsonSchemaNode lttrheadSchema, string ffn)
		{
			var root = jschemanode.Children.ToList();
			var data = root[0];
			var items = data.Children.Where(nn => (new String[] { "body", "meta", "_settings", "lang"}).Contains(nn.Value.Name));
			lttrheadSchema.Children.ElementAt(0).AddChildren(items.ToArray());
			//var body = list
			JSNode node = ToJSNode(lttrheadSchema);
			XmlSerializer x = new XmlSerializer(typeof(JSNode));
			using (TextWriter writer = new StreamWriter(ffn))
				x.Serialize(writer, node);
		}*/

		/*public static string Serialize(JsonSchemaNode jschemanode, JsonSchemaNode lttrheadSchema)
		{
			var root = jschemanode.Children.ToList();
			var data = root[0];
			var items = data.Children.Where(nn => (new String[] { "body", "meta", "_settings", "lang" }).Contains(nn.Value.Name));
			lttrheadSchema.Children.ElementAt(0).AddChildren(items.ToArray());
			//var body = list
			JSNode node = ToJSNode(lttrheadSchema);
			XmlSerializer x = new XmlSerializer(typeof(JSNode));
			MemoryStream st = new MemoryStream();
			TextWriter writer = new StreamWriter(st);
			x.Serialize(writer, node);
			var schemastr = Encoding.UTF8.GetString(st.ToArray());
			return schemastr;
		}*/

		public static void Serialize(JSNode jsnode, JsonSchemaNode lttrheadSchema, string ffn)
		{
			/*var jschemanode = FromJSNode(jsnode);
			var root = jschemanode.Children.ToList();
			var data = root[0];
			var items = data.Children.Where(nn => (new String[] { "body", "meta", "_settings" }).Contains(nn.Value.Name));
			lttrheadSchema.Children.ElementAt(0).AddChildren(items.ToArray());*/

			var lttrjsnode = ToJSNode(lttrheadSchema);
			lttrjsnode.Nodes[0].Nodes = lttrjsnode.Nodes[0].Nodes.Where(nn => !(new String[] { "body", "meta", "_settings", "lang" }).Contains(nn.Name)).ToList();

			var items = jsnode.Nodes[0].Nodes.Where(nn => (new String[] { "body", "meta", "_settings", "lang" }).Contains(nn.Name)).ToList();
			lttrjsnode.Nodes[0].Nodes.AddRange(items);
			//var body = list
			//JSNode node = ToJSNode(lttrheadSchema);

			XmlSerializer x = new XmlSerializer(typeof(JSNode));
			using (TextWriter writer = new StreamWriter(ffn))
				x.Serialize(writer, lttrjsnode);
		}

		public static JsonSchemaNode Deserialize(string ffn, bool isFile = true)
		{
			try
			{
				JsonSchemaNode schema;
				if (isFile)
				{
					if (!File.Exists(ffn)) return null;
					XmlSerializer x = new XmlSerializer(typeof(JSNode));
					using (FileStream st = new FileStream(ffn, FileMode.Open, FileAccess.Read))
					{
						JSNode node = (JSNode)x.Deserialize(st);
						schema = FromJSNode(node);
					}
					return schema;

				}
				else
				{
					XmlSerializer x = new XmlSerializer(typeof(JSNode));
					using (TextReader reader = new StringReader(ffn))
					{
						JSNode node = (JSNode)x.Deserialize(reader);
						schema = FromJSNode(node);
					}
					return schema;
				}
			}
			catch (Exception ex)
			{
				Console.WriteLine($"JSNode Deserialize: {ex.Message}, {ex.StackTrace}");
			}
			return null;

		}

		public static JSNode DeserializeAsJSNode(string ffn, bool isFile = true)
		{
			try
			{
				JSNode schema;
				if (isFile)
				{
					if (!File.Exists(ffn)) return null;
					XmlSerializer x = new XmlSerializer(typeof(JSNode));
					using (FileStream st = new FileStream(ffn, FileMode.Open, FileAccess.Read))
					{
						schema = (JSNode)x.Deserialize(st);
					}
					return schema;

				}
				else
				{
					XmlSerializer x = new XmlSerializer(typeof(JSNode));
					using (TextReader reader = new StringReader(ffn))
					{
						schema = (JSNode)x.Deserialize(reader);
					}
					return schema;
				}
			}
			catch (Exception ex)
			{
				Console.WriteLine($"JSNode Deserialize: {ex.Message}, {ex.StackTrace}");
			}
			return null;

		}

		public static JSNode ToJSNode(JsonSchemaNode jschemanode)
		{
			JSNode node = new JSNode() { DisplayName = jschemanode.Name, Name = jschemanode.Name, NodeType = jschemanode.NodeType.ToString() };
			if (jschemanode.NodeType == JsonNodeType.Property) node.Type = jschemanode.Type.AssemblyQualifiedName;
			if (jschemanode.NodeType == JsonNodeType.Array )//&& jschemanode.Type.AssemblyQualifiedName.Contains("mscorlib")
			{
				node.Type = jschemanode.Type.AssemblyQualifiedName;
				if (!node.Type.Contains("mscorlib"))
				{
					//Console.WriteLine("no core lib");
					node.Type = "System.Object[], mscorlib, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089";
				}
			}
			node.Nodes = new List<JSNode>();
			if (jschemanode.Nodes != null)
			{
				foreach (JsonSchemaNode item in jschemanode.Nodes)
				{
					node.Nodes.Add(ToJSNode(item));
				}
			}
			return node;
		}

		public static JsonSchemaNode FromJSNode(JSNode node)
		{
			JsonNodeType nt = JsonNodeType.Object;
			Enum.TryParse<JsonNodeType>(node.NodeType, true, out nt);

			JsonSchemaNode schema = new JsonSchemaNode() { Name = node.Name, DisplayName = node.DisplayName, NodeType = nt };
			if (nt == JsonNodeType.Property || (nt == JsonNodeType.Array && node.Type != null))
			{
				Type tt = System.Type.GetType(node.Type);
				schema.Type = tt;
			}
			List<JsonSchemaNode> children = new List<JsonSchemaNode>();
			foreach (JSNode item in node.Nodes)
			{
				//schema.Nodes.Add(FromJSNode(item));
				children.Add(FromJSNode(item));
			}
			if (children.Count > 0) schema.AddChildren(children.ToArray());
			return schema;
		}

		public static JSNode DoMerge(JSNode newschema, JSNode existschema)
		{
			if (newschema == null || existschema == null) return null;
			foreach (JSNode n in newschema.Nodes)
			{
				var match = FindNode(n, existschema.Nodes);
				if (match == null)
					existschema.Nodes.Add(n);
				else
				{
					if (match.Nodes.Count > 0)
						DoMerge(n, match);
					else
					{
						//Console.WriteLine("no children");
						if (match.Type != n.Type)
						{
							existschema.Nodes.Remove(match);
							existschema.Nodes.Add(n);
						}
						if (n.NodeType == "Object" && n.Nodes.Count > 0)
						{
							existschema.Nodes.Remove(match);
							existschema.Nodes.Add(n);
						}
					}

				}
			}

			return existschema;
		}

		public static JSNode FindNode(JSNode source, List<JSNode> targets)
		{
			JSNode n = null;
			foreach (JSNode node in targets)
			{
				if (source.Name == node.Name)
				{
					n = node;
					break;
				}
			}
			return n;
		}

	}
}
