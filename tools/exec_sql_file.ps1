param(
  [Parameter(Mandatory=$true)][string]$Mdb,
  [Parameter(Mandatory=$true)][string]$SqlFile
)
$ErrorActionPreference = "Stop"
$conn = New-Object System.Data.OleDb.OleDbConnection("Provider=Microsoft.ACE.OLEDB.12.0;Data Source=$Mdb")
$conn.Open()
"ACE_OK"
$lines = [System.IO.File]::ReadAllLines($SqlFile, [System.Text.Encoding]::UTF8)
$n = 0; $fails = 0
foreach ($ln in $lines) {
  $s = $ln.Trim()
  if ($s.Length -eq 0 -or $s.StartsWith("--")) { continue }
  try {
    $cmd = $conn.CreateCommand()
    $cmd.CommandText = $s
    [void]$cmd.ExecuteNonQuery()
    $cmd.Dispose()
    $n++
  } catch {
    $fails++
    "FAIL[$fails]: $($_.Exception.Message) :: $($s.Substring(0,[Math]::Min(90,$s.Length)))"
    if ($fails -ge 20) { throw "too many failures" }
  }
}
$conn.Close()
"EXECUTED=$n FAILED=$fails"
