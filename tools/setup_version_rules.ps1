param([string]$Mdb)
$ErrorActionPreference = "Stop"
try {
  $c = New-Object System.Data.OleDb.OleDbConnection("Provider=Microsoft.ACE.OLEDB.12.0;Data Source=$Mdb")
  $c.Open()
  "ACE_OK: $Mdb"

  try {
    $cmd = $c.CreateCommand()
    $cmd.CommandText = "DROP TABLE [协议版本规则表]"
    $cmd.ExecuteNonQuery() | Out-Null
    "DROPPED_OLD"
  } catch { "NO_OLD_TABLE" }

  $cmd = $c.CreateCommand()
  $cmd.CommandText = "CREATE TABLE [协议版本规则表] ([序号] INTEGER, [版本名称] TEXT(50), [版本键] TEXT(20), [收报文号] INTEGER, [收帧长] INTEGER, [发报文号] INTEGER, [发帧长] INTEGER, [说明] TEXT(120))"
  $cmd.ExecuteNonQuery() | Out-Null
  "CREATED"

  # 与原工程「电子控制器协议版本选择.vi」的 7 个协议版本按钮一一对应：
  #   控制器-1A（090）→全(缺省)、控制器-1B（098）→1B、控制器-1B（128）→128、
  #   控制器（20A）→20A、控制器（20A_C）→20A_C、控制器（2A）→2A、429-88→2A
  # 原 VI 第 7 个按钮标题「429-88」，事件分支写入键同样为「2A」（原工程即如此，非退出）。
  # 括号里的数字是帧长：090=帧长90=全版本、098=帧长98=1B版本。
  $rows = @(
    @(1,'控制器-1A（090）版本协议','全',100,90,101,56,'缺省协议：090 即帧长90，等同全版本(100R/101T)'),
    @(2,'控制器-1B（098）版本协议','1B',200,98,201,58,'098 即帧长98，对应 1B 版本'),
    @(3,'控制器-1B（128）版本协议','128',300,128,301,64,''),
    @(4,'控制器（20A）版本协议','20A',400,128,401,64,''),
    @(5,'控制器（20A_C）版本协议','20A_C',500,128,501,64,''),
    @(6,'控制器（2A）版本协议','2A',600,128,601,64,''),
    @(7,'429-88','2A',600,128,601,64,'原工程第7个按钮429-88，写入键同2A（与原 VI 一致）')
  )
  foreach ($r in $rows) {
    $cmd = $c.CreateCommand()
    $cmd.CommandText = "INSERT INTO [协议版本规则表] ([序号],[版本名称],[版本键],[收报文号],[收帧长],[发报文号],[发帧长],[说明]) VALUES (?,?,?,?,?,?,?,?)"
    for ($i=0; $i -lt 8; $i++) { $null = $cmd.Parameters.AddWithValue("p$i", $r[$i]) }
    $cmd.ExecuteNonQuery() | Out-Null
  }

  $c.Close()
  "INSERTED: $($rows.Count) rows"
} catch { "FAIL: " + $_.Exception.Message; exit 1 }
