using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Linq;
using DevExpress.DataAccess.Json;
using System.Xml.Serialization;

namespace ReportLib.Lib
{
	[Serializable]
	public class JSNodeEx
	{
		public string Name { get; set; }
		public string DisplayName { get; set; }
		public string NodeType { get; set; }
		public string Type { get; set; }
		public List<string> path { get; set; }
		public string jpath { get; set; }
		public List<JSNodeEx> Nodes { get; set; }

		public static void Serialize(JSNode jsnode, string ffn)
		{
			//var jschemanode = FromJSNode(jsnode);
			//JSNode node = ToJSNode(jschemanode);
			XmlSerializer x = new XmlSerializer(typeof(JSNode));
			using (TextWriter writer = new StreamWriter(ffn))
				x.Serialize(writer, jsnode);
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
