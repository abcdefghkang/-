param([string]$Mdb, [switch]$Force)
$ErrorActionPreference = "Stop"
# 把原 VI 里封装的老协议（协议版本规则表 7 个版本）按版本切分成独立的表写入 Access 协议库：
#   · 协议信号解析定义表_<版本键>  每版本一张，列结构与合并表 协议信号解析定义表 完全一致
#       版本键：全 / 1B / 128 / 20A / 20A_C / 2A（第7个按钮 429-88 写入键同为 2A，共用 2A 分表）
#   · 老协议版本表                 7 个版本总览（对仗 新协议版本表；收/发报文号、帧长、字段数、分表名）
# 已存在的分表默认不覆盖（保护手工修改）；-Force 才从合并表重建。
# 用法（32 位 PowerShell，ACE OLEDB 12.0 只有 32 位驱动）：
#   %WINDIR%\SysWOW64\WindowsPowerShell\v1.0\powershell.exe -File tools\split_old_proto.ps1 -Mdb 协议库\TestData.mdb
try {
  $c = New-Object System.Data.OleDb.OleDbConnection("Provider=Microsoft.ACE.OLEDB.12.0;Data Source=$Mdb")
  $c.Open()
  "ACE_OK: $Mdb"

  function Exec([string]$sql) {
    $cmd = $c.CreateCommand(); $cmd.CommandText = $sql
    $n = $cmd.ExecuteNonQuery(); return $n
  }
  function Scalar([string]$sql) {
    $cmd = $c.CreateCommand(); $cmd.CommandText = $sql
    return $cmd.ExecuteScalar()
  }
  function HasTable([string]$name) {
    $t = $c.GetSchema("Tables") | Where-Object { $_.TABLE_NAME -eq $name }
    return (@($t).Count -gt 0)
  }

  # 1) 读协议版本规则表（7 个老版本：名称 / 版本键 / 收报文号 / 收帧长 / 发报文号 / 发帧长 / 说明）
  $rules = @()
  $cmd = $c.CreateCommand()
  $cmd.CommandText = "SELECT [序号],[版本名称],[版本键],[收报文号],[收帧长],[发报文号],[发帧长],[说明] FROM [协议版本规则表] ORDER BY [序号]"
  $r = $cmd.ExecuteReader()
  while ($r.Read()) {
    $a = @("", "", "", "", "", "", "", "")
    for ($i = 0; $i -lt 8; $i++) { if (-not $r.IsDBNull($i)) { $a[$i] = ([string]$r.GetValue($i)).Trim() } }
    $rules += , $a
  }
  $r.Close()
  "rules=" + $rules.Count

  # 2) 每版本一张 协议信号解析定义表_<版本键>（按 收报文号 + 发报文号 从合并表切分）
  $seen = @{}
  foreach ($ru in $rules) {
    $key = $ru[2]; $rx = $ru[3]; $tx = $ru[5]
    if ($key.Length -eq 0) { continue }
    if ($seen.ContainsKey($key)) { "SKIP " + $key + " (同键，共用分表)"; continue }
    $seen[$key] = $true
    $tbl = "协议信号解析定义表_" + $key
    if (HasTable $tbl) {
      if ($Force) { [void](Exec "DROP TABLE [$tbl]"); "DROP $tbl" }
      else { "KEEP $tbl (exists)"; continue }
    }
    $rx2 = $rx.Replace("'", "''"); $tx2 = $tx.Replace("'", "''")
    [void](Exec ("SELECT * INTO [$tbl] FROM [协议信号解析定义表] WHERE Trim([MsgID]) IN ('$rx2','$tx2')"))
    $cnt = [int](Scalar ("SELECT COUNT(*) FROM [$tbl]"))
    "CREATE $tbl rows=$cnt"
  }

  # 3) 老协议版本表（7 行总览，对仗 新协议版本表）
  if (HasTable "老协议版本表") {
    if ($Force) { [void](Exec "DROP TABLE [老协议版本表]"); "DROP 老协议版本表" }
  }
  if (-not (HasTable "老协议版本表")) {
    [void](Exec "CREATE TABLE [老协议版本表] ([序号] INTEGER, [版本键] TEXT(30), [版本名称] TEXT(80), [收报文号] INTEGER, [收帧长] INTEGER, [发报文号] INTEGER, [发帧长] INTEGER, [字段数] INTEGER, [分表名] TEXT(60), [说明] TEXT(255))")
    "CREATE 老协议版本表"
  }
  [void](Exec "DELETE FROM [老协议版本表]")
  foreach ($ru in $rules) {
    $seq = 0; [void][int]::TryParse($ru[0], [ref]$seq)
    $name = $ru[1]; $key = $ru[2]
    $rx = 0; [void][int]::TryParse($ru[3], [ref]$rx)
    $rxLen = 0; [void][int]::TryParse($ru[4], [ref]$rxLen)
    $tx = 0; [void][int]::TryParse($ru[5], [ref]$tx)
    $txLen = 0; [void][int]::TryParse($ru[6], [ref]$txLen)
    $note = $ru[7]
    $tbl = "协议信号解析定义表_" + $key
    $cnt = 0
    try { $cnt = [int](Scalar ("SELECT COUNT(*) FROM [$tbl]")) } catch { }
    if ($seq -eq 7 -and $key -eq "2A") {
      $note = "原工程第7个按钮429-88，写入键同2A，与控制器（2A）共用分表 协议信号解析定义表_2A"
    }
    if ($note.Length -eq 0) { $note = "分表 " + $tbl + "，可直接用 Access 修改字段" }
    $ins = $c.CreateCommand()
    $ins.CommandText = "INSERT INTO [老协议版本表] ([序号],[版本键],[版本名称],[收报文号],[收帧长],[发报文号],[发帧长],[字段数],[分表名],[说明]) VALUES (?,?,?,?,?,?,?,?,?,?)"
    [void]$ins.Parameters.AddWithValue("p1", $seq)
    [void]$ins.Parameters.AddWithValue("p2", $key)
    [void]$ins.Parameters.AddWithValue("p3", $name)
    [void]$ins.Parameters.AddWithValue("p4", $rx)
    [void]$ins.Parameters.AddWithValue("p5", $rxLen)
    [void]$ins.Parameters.AddWithValue("p6", $tx)
    [void]$ins.Parameters.AddWithValue("p7", $txLen)
    [void]$ins.Parameters.AddWithValue("p8", $cnt)
    [void]$ins.Parameters.AddWithValue("p9", $tbl)
    [void]$ins.Parameters.AddWithValue("p10", $note)
    [void]$ins.ExecuteNonQuery()
  }
  "老协议版本表 rows=" + (Scalar "SELECT COUNT(*) FROM [老协议版本表]")

  # 4) 汇总
  "--- counts ---"
  foreach ($k in $seen.Keys) {
    $tbl = "协议信号解析定义表_" + $k
    "{0} = {1}" -f $tbl, (Scalar ("SELECT COUNT(*) FROM [$tbl]"))
  }
  "{0} = {1}" -f "协议信号解析定义表(合并)", (Scalar "SELECT COUNT(*) FROM [协议信号解析定义表]")
  $c.Close()
} catch { "SPLIT_FAIL: " + $_.Exception.Message; exit 1 }
