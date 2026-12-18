param([string]$Mdb, [string]$Sql = "", [string]$Cols = "", [switch]$List, [switch]$Exec)
$ErrorActionPreference = "Stop"
try {
  $c = New-Object System.Data.OleDb.OleDbConnection("Provider=Microsoft.ACE.OLEDB.12.0;Data Source=$Mdb")
  $c.Open()
  "ACE_OK"
  if ($List) {
    $c.GetSchema("Tables") | Where-Object { $_.TABLE_NAME -notlike "MSys*" } | ForEach-Object { $_.TABLE_NAME }
  } elseif ($Cols) {
    $c.GetSchema("Columns") | Where-Object { $_.TABLE_NAME -eq $Cols } | ForEach-Object { "{0} | {1} | len={2}" -f $_.COLUMN_NAME, $_.DATA_TYPE, $_.CHARACTER_MAXIMUM_LENGTH }
  } elseif ($Exec) {
    $cmd = $c.CreateCommand(); $cmd.CommandText = $Sql
    $n = $cmd.ExecuteNonQuery(); "AFFECTED=$n"
  } elseif ($Sql) {
    $cmd = $c.CreateCommand()
    $cmd.CommandText = $Sql
    $r = $cmd.ExecuteReader()
    while ($r.Read()) {
      $vals = @()
      for ($i = 0; $i -lt $r.FieldCount; $i++) { $vals += [string]$r.GetValue($i) }
      ($vals -join " | ")
    }
    $r.Close()
  }
  $c.Close()
} catch { "ACE_FAIL: " + $_.Exception.Message; exit 1 }
