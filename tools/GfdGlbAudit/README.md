# Auditor GMD–GLB

Compara arquivos `.GMD` e `.glb` com o mesmo nome. O relatório enumera malhas na ordem usada pelo exportador, verifica atributos de vértice e valores UV, compara pesos e joints, confronta materiais/mapas/flags/cores e verifica os samplers e as matrizes do esqueleto.

## Executar

No PowerShell, na raiz do repositório:

```powershell
dotnet run --project tools/GfdGlbAudit/GfdGlbAudit.csproj -- "S:\vv\room\scene\assets" "artifacts\gfd-glb-audit\report.md"
```

O primeiro argumento é a pasta que contém os pares `.GMD`/`.glb`. O segundo é o caminho do relatório. Sem argumentos, o utilitário usa esses mesmos caminhos padrão.

Para validar as alterações do exportador sem substituir os GLBs existentes, acrescente
`--reexport` depois dos caminhos. O utilitário grava GLBs temporários a partir dos GMDs,
com a configuração lossless usada pela exportação da Velvet Room, compara-os e remove
os temporários ao terminar:

```powershell
dotnet run --project tools/GfdGlbAudit/GfdGlbAudit.csproj -- "S:\vv\room\scene\assets" "artifacts\gfd-glb-audit\report-stage3.md" --reexport
```

O projeto usa o `GFDLibrary` do repositório. A comparação de UV assume a configuração padrão do exportador (`FlipV = false`); ajuste a tolerância ou a transformação em `CompareUvChannels` se a configuração mudar. As matrizes glTF são comparadas contra as matrizes de paleta GFD como dados armazenados; o exportador pode recomputá-las quando assa a pose de repouso na geometria.
