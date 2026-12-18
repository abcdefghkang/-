param([string]$Mdb, [switch]$Force)
$ErrorActionPreference = "Stop"
# 在 Access 协议库中按新协议版本表生成「每版本一张」的 429 信号表 / 位定义表，
# 并建「协议版本状态」表（记录当前生效协议：老协议 / 新协议）。
# 约定分表名：429协议信号表_<版本键>、429信号位定义表_<版本键>（版本键如 2019 / 2034）。
# 用法：32 位 PowerShell 运行（ACE OLEDB 12.0 只有 32 位驱动）：
#   %WINDIR%\SysWOW64\WindowsPowerShell\v1.0\powershell.exe -File tools\split429.ps1 -Mdb 协议库\TestData.mdb
# 已存在的分表默认不覆盖（保护手工修改）；-Force 才重建（从合并表重新切分）。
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

  # 1) 读新协议版本表：版本键 + 429协议名
  $vers = @()
  $cmd = $c.CreateCommand()
  $cmd.CommandText = "SELECT [版本键],[429协议名] FROM [新协议版本表] ORDER BY [序号]"
  $r = $cmd.ExecuteReader()
  while ($r.Read()) {
    $k = ""; $p = ""
    if (-not $r.IsDBNull(0)) { $k = [string]$r.GetValue(0) }
    if (-not $r.IsDBNull(1)) { $p = [string]$r.GetValue(1) }
    if ($k.Length -gt 0) { $vers += ,@($k.Trim(), $p.Trim()) }
  }
  $r.Close()
  "versions=" + $vers.Count

  # 2) 每版本单独的表：429协议信号表_<键> / 429信号位定义表_<键>
  foreach ($v in $vers) {
    $key = $v[0]; $proto = $v[1]
    $sigTbl = "429协议信号表_" + $key
    $bitTbl = "429信号位定义表_" + $key

    if (HasTable $sigTbl) {
      if ($Force) { [void](Exec "DROP TABLE [$sigTbl]"); "DROP $sigTbl" }
      else { "KEEP $sigTbl (exists)" }
    }
    if (-not (HasTable $sigTbl)) {
      [void](Exec ("CREATE TABLE [$sigTbl] ([ID] COUNTER PRIMARY KEY, [协议] TEXT(100), [方向] TEXT(20), [标号OCT] TEXT(20), [信号名称] TEXT(255), [范围] TEXT(255), [单位] TEXT(100), [分辨率] TEXT(100), [周期ms] TEXT(50), [码制] TEXT(50), [信号类型] TEXT(50), [源] TEXT(100), [目标] TEXT(100), [说明] MEMO)"))
      $p2 = $proto.Replace("'", "''")
      $n = Exec ("INSERT INTO [$sigTbl] ([协议],[方向],[标号OCT],[信号名称],[范围],[单位],[分辨率],[周期ms],[码制],[信号类型],[源],[目标],[说明]) SELECT [协议],[方向],[标号OCT],[信号名称],[范围],[单位],[分辨率],[周期ms],[码制],[信号类型],[源],[目标],[说明] FROM [429协议信号表] WHERE [协议] = '$p2'")
      "CREATE $sigTbl rows=$n"
    }

    if (HasTable $bitTbl) {
      if ($Force) { [void](Exec "DROP TABLE [$bitTbl]"); "DROP $bitTbl" }
      else { "KEEP $bitTbl (exists)" }
    }
    if (-not (HasTable $bitTbl)) {
      [void](Exec ("CREATE TABLE [$bitTbl] ([ID] COUNTER PRIMARY KEY, [协议] TEXT(100), [方向] TEXT(20), [标号OCT] TEXT(20), [位] INTEGER, [说明] MEMO)"))
      $p2 = $proto.Replace("'", "''")
      $n = Exec ("INSERT INTO [$bitTbl] ([协议],[方向],[标号OCT],[位],[说明]) SELECT [协议],[方向],[标号OCT],[位],[说明] FROM [429信号位定义表] WHERE [协议] = '$p2'")
      "CREATE $bitTbl rows=$n"
    }
  }

  # 3) 协议版本状态表（当前生效协议；程序自动维护，单行 ID=1）
  if (-not (HasTable "协议版本状态")) {
    [void](Exec "CREATE TABLE [协议版本状态] ([ID] INTEGER, [协议类别] TEXT(20), [版本键] TEXT(30), [版本名称] TEXT(120), [429协议名] TEXT(100), [更新时间] TEXT(30))")
    "CREATE 协议版本状态"
  }
  $cnt = [int](Scalar "SELECT COUNT(*) FROM [协议版本状态]")
  if ($cnt -eq 0) {
    $oldKey = "1B"
    try {
      $cmd = $c.CreateCommand(); $cmd.CommandText = "SELECT TOP 1 [协议版本] FROM [协议版本加载]"
      $o = $cmd.ExecuteScalar()
      if ($o -ne $null -and ([string]$o).Trim().Length -gt 0) { $oldKey = ([string]$o).Trim() }
    } catch { }
    $oldName = $oldKey.Replace("'", "''")
    try {
      $cmd = $c.CreateCommand()
      $cmd.CommandText = "SELECT TOP 1 [版本名称] FROM [协议版本规则表] WHERE [版本键] = '" + $oldKey.Replace("'", "''") + "'"
      $nm = $cmd.ExecuteScalar()
      if ($nm -ne $null -and ([string]$nm).Trim().Length -gt 0) { $oldName = ([string]$nm).Trim() }
    } catch { }
    $ts = (Get-Date).ToString("yyyy-MM-dd HH:mm:ss")
    [void](Exec ("INSERT INTO [协议版本状态] ([ID],[协议类别],[版本键],[版本名称],[429协议名],[更新时间]) VALUES (1,'老协议','" + $oldKey.Replace("'", "''") + "','" + $oldName.Replace("'", "''") + "','','" + $ts + "')"))
    "INIT 协议版本状态: 老协议 $oldKey $oldName"
  } else {
    "KEEP 协议版本状态 (rows=$cnt)"
  }

  # 4) 汇总行数
  "--- counts ---"
  foreach ($v in $vers) {
    $key = $v[0]
    $sigTbl = "429协议信号表_" + $key
    $bitTbl = "429信号位定义表_" + $key
    "{0} = {1}" -f $sigTbl, (Scalar ("SELECT COUNT(*) FROM [$sigTbl]"))
    "{0} = {1}" -f $bitTbl, (Scalar ("SELECT COUNT(*) FROM [$bitTbl]"))
  }
  "{0} = {1}" -f "429协议信号表", (Scalar "SELECT COUNT(*) FROM [429协议信号表]")
  "{0} = {1}" -f "429信号位定义表", (Scalar "SELECT COUNT(*) FROM [429信号位定义表]")
  $c.Close()
} catch { "SPLIT_FAIL: " + $_.Exception.Message; exit 1 }
