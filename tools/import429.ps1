param([string]$Mdb, [string]$SignalsCsv, [string]$BitsCsv)
$ErrorActionPreference = "Stop"
Add-Type -AssemblyName Microsoft.VisualBasic

$conn = "Provider=Microsoft.ACE.OLEDB.12.0;Data Source=$Mdb"
$c = New-Object System.Data.OleDb.OleDbConnection($conn)
$c.Open()
function Exec-NonQuery([string]$sql) {
  $cmd = $c.CreateCommand(); $cmd.CommandText = $sql; [void]$cmd.ExecuteNonQuery()
}
function Add-Param($cmd, [string]$name, [string]$val) {
  $p = $cmd.CreateParameter(); $p.ParameterName = $name; $p.OleDbType = 130
  $p.Value = $val; [void]$cmd.Parameters.Add($p)
}
function Read-CsvRows([string]$path) {
  $p = New-Object Microsoft.VisualBasic.FileIO.TextFieldParser($path, [System.Text.Encoding]::UTF8)
  $p.TextFieldType = [Microsoft.VisualBasic.FileIO.FieldType]::Delimited
  $p.SetDelimiters(","); $p.HasFieldsEnclosedInQuotes = $true
  $rows = @()
  while (-not $p.EndOfData) { $rows += ,@($p.ReadFields()) }
  $p.Close(); return $rows
}

$tables = $c.GetSchema("Tables") | ForEach-Object { $_.TABLE_NAME }
if ($tables -notcontains "429协议信号表") {
  Exec-NonQuery "CREATE TABLE [429协议信号表] ([ID] COUNTER PRIMARY KEY, [协议] TEXT(100), [方向] TEXT(20), [标号OCT] TEXT(20), [信号名称] TEXT(255), [范围] TEXT(255), [单位] TEXT(100), [分辨率] TEXT(100), [周期ms] TEXT(50), [码制] TEXT(50), [信号类型] TEXT(50), [源] TEXT(100), [目标] TEXT(100), [说明] MEMO)"
  "CREATE 429协议信号表"
} else { Exec-NonQuery "DELETE FROM [429协议信号表]"; "CLEAR 429协议信号表" }

$insSig = "INSERT INTO [429协议信号表] ([协议],[方向],[标号OCT],[信号名称],[范围],[单位],[分辨率],[周期ms],[码制],[信号类型],[源],[目标],[说明]) VALUES (?,?,?,?,?,?,?,?,?,?,?,?,?)"
$rows = Read-CsvRows $SignalsCsv
$n = 0
for ($i = 1; $i -lt $rows.Count; $i++) {
  $cols = $rows[$i]
  if ($cols.Count -lt 4) { continue }
  $cmd = $c.CreateCommand(); $cmd.CommandText = $insSig
  for ($k = 0; $k -lt 13; $k++) {
    $v = if ($k -lt $cols.Count) { $cols[$k] } else { "" }
    Add-Param $cmd ("p"+$k) $v
  }
  [void]$cmd.ExecuteNonQuery(); $n++
}
"IMPORT signals=$n"

if ($tables -notcontains "429信号位定义表") {
  Exec-NonQuery "CREATE TABLE [429信号位定义表] ([ID] COUNTER PRIMARY KEY, [协议] TEXT(100), [方向] TEXT(20), [标号OCT] TEXT(20), [位] INTEGER, [说明] MEMO)"
  "CREATE 429信号位定义表"
} else { Exec-NonQuery "DELETE FROM [429信号位定义表]"; "CLEAR 429信号位定义表" }

$insBit = "INSERT INTO [429信号位定义表] ([协议],[方向],[标号OCT],[位],[说明]) VALUES (?,?,?,?,?)"
$rows2 = Read-CsvRows $BitsCsv
$nb = 0
for ($i = 1; $i -lt $rows2.Count; $i++) {
  $cols = $rows2[$i]
  if ($cols.Count -lt 5) { continue }
  $bit = 0; [void][int]::TryParse($cols[3].Trim(), [ref]$bit)
  $cmd = $c.CreateCommand(); $cmd.CommandText = $insBit
  Add-Param $cmd "p0" $cols[0].Trim(); Add-Param $cmd "p1" $cols[1].Trim()
  Add-Param $cmd "p2" $cols[2].Trim(); Add-Param $cmd "p3" ([string]$bit)
  Add-Param $cmd "p4" $cols[4].Trim()
  [void]$cmd.ExecuteNonQuery(); $nb++
}
"IMPORT bits=$nb"
$c.Close()
"DONE"
