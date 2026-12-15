using System;
using System.Data;
using System.Data.OleDb;
using System.IO;
using System.Text;

// 把 TestData.mdb 所有表完整导出成 UTF-8 CSV，供协议信号对比分析
class DbExport
{
    static void Main(string[] args)
    {
        string mdb = args[0];
        string outdir = args[1];
        Directory.CreateDirectory(outdir);
        string cs = "Provider=Microsoft.ACE.OLEDB.12.0;Data Source=" + mdb + ";";
        using (OleDbConnection cn = new OleDbConnection(cs))
        {
            cn.Open();
            DataTable schema = cn.GetOleDbSchemaTable(OleDbSchemaGuid.Tables,
                new object[] { null, null, null, "TABLE" });
            foreach (DataRow tr in schema.Rows)
            {
                string table = tr["TABLE_NAME"].ToString();
                if (table.StartsWith("~") || table.StartsWith("MSys")) continue;
                string safe = table.Replace("/", "_").Replace("\\", "_").Replace(" ", "_");
                string sql = "SELECT * FROM [" + table + "]";
                using (OleDbDataAdapter da = new OleDbDataAdapter(sql, cn))
                {
                    DataTable dt = new DataTable();
                    da.Fill(dt);
                    string path = Path.Combine(outdir, safe + ".csv");
                    StringBuilder sb = new StringBuilder();
                    // 表头
                    for (int c = 0; c < dt.Columns.Count; c++)
                    {
                        if (c > 0) sb.Append(',');
                        sb.Append(Csv(dt.Columns[c].ColumnName));
                    }
                    sb.AppendLine();
                    foreach (DataRow row in dt.Rows)
                    {
                        for (int c = 0; c < dt.Columns.Count; c++)
                        {
                            if (c > 0) sb.Append(',');
                            sb.Append(Csv(row[c] == null || row[c] == DBNull.Value ? "" : row[c].ToString()));
                        }
                        sb.AppendLine();
                    }
                    File.WriteAllText(path, sb.ToString(), new UTF8Encoding(false));
                    Console.WriteLine(table + " => " + dt.Rows.Count + " rows");
                }
            }
            cn.Close();
        }
    }
    static string Csv(string s)
    {
        if (s.IndexOfAny(new char[] { ',', '"', '\r', '\n' }) < 0) return s;
        return "\"" + s.Replace("\"", "\"\"") + "\"";
    }
}
