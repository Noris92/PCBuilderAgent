# Downloads the RAG corpus (Wikipedia articles, CC BY-SA 4.0) into src/PcBuilder.Agent/Data/knowledge/wiki.
# Run once from the repo root:  powershell -ExecutionPolicy Bypass -File tools\fetch-corpus.ps1
# The files are committed, so colleagues do NOT need to run this.
$ErrorActionPreference = 'Stop'
$titles = @(
  'Graphics processing unit','Graphics card','GeForce RTX 50 series','GeForce 40 series','GeForce 30 series',
  'Radeon RX 9000 series','Radeon RX 7000 series','Intel Arc','Central processing unit','Ryzen','Zen 5','Zen 4',
  'Raptor Lake','Arrow Lake (microprocessor)','Alder Lake','Socket AM5','Socket AM4','LGA 1700','LGA 1851',
  'DDR5 SDRAM','DDR4 SDRAM','Motherboard','Chipset','ATX','Power supply unit (computer)','80 Plus',
  'Solid-state drive','NVM Express','M.2','PCI Express','Thermal design power','Computer cooling','Heat sink',
  'Computer case','Deep Learning Super Sampling','FidelityFX Super Resolution','Ray tracing (graphics)',
  'Frame rate','Display resolution','Refresh rate','Computer monitor','GDDR6 SDRAM','GDDR7 SDRAM',
  'AMD 3D V-Cache','Overclocking','Gaming computer','CUDA','Computer keyboard','Computer mouse','Headset (audio)'
)
$root = Split-Path -Parent $PSScriptRoot
$out = Join-Path $root 'src\PcBuilder.Agent\Data\knowledge\wiki'
New-Item -ItemType Directory -Force $out | Out-Null
$headers = @{ 'User-Agent' = 'PcBuilderAgent/1.0 (university project)' }
$date = Get-Date -Format 'yyyy-MM-dd'
foreach ($t in $titles) {
  $url = 'https://en.wikipedia.org/w/api.php?action=query&prop=extracts|info&inprop=url&explaintext=1&exsectionformat=wiki&redirects=1&format=json&titles=' + [uri]::EscapeDataString($t)
  $known = Get-ChildItem $out -Filter *.md | Where-Object { (Get-Content $_.FullName -TotalCount 1) -eq "# $t" }
  if ($known) { continue }
  $r = $null
  for ($try = 0; $try -lt 4 -and -not $r; $try++) {
    try { $r = Invoke-RestMethod -Uri $url -Headers $headers }
    catch { Write-Warning "rate limited, waiting $(15 * ($try + 1))s"; Start-Sleep -Seconds (15 * ($try + 1)) }
  }
  if (-not $r) { Write-Warning "failed: $t"; continue }
  $page = $r.query.pages.PSObject.Properties | Select-Object -First 1 -ExpandProperty Value
  if (-not $page.extract) { Write-Warning "missing: $t"; continue }
  # Drop reference-only sections (no useful text for RAG).
  $text = $page.extract -split "(?m)^== (See also|References|Notes|External links|Further reading|Citations|Sources|Bibliography) ==" | Select-Object -First 1
  $slug = ($page.title.ToLower() -replace '[^a-z0-9]+','-').Trim('-')
  $body = "# $($page.title)`nSource: $($page.fullurl)`nLicense: CC BY-SA 4.0 (Wikipedia contributors). Retrieved $date via the Wikipedia API; plain-text extract, reference sections removed.`n`n" + $text.Trim()
  [IO.File]::WriteAllText((Join-Path $out "$slug.md"), $body, [Text.UTF8Encoding]::new($false))
  Write-Host ("{0,-45} {1,7} words" -f $page.title, ($text -split '\s+').Count)
  Start-Sleep -Seconds 2
}
