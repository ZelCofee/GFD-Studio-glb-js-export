param(
    [Parameter(Mandatory = $true)]
    [string] $Path
)

$ErrorActionPreference = 'Stop'
$resolvedPath = [System.IO.Path]::GetFullPath($Path)
if (-not [System.IO.File]::Exists($resolvedPath)) { throw "HTML do app não encontrado: $resolvedPath" }
$bytes = [System.IO.File]::ReadAllBytes($resolvedPath)
$hasBom = $bytes.Length -ge 3 -and $bytes[0] -eq 0xEF -and $bytes[1] -eq 0xBB -and $bytes[2] -eq 0xBF
$encoding = New-Object System.Text.UTF8Encoding($hasBom)
$text = [System.IO.File]::ReadAllText($resolvedPath, $encoding)

function Replace-Once([string] $old, [string] $replacement, [string] $label) {
    if ($script:text.Contains($replacement)) { return }
    $script:count = [regex]::Matches($script:text, [regex]::Escape($old)).Count
    if ($script:count -ne 1) { throw "Esperava uma ocorrência de '$label', encontrei $script:count. Arquivo não foi gravado." }
    $script:text = $script:text.Replace($old, $replacement)
}

function Replace-Range([string] $start, [string] $end, [string] $replacementPath, [string] $label) {
    $startCount = [regex]::Matches($script:text, [regex]::Escape($start)).Count
    if ($startCount -ne 1) { throw "Âncora inicial de '$label' ambígua: $startCount ocorrências. Arquivo não foi gravado." }
    $startIndex = $script:text.IndexOf($start, [System.StringComparison]::Ordinal)
    $endIndex = $script:text.IndexOf($end, $startIndex + $start.Length, [System.StringComparison]::Ordinal)
    if ($endIndex -lt 0) { throw "Fim da região '$label' precede o início. Arquivo não foi gravado." }
    $replacement = [System.IO.File]::ReadAllText([System.IO.Path]::GetFullPath($replacementPath), [System.Text.Encoding]::UTF8)
    $script:text = $script:text.Substring(0, $startIndex) + $replacement + $script:text.Substring($endIndex)
}

$newline = if ($text.Contains("`r`n")) { "`r`n" } else { "`n" }
$attributeMatch = [regex]::Matches($text, "TEXCOORD_1: 'uv2',\r?\n\t\tCOLOR_0: 'color',")
if (-not $text.Contains("TEXCOORD_2: 'uv3'")) {
    if ($attributeMatch.Count -ne 1) { throw "Esperava uma ocorrência do mapeamento de atributos do GLTFLoader, encontrei $($attributeMatch.Count). Arquivo não foi gravado." }
    $oldAttributes = $attributeMatch[0].Value
    $attributeNewline = if ($oldAttributes.Contains("`r`n")) { "`r`n" } else { "`n" }
    $newAttributes = "TEXCOORD_1: 'uv2'," + $attributeNewline + "`t`tTEXCOORD_2: 'uv3'," + $attributeNewline + "`t`tCOLOR_0: 'color'," + $attributeNewline + "`t`tCOLOR_1: 'color1'," + $attributeNewline + "`t`tCOLOR_2: 'color2',"
    Replace-Once $oldAttributes $newAttributes 'atributos UV e cor do GLTFLoader'
}
if ($text.Contains('function applyGfdMaterial(m){')) {
    Replace-Range 'function applyGfdMaterial(m){' 'function addLight(l){' (Join-Path $PSScriptRoot 'velvet-gfd-material.js') 'shader e materiais GFD'
} elseif ($text.Contains('const GFD_VERTEX_SHADER =')) {
    Replace-Range 'const GFD_VERTEX_SHADER =' 'function addLight(l){' (Join-Path $PSScriptRoot 'velvet-gfd-material.js') 'shader e materiais GFD'
} else { throw 'Não encontrei a região de materiais GFD. Arquivo não foi gravado.' }
Replace-Once 'let R,cam,room,chars,mixers=[],pulses=[],raf=0,last=0,ready=false,busy=false;' 'let R,cam,room,chars,mixers=[],pulses=[],gfdMaterials=[],raf=0,last=0,ready=false,busy=false;' 'estado do renderizador Velvet'
Replace-Once 'gfdMismatch:[],lights:[],lightDefinitions:[],rendererCapabilities:null,shaderErrors:[],runtimeErrors:[]};' 'gfdMismatch:[],lights:[],lightDefinitions:[],rendererCapabilities:null,attributeStats:null,shaderErrors:[],runtimeErrors:[]};' 'diagnóstico de atributos'
Replace-Once "diagState.withoutGfd.size,'Renderer: Three r'" "diagState.withoutGfd.size,'Atributos: '+(diagState.attributeStats?JSON.stringify(diagState.attributeStats):'pendente'),'Renderer: Three r'" 'resumo de atributos no painel'
Replace-Once "['  declaração outgoingLight reconhecida']" "['  GLSL legado do GFD; UV0–2, cores 0–2 e skinning']" 'descrição do shader no painel'
$duplicateSummary = "attributeStats:diagState.attributeStats,gfdShader:'default.glsl.fs ported',attributeStats:diagState.attributeStats,gfdShader:'default.glsl.fs ported',shaderMismatch:diagState.gfdMismatch"
$singleSummary = "attributeStats:diagState.attributeStats,gfdShader:'default.glsl.fs ported',shaderMismatch:diagState.gfdMismatch"
$text = $text.Replace($duplicateSummary, $singleSummary)
Replace-Once 'shaderMismatch:diagState.gfdMismatch' "attributeStats:diagState.attributeStats,gfdShader:'default.glsl.fs ported',shaderMismatch:diagState.gfdMismatch" 'relatório JSON de atributos'
Replace-Range 'async function build(){' 'function size(){' (Join-Path $PSScriptRoot 'velvet-gfd-build.js') 'carregamento da cena e materiais'
Replace-Once 'pulses.forEach(([o,l])=>o.intensity=l.intensity*(1+Math.sin(now/1000*l.pulseSpeed*6.283)*l.pulseAmount));' ("pulses.forEach(([o,l])=>o.intensity=l.intensity*(1+Math.sin(now/1000*l.pulseSpeed*6.283)*l.pulseAmount));" + $newline + " updateGfdSceneLighting(gfdMaterials,now/1000);") 'atualização das uniforms do GFD'
$duplicateLightingUpdate = "updateGfdSceneLighting(gfdMaterials,now/1000);" + $newline + " updateGfdSceneLighting(gfdMaterials,now/1000);"
$text = $text.Replace($duplicateLightingUpdate, "updateGfdSceneLighting(gfdMaterials,now/1000);")

[System.IO.File]::WriteAllText($resolvedPath, $text, $encoding)
Write-Output "Patched Etapa 4: $resolvedPath"
