using System;
using System.Data;
using System.Data.OleDb;
using System.Text;

class ProbeSchema
{
    static void Main(string[] args)
    {
        string mdb = args[0];
        using (OleDbConnection c = new OleDbConnection("Provider=Microsoft.ACE.OLEDB.12.0;Data Source=" + mdb + ";"))
        {
            c.Open();
            DataTable tabs = c.GetOleDbSchemaTable(OleDbSchemaGuid.Tables, new object[] { null, null, null, "TABLE" });
            foreach (DataRow tr in tabs.Rows)
            {
                string name = (string)tr["TABLE_NAME"];
                Console.WriteLine("=== " + name + " ===");
                try
                {
                    using (OleDbDataAdapter da = new OleDbDataAdapter("SELECT * FROM [" + name + "]", c))
                    {
                        DataTable t = new DataTable();
                        da.Fill(t);
                        Console.WriteLine("ROWS " + t.Rows.Count + " COLS " + t.Columns.Count);
                        StringBuilder sb = new StringBuilder();
                        foreach (DataColumn col in t.Columns) sb.Append("[" + col.ColumnName + ":" + col.DataType.Name + "] ");
                        Console.WriteLine("COLS " + sb.ToString());
                        int n = Math.Min(3, t.Rows.Count);
                        for (int i = 0; i < n; i++)
                        {
                            sb.Length = 0;
                            foreach (DataColumn col in t.Columns)
                            {
                                string v = t.Rows[i][col] == DBNull.Value ? "" : t.Rows[i][col].ToString();
                                if (v.Length > 40) v = v.Substring(0, 40) + "...";
                                sb.Append("[" + v + "] ");
                            }
                            Console.WriteLine("ROW" + i + " " + sb.ToString());
                        }
                    }
                }
                catch (Exception ex) { Console.WriteLine("ERR " + ex.Message); }
            }
            c.Close();
        }
    }
}
