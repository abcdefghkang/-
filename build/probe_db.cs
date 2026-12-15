using System;
using System.Data;
using System.Data.OleDb;

class ProbeDb
{
    static void Main(string[] args)
    {
        Console.WriteLine("CLR " + Environment.Version.ToString());
        Console.WriteLine("Is64BitProcess " + Environment.Is64BitProcess);
        string mdb = args.Length > 0 ? args[0] : "";
        Console.WriteLine("MDB " + mdb);
        string[] providers = new string[] {
            "Microsoft.ACE.OLEDB.12.0",
            "Microsoft.Jet.OLEDB.4.0"
        };
        foreach (string p in providers)
        {
            string conn = "Provider=" + p + ";Data Source=" + mdb + ";";
            try
            {
                using (OleDbConnection c = new OleDbConnection(conn))
                {
                    c.Open();
                    Console.WriteLine("PROVIDER OK " + p);
                    DataTable t = c.GetOleDbSchemaTable(OleDbSchemaGuid.Tables,
                        new object[] { null, null, null, "TABLE" });
                    foreach (DataRow r in t.Rows)
                    {
                        Console.WriteLine("TABLE " + r["TABLE_NAME"]);
                    }
                    c.Close();
                }
                return;
            }
            catch (Exception ex)
            {
                Console.WriteLine("PROVIDER FAIL " + p + " : " + ex.Message);
            }
        }
    }
}
