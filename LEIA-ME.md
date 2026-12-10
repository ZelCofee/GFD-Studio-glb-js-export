# Exportar GLB com animações no GFD Studio

Adiciona ao menu **Tools** dois itens:

- **Export Models + Animations to GLB (select files)**: você escolhe um ou mais `.gmd`/`.gfs`.
- **Mass Export Models + Animations to GLB (directory)**: escolhe uma pasta (com subpastas) e uma pasta de saída.

Para cada modelo ele gera um `.glb` **e um `.js`** (o mesmo modelo em base64, pronto para o app)
com malha, esqueleto, texturas e **todas as animações**
(as embutidas no modelo + as de cada `.gap` da mesma pasta que comece com o nome do modelo;
se nenhum começar com o nome, usa todos os `.gap` da pasta). Na pasta de saída também ficam:

- `<nome>.js`: registra o modelo em `window.PERSONAS["<nome em minúsculas>"]`; vários podem ser carregados juntos.
- `manifest.json`: lista de modelos e animações (nome, duração) para o app ler.
- `export_log.txt`: o que foi exportado e os avisos (texturas externas, animações repetidas etc.).

## O que ele já resolve dos 4 problemas

1. **Transparência**: o modo do material vem do `DrawMethod` do jogo. Opaco vira `OPAQUE`;
   só o que o jogo desenha como transparente/aditivo vira `BLEND`. Texturas opacas saem em JPEG
   (o alpha de brilho é descartado). Para manter o alpha, use `KeepAlpha = true` em `RunGlbExport`.
2. **Animações duplicadas**: animações com dados idênticos são ignoradas (e registradas no log).
3. **Sem ataque/idle**: agora entram todas as animações dos `.gap`, não só uma.
4. **`eye_uvscrl`**: todos os mapas do material (inclusive o mapa de destaque/brilho) são exportados
   e listados em `materials[].extras.gfd.maps`. O movimento do scroll de UV vem das animações de
   material do `.gap` e vai em `animations[].extras.gfdMaterialTracks`.

## Como compilar

Mesmo processo do projeto original (Visual Studio, solução `GFD-Studio.sln`; o README do projeto
pede o FBX SDK 2020.3.7). Os 3 arquivos novos são pegos automaticamente (projetos no formato SDK);
só `MainForm.cs` ganhou uma linha: `InitializeGlbExportMenu();` logo após `InitializeEvents();`.

## Arquivos

- `GFDLibrary/Conversion/GlbExporter.cs`: escreve o GLB (sem Assimp).
- `GFDStudio/IO/GlbBatchExporter.cs`: lote, acha os `.gap`, gera manifest e log.
- `GFDStudio/GUI/Forms/MainForm.GlbExport.cs`: itens de menu.
- `GFDStudio/GUI/Forms/MainForm.cs`: 1 linha adicionada (versão completa incluída).

## Aviso

Foi escrito sem poder compilar nem rodar. A primeira compilação pode mostrar erros pequenos;
mande-os que eu corrijo.

## Opções (em `RunGlbExport`, arquivo `MainForm.GlbExport.cs`)

`new GlbExportOptions { MaxTextureSize = 1024, WriteJsModule = true, KeepGlb = true }`

- `MaxTextureSize`: reduz as texturas (0 = tamanho original). 1024 deixa cada persona bem mais leve.
- `WriteJsModule`: grava o `.js` ao lado do `.glb`.
- `KeepGlb`: se `false`, apaga o `.glb` depois de gerar o `.js`.
- `KeepAlpha`: mantém o alpha das texturas (PNG, arquivos maiores).
