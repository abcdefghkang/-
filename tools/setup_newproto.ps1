param([string]$Mdb)
$ErrorActionPreference = "Stop"
try {
  $c = New-Object System.Data.OleDb.OleDbConnection("Provider=Microsoft.ACE.OLEDB.12.0;Data Source=$Mdb")
  $c.Open()
  "ACE_OK: $Mdb"

  # 新协议版本表：登记 2019(J4900-2019-A) / 2034(2034全电台) 两套新版本。
  # 与 协议版本规则表(老7个版本)分开，互不干扰：老界面用老表，新界面用本表。
  try {
    $cmd = $c.CreateCommand()
    $cmd.CommandText = "DROP TABLE [新协议版本表]"
    $cmd.ExecuteNonQuery() | Out-Null
    "DROPPED_OLD"
  } catch { "NO_OLD_TABLE" }

  $cmd = $c.CreateCommand()
  $cmd.CommandText = "CREATE TABLE [新协议版本表] ([序号] INTEGER, [版本键] TEXT(20), [版本名称] TEXT(80), [429协议名] TEXT(60), [信号数] INTEGER, [位定义数] INTEGER, [说明] TEXT(200))"
  $cmd.ExecuteNonQuery() | Out-Null
  "CREATED"

  $rows = @(
    @(1,'2019','J4900-2019-A（2019新版）','J4900-2019-A',44,1408,'来自 成都联创思博/2019/J4900-2019-A通讯协议.docx；仅429通讯信号名称与老协议不同，其他链路不变'),
    @(2,'2034','2034全电台（2034新版）','2034全电台',47,1504,'来自 成都联创思博/2034/2034通讯协议/通信.docx；仅429通讯信号名称与老协议不同，其他链路不变')
  )
  foreach ($r in $rows) {
    $cmd = $c.CreateCommand()
    $cmd.CommandText = "INSERT INTO [新协议版本表] ([序号],[版本键],[版本名称],[429协议名],[信号数],[位定义数],[说明]) VALUES (?,?,?,?,?,?,?)"
    for ($i=0; $i -lt 7; $i++) { $null = $cmd.Parameters.AddWithValue("p$i", $r[$i]) }
    $cmd.ExecuteNonQuery() | Out-Null
  }
  "INSERTED: $($rows.Count) new-protocol versions"

  # 幂等确认 429 信号表/位定义表的数据统计
  $cmd = $c.CreateCommand()
  $cmd.CommandText = "SELECT COUNT(*) FROM [429协议信号表]"
  "429协议信号表行数=$($cmd.ExecuteScalar())"
  $cmd = $c.CreateCommand()
  $cmd.CommandText = "SELECT COUNT(*) FROM [429信号位定义表]"
  "429信号位定义表行数=$($cmd.ExecuteScalar())"

  $c.Close()
  "DONE"
} catch { "FAIL: " + $_.Exception.Message; exit 1 }
