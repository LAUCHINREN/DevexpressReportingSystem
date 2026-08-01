using System;
using System.Collections.Generic;
using System.Data;
using System.Data.OleDb;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Web;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace ReportLib.Lib
{

	public class DataHelpersOld
	{
		public static void BuildDataSet(JToken data, string dataname, ref DataSet ds, string pId = "", DataColumn pIdCol = null)
		{
			try
			{
				//var pIdName = pId + "_Id";
				var pIdName = "PId";
				var idCol = "_rowid";
				DataTable dt = null;
				var tablename = dataname;

				//create new datatable
				if (data != null && data.GetType() != typeof(JArray))
				{
					try
					{
						/*dt = ds.Tables.Contains(dataname) ? ds.Tables[dataname] : new DataTable(dataname);
						if (!ds.Tables.Contains(dataname)) ds.Tables.Add(dt);
						if (!string.IsNullOrEmpty(pId) && pIdCol != null)
						{
							//if (!dt.Columns.Contains(pIdName)) dt.Columns.Add(pIdName,typeof(string));
							if (!dt.Columns.Contains(pIdName)) dt.Columns.Add(pIdName, pIdCol.DataType);
							if (!ds.Relations.Contains(dataname)) ds.Relations.Add(dataname, pIdCol, dt.Columns[pIdName]);
							//if (!ds.Relations.Contains(pId + "-" + dataname) ) ds.Relations.Add(pId + "-" + dataname, pIdCol, dt.Columns[pIdName]);
						}*/
						/*if (ds.Tables.Contains(tablename))
							tablename = pId + "-" + tablename;
						dt = new DataTable(tablename);

						if (!ds.Tables.Contains(tablename)) ds.Tables.Add(dt);
						if (!string.IsNullOrEmpty(pId) && pIdCol != null)
						{
							if (!dt.Columns.Contains(pIdName)) dt.Columns.Add(pIdName, pIdCol.DataType);
							if (!ds.Relations.Contains(tablename)) ds.Relations.Add(tablename, pIdCol, dt.Columns[pIdName]);
						}*/
						dt = CreateDataTable(ds, pId, pIdCol, tablename, pIdName);

					}
					catch (Exception e2)
					{
						Console.WriteLine("Error create datatable: {0} {1}", e2.Message, e2.StackTrace);
					}
				}

				if (data != null && data.GetType() == typeof(JObject) && dt != null) //data is JObject
				{
					//Console.WriteLine("token is JObject");
					//find id col
					//add id column if not available
					/*var idCol = "";
					var keylist = ((JObject)data).Properties().Select(property => property.Name);
					var selId = keylist.Intersect(new[] { "id", "Id", "ID", "iD" }).ToList();
					if (selId.Any())
					{
						idCol = selId[0];
						if (!dt.Columns.Contains(idCol)) dt.Columns.Add(idCol, typeof(string));
					}
					else
					{
						idCol = "Id";
						dt.Columns.Add(idCol, typeof(string));

					}*/
					dt.Columns.Add(idCol, typeof(string)); //create unique id column

					//var t = data.Except(data[idCol]);
					foreach (JToken tok in data)
					{
						if (tok.GetType() == typeof(JValue))
						{
							//Console.WriteLine("token is JValue");
						}
						else if (tok.GetType() == typeof(JObject))
						{
							//Console.WriteLine("token is JObject");
							BuildDataSet(tok, "", ref ds, dataname, dt.Columns[idCol]);
						}
						else if (tok.GetType() == typeof(JProperty))
						{
							//Console.WriteLine("token is JProperty");
							var theKey = ((JProperty)tok).Name;
							var val = ((JProperty)tok).Value;

							if (val.GetType() != typeof(JValue))
							{
								BuildDataSet(val, theKey, ref ds, dataname, dt.Columns[idCol]);
							}
							else
							{
								//Console.WriteLine(theKey + ": " + val.GetType());
								//if (!dt.Columns.Contains(dataName)) dt.Columns.Add(theKey, ((JValue)val).Value.GetType());

								//if (!string.IsNullOrEmpty(pId) && !dt.Columns.Contains(pIdName)) dt.Columns.Add(pIdName, typeof(int));

								var valType = ((JValue)val).Value != null ? ((JValue)val).Value.GetType() : typeof(string);
								//Console.WriteLine("token is JValue {0}, {1}", theKey, valType);
								if (!dt.Columns.Contains(theKey)) dt.Columns.Add(theKey, valType);
							}

						}
						else if (tok.GetType() == typeof(JArray))
						{
							//Console.WriteLine("token is JArray");
						}
					}
				}
				else if (data != null && data.GetType() == typeof(JArray))
				{
					try
					{
						//Console.WriteLine("token is JArray");
						var ar = ((JArray)data.DeepClone());

						var arItem = ar != null && ar.First != null ? ar.First.DeepClone() : null;
						if (arItem != null && arItem is JObject)
						{
							//var prop = ((JObject) arItem).Properties().Select(p => p.Name).OrderBy(s => s).ToList();
							var dic = GetJObjectSampleSet(ar);

							foreach (KeyValuePair<string, JToken> pair in dic)
							{
								arItem[pair.Key] = pair.Value;
							}
						}
						BuildDataSet(arItem, dataname, ref ds, pId, pIdCol);
					}
					catch (Exception e3)
					{
						Console.WriteLine("Error parsing array: {0} {1}", e3.Message, e3.StackTrace);
					}
				}
				else if (data != null && data.GetType() == typeof(JValue))
				{
					//Console.WriteLine("token is JValue {0}, {1}", dataname,((JValue)data).Value.GetType());

					if (dt != null && !dt.Columns.Contains("value")) dt.Columns.Add("value", ((JValue)data).Value.GetType());
				}


			}
			catch (Exception e1)
			{
				Console.WriteLine("Error building DS: {0} {1}", e1.Message, e1.StackTrace);
			}
		}

		private static DataTable CreateDataTable(DataSet ds, string pId, DataColumn pIdCol, string tablename, string pIdName)
		{
			if (ds.Tables.Contains(tablename))
				tablename = pId + "-" + tablename;
			var dt = new DataTable(tablename);

			if (!ds.Tables.Contains(tablename)) ds.Tables.Add(dt);
			if (!string.IsNullOrEmpty(pId) && pIdCol != null)
			{
				if (!dt.Columns.Contains(pIdName)) dt.Columns.Add(pIdName, pIdCol.DataType);
				if (!ds.Relations.Contains(tablename)) ds.Relations.Add(tablename, pIdCol, dt.Columns[pIdName]);
			}
			return dt;
		}

		private static JObject GetJObjectSampleSet(JArray jArray)
		{
			JObject retval = new JObject();
			var prop = new List<string>();
			foreach (JObject obj in jArray)
			{
				obj.Properties().Select(p => p.Name).ToList().ForEach(ss => { if (!prop.Contains(ss)) prop.Add(ss); });
			}

			foreach (string sp in prop)
			{
				var currentProp = retval.Properties().Select(p => p.Name).OrderBy(s => s).ToList();
				if (currentProp.Contains(sp))
					break;
				foreach (JObject obj in jArray)
				{
					var pval = obj[sp];
					switch (pval.Type)
					{
						case JTokenType.None:
							break;
						case JTokenType.Array:
							if ((pval != null && pval.HasValues))
							{
								if (!retval.Properties().Select(p => p.Name).Contains(sp))
								{
									retval.Add(sp, pval);
									break;
								}
							}
							break;
						case JTokenType.Object:
							break;
						case JTokenType.Null:
						case JTokenType.Undefined:
							break;
						default:
							if (!retval.Properties().Select(p => p.Name).Contains(sp))
							{
								retval.Add(sp, pval);
							}
							break;
					}
				}
			}
			return retval;
		}

		public static void FillDataSet(JToken data, string dataname, ref DataSet ds, string parentname, string parentId = "")
		{
			try
			{
				var pIdName = "PId";
				var idColName = "_rowid";
				//var dt = ds.Tables[dataname];

				DataTable dt = null;
				var joinDataname = parentname + "-" + dataname;
				if (ds.Tables.Contains(joinDataname))
					dt = ds.Tables[joinDataname];
				else if (ds.Tables.Contains(dataname))
					dt = ds.Tables[dataname];
				else
				{
					/*dt = new DataTable(joinDataname);
					 dt.Columns.Add(pIdName, typeof(string));
					 dt.Columns.Add("value", typeof(string));
					 ds.Tables.Add(dt);
					 if (!ds.Relations.Contains(joinDataname) && ds.Tables.Contains(parentname))
					 {
						 var pCol = ds.Tables[parentname];
						 var idcolList = (new[] {"id", "Id", "ID", "iD"}).ToList();
						 var pColIdname = "";
						 idcolList.ForEach(s =>
						 {
							 if (pCol.Columns.IndexOf(s) > -1) pColIdname = s;
						 });
						 ds.Relations.Add(joinDataname,ds.Tables[parentname].Columns[pColIdname] , dt.Columns[pIdName]);
					 }*/
					//dt = CreateDataTable(ds, parentname, ds.Tables[parentname].Columns["Id"], dataname, pIdName);
					if (data != null)
					{
						if (data.GetType() == typeof(JArray) && ((JArray)data).Count > 0)
							BuildDataSet(data.First, dataname, ref ds, parentname, ds.Tables[parentname].Columns[idColName]);
						else
							BuildDataSet(data, dataname, ref ds, parentname, ds.Tables[parentname].Columns[idColName]);
					}
					if (ds.Tables.Contains(dataname))
						dt = ds.Tables[dataname];
				}
				//var tablename = dt != null ? dt.TableName : "";

				if (data != null && data.GetType() == typeof(JObject))
				{
					//Console.WriteLine("token is JObject");

					if (dt != null)
					{
						var newRow = dt.NewRow();
						if (!string.IsNullOrEmpty(parentId) && dt.Columns.Contains("PId")) newRow["PId"] = parentId;
						try
						{
							//var rowId = 0;
							//var idCol = "Id";
							var gotId = false;

							var valuesList = data.Where(token => ((JProperty)token).Value.GetType() == typeof(JValue)).ToList();
							var nonValuesList = data.Except(valuesList).ToList();
							foreach (JProperty o in valuesList)
							{
								var theKey = ((JProperty)o).Name;
								var val = (JValue)((JProperty)o).Value;
								var jval = val.Value ?? "";
								//Console.WriteLine($"isJObject=>theKey: {theKey}, jval: {jval}, val type: {(jval != null ? jval.GetType().Name : string.Empty)}");
								//Console.WriteLine(theKey + ": " + val.GetType());
								//var valType = ((JValue)val).Value.GetType();
								var col = newRow.Table.Columns[theKey];
								var colType = col != null ? col.DataType : null;
								if (newRow[theKey] != null && jval != null && colType != null && jval.GetType().Name == colType.Name) newRow[theKey] = jval;
								/*if ((new[] { "id", "Id", "ID", "iD" }).Contains(theKey))
								{
									gotId = true;
									idCol = theKey;
								}*/
							}
							if (!gotId)
							{
								if (newRow.Table.Columns.Contains(idColName))
								{
									//newRow["Id"] = rowId.ToString();
									newRow[idColName] = newRow.Table.Rows.Count + 1;
									//idCol = "Id";
								}
							}
							dt.Rows.Add(newRow);
							foreach (var o in nonValuesList)
							{
								try
								{
									var theKey = ((JProperty)o).Name;
									var val = ((JProperty)o).Value;
									var valType = val.GetType();
									FillDataSet(val, theKey, ref ds, dataname, parentId: newRow[idColName].ToString());
								}
								catch (Exception e4)
								{
									Console.WriteLine("Error filling datatable: {0} {1}", e4.Message, e4.StackTrace);
								}
							}
						}
						catch (Exception e2)
						{
							Console.WriteLine("Error iterating JProperty: {0} {1}", e2.Message, e2.StackTrace);
						}
					}
					else
					{
						Console.WriteLine("FillDataSet=>token as JObject: datatable is null");
					}

				}
				else if (data != null && data.GetType() == typeof(JArray))
				{
					//Console.WriteLine("token is JArray");
					//var rowIdCount = 1;
					foreach (var row in data)
					{
						try
						{
							//var idCol = "Id";
							var gotId = false;
							var newRow = dt != null ? dt.NewRow() : null;
							if (dt != null && newRow != null && !String.IsNullOrEmpty(parentId) && dt.Columns.Contains(pIdName)) newRow[pIdName] = parentId;

							if (row.GetType() == typeof(JValue))
							{
								if (newRow != null)
								{
									newRow["value"] = ((JValue)row).Value;
									//newRow[0] = ((JValue)row).Value;
									dt.Rows.Add(newRow);
								}
								else
								{
									Console.WriteLine("FillDataSet=>token as JArray, row is JValue: newrow is null, datatable is possibly null");
								}
							}
							else if (row.GetType() == typeof(JObject))
							{
								if (newRow != null)
								{
									var valuesList = row.Where(token => ((JProperty)token).Value.GetType() == typeof(JValue)).ToList();
									var nonValuesList = row.Except(valuesList).ToList();
									foreach (JProperty o in valuesList)
									{
										var theKey = ((JProperty)o).Name;
										var val = (JValue)((JProperty)o).Value;
										var jval = val.Value ?? "";
										//Console.WriteLine($"isJObject=>theKey: {theKey}, jval: {jval}, val type: {(jval != null ? jval.GetType().Name : string.Empty)}");
										//Console.WriteLine(theKey + ": " + val.GetType());
										//var valType = ((JValue)val).Value.GetType();
										var col = newRow.Table.Columns[theKey];
										var colType = col != null ? col.DataType : null;
										if (newRow.Table.Columns.Contains(theKey) && jval != null && colType != null && jval.GetType().Name == colType.Name) newRow[theKey] = jval;
										//get rowid, if none then create one
										/*if ((new[] { "id", "Id", "ID", "iD" }).Contains(theKey))
										{
											gotId = true;
											idCol = theKey;
										}*/
									}

									if (!gotId)
									{
										if (newRow != null && newRow.Table.Columns.Contains(idColName))
										{
											//idCol = "Id";
											//newRow[idCol] = rowIdCount.ToString();
											//rowIdCount++;
											var rowId = newRow.Table.Rows.Count + 1;
											newRow[idColName] = rowId.ToString();
										}
									}
									if (dt != null && newRow != null)
										dt.Rows.Add(newRow);

									foreach (JProperty o in nonValuesList)
									{
										var theKey = ((JProperty)o).Name;
										var val = ((JProperty)o).Value;
										var valType = val.GetType();
										if ((valType == typeof(JArray) && val.First != null) | valType != typeof(JArray))
											FillDataSet(val, theKey, ref ds, dataname, parentId: newRow[idColName].ToString());
									}
								}
								else
								{
									Console.WriteLine("FillDataSet=>token as JArray, row is JObject: newrow is null, datatable is possibly null");
								}
							}
						}
						catch (Exception e3)
						{
							Console.WriteLine("Error inserting row from array: {0} {1}", e3.Message, e3.StackTrace);
						}
					}
				}
			}
			catch (Exception e1)
			{
				Console.WriteLine("Error Filling DS with data: {0} {1}", e1.Message, e1.StackTrace);
			}
		}

		/* public static void BuildNFillDataset(JToken data, string dataname, ref DataSet ds, string pId = "", DataColumn pIdCol = null)
		{
			try
			{
				DataTable dt = null;
				if (data != null && data.GetType() == typeof(JObject))
				{
					try
					{
						dt = ds.Tables.Contains(dataname) ? ds.Tables[dataname] : new DataTable(dataname);
						if (!ds.Tables.Contains(dataname)) ds.Tables.Add(dt);
						if (!string.IsNullOrEmpty(pId) && pIdCol != null)
						{
							//if (!dt.Columns.Contains(pIdName)) dt.Columns.Add(pIdName,typeof(string));
							if (!dt.Columns.Contains("pId")) dt.Columns.Add("pId", pIdCol.DataType);
							if (!ds.Relations.Contains(dataname)) ds.Relations.Add(dataname, pIdCol, dt.Columns["pId"]);
						}
					}
					catch (Exception e2)
					{
						Console.WriteLine("Error create datatable: {0} {1}", e2.Message, e2.StackTrace);
					}


					var notValue = new Dictionary<string, object>();
					var values = new Dictionary<string, object>();

					//build table
					var idCol = "Id";
					var idVal = 0;
					var idType = typeof(int);
					if (dt != null && !dt.Columns.Contains("Id")) dt.Columns.Add(idCol, idType);
					idType = dt != null ? dt.Columns[idCol].DataType : typeof(int);

					foreach (JProperty prop in data)
					{
						var thekey = prop.Name;
						var jval = prop.Value;

						var jvalType = jval != null ? jval.GetType() : typeof(string);
						if (jvalType == typeof(JObject) || jvalType == typeof(JArray))
						{
							notValue.Add(thekey, jval);
						}
						else
						{
							var valType = jval != null && jval.GetType() == typeof(JValue) ? ((JValue)jval).Value.GetType() : typeof(string);
							if (dt != null && !dt.Columns.Contains(thekey)) dt.Columns.Add(thekey, valType);
							values.Add(thekey, jval != null ? ((JValue)jval).Value : "");
						}
					}

					//enter value data
					DataRow newrow = dt != null ? dt.NewRow() : null;
					if (!values.Keys.Contains("Id") && newrow != null) newrow[idCol] = idVal;
					foreach (KeyValuePair<string, object> pair in values)
					{
						if (newrow != null && newrow.Table.Columns.Contains(pair.Key))
							newrow[pair.Key] = pair.Value;
					}
					if (dt != null) dt.Rows.Add(newrow);

					//handle non values
					foreach (KeyValuePair<string, object> pair in notValue)
					{
						BuildNFillDataset((JToken)pair.Value, pair.Key, ref ds, "pId", dt.Columns[idCol]);
					}

				}
				else //is JArray
				{
					try
					{
						if (data != null && ((JArray)data).Count > 0)
						{
							var first = data.First;
							if (first.GetType() != typeof(JValue))
							{
								//BuildNFillDataset((JToken)pair.Value, pair.Key, ref ds, "pId", dt.Columns[idCol]);
							}
							else
							{
								//create dt
								//build dt
								//populate dt
							}

						}
					}
					catch (Exception e1)
					{
						Console.WriteLine(e1);
					}

				}
			}
			catch (Exception e)
			{
				Console.WriteLine(e);
			}
		} */


		/* public static DataSet LoadFromRecordset(string path, string dataname = "Detail")
		{
			try
			{
				Connection oconn = new Connection();
				Recordset rs = new Recordset();
				//MemoryStream ms = new MemoryStream();
				Stream ast = new Stream();
				using (FileStream file = new FileStream(path, FileMode.Open, FileAccess.Read))
				{
					byte[] bytes = new byte[file.Length];
					file.Read(bytes, 0, (int)file.Length);
					//ms.Write(bytes, 0, (int)file.Length);
					ast.Open(Missing.Value, ConnectModeEnum.adModeUnknown, StreamOpenOptionsEnum.adOpenStreamUnspecified, "", "");
					ast.Type = StreamTypeEnum.adTypeBinary;
					ast.Write(bytes);
					ast.Position = 0;

				}

				rs.Open(ast, Missing.Value, CursorTypeEnum.adOpenUnspecified, LockTypeEnum.adLockUnspecified, -1);

				OleDbDataAdapter adapter = new OleDbDataAdapter();
				adapter.AcceptChangesDuringFill = false;
				adapter.MissingMappingAction = MissingMappingAction.Passthrough;
				adapter.MissingSchemaAction = MissingSchemaAction.AddWithKey;
				DataSet set = new DataSet(".");

				adapter.Fill(set, rs, dataname);

				return set;
			}
			catch (Exception e)
			{
				Console.WriteLine(e);
			}
			return null;
		} */

		public static DataSet ParseJsonData(JToken data, string dataname)
		{
			var ds = new DataSet();

			return ds;
		}
	}


}
