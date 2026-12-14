# GMD–GLB audit

Generated: 2026-12-13 18:56:06 -03:00
Input: `S:\vv\room\scene\assets`

The GLBs in this report were regenerated from the paired GMDs in a temporary directory using the current exporter. The mesh pairing follows source traversal order and the exporter's per-node mesh order. This checks export preservation without overwriting the user's existing GLBs.

## asset-001

- GMD: `S:\vv\room\scene\assets\asset-001.GMD` (4.731.012 bytes)
- GLB: exportação temporária atual (5.661.540 bytes; removida após a auditoria)
- Meshes: GMD 15, GLB 15; nodes: GMD 199, GLB 214
- Materials: GMD 14, GLB 14; embedded images: 6, textures: 6
- Skeleton: GMD bones 128, GLB skins 1, joints 123
- Animations in this GMD pack: 61 regular (12 with controllers, 49 without controllers), 0 blend; GLB: 12 animations

### Meshes (GMD → GLB)

Cores e UVs listam canal por canal; `OK` significa que os valores foram comparados vértice a vértice (tolerância 1/255 para cor e 1e-6 para UV). `ausente`/`diferente` indica perda ou alteração.

| # | GMD node / mesh | Vértices GMD / GLB | Triângulos GMD / GLB | Valores de cor | Valores UV | Vértices com peso | >4 influências / soma descartada | Material GMD → GLB |
|---:|---|---:|---:|---|---|---:|---:|---|
| 0 | `body_outline[0]` | 2667 / 2667 | 3394 / 3394 | — | 0=OK | 2667 | 0 / 0,0000 | `igorl_body_outline` → `igorl_body_outline` |
| 1 | `body[0]` | 1878 / 1878 | 2278 / 2278 | — | 0=OK | 1878 | 0 / 0,0000 | `body_suit` → `body_suit` |
| 2 | `body[1]` | 746 / 746 | 1076 / 1076 | — | 0=OK | 746 | 0 / 0,0000 | `body_suit_1` → `body_suit_1` |
| 3 | `body[2]` | 33 / 33 | 40 / 40 | — | 0=OK | 33 | 0 / 0,0000 | `body_kubi` → `body_kubi` |
| 4 | `eye_kasan[0]` | 86 / 86 | 138 / 138 | — | 0=OK | 86 | 0 / 0,0000 | `igorl_eye_kasan` → `igorl_eye_kasan` |
| 5 | `hair_outline[0]` | 1300 / 1300 | 1066 / 1066 | — | 0=OK | 1300 | 0 / 0,0000 | `igorl_hair_outline` → `igorl_hair_outline` |
| 6 | `face_outline[0]` | 1645 / 1645 | 1896 / 1896 | — | 0=OK | 1645 | 0 / 0,0000 | `igorl_face_outline` → `igorl_face_outline` |
| 7 | `eye r[0]` | 37 / 37 | 60 / 60 | — | 0=OK | 0 | 0 / 0,0000 | `igorl_kubi:1` → `igorl_kubi:1` |
| 8 | `eye l[0]` | 37 / 37 | 60 / 60 | — | 0=OK | 0 | 0 / 0,0000 | `igorl_kubi:1` → `igorl_kubi:1` |
| 9 | `tan[0]` | 50 / 50 | 39 / 39 | — | 0=OK | 0 | 0 / 0,0000 | `igorl_skin:1` → `igorl_skin:1` |
| 10 | `hair[0]` | 1300 / 1300 | 1066 / 1066 | — | 0=OK | 1300 | 0 / 0,0000 | `igorl_hair` → `igorl_hair` |
| 11 | `face01[0]` | 1338 / 1338 | 1530 / 1530 | — | 0=OK | 1338 | 0 / 0,0000 | `igorl_skin` → `igorl_skin` |
| 12 | `face01[1]` | 36 / 36 | 44 / 44 | — | 0=OK | 36 | 0 / 0,0000 | `igorl_kubi` → `igorl_kubi` |
| 13 | `face01[2]` | 30 / 30 | 28 / 28 | — | 0=OK | 30 | 0 / 0,0000 | `igorl_ago` → `igorl_ago` |
| 14 | `face01[3]` | 262 / 262 | 294 / 294 | — | 0=OK | 262 | 0 / 0,0000 | `igorl_eye` → `igorl_eye` |

Resumo de atributos: 0/15 malhas perdem canal de cor; 0/15 perdem canal UV; 0 valores de cor e 0 valores UV diferentes. 0 malhas têm vértices com mais de quatro influências; soma dos pesos a partir da quinta entrada (a ordem original da paleta, sem normalizar) = 0,0000. Diferenças de pesos: 0 componentes; diferenças de joint remapeado: 0.

### Materiais (GMD → GLB)

| Material | Cores GFD / extras | Mapas GFD → extras.gfd | Configuração GFD → glTF core/extras |
|---|---|---|---|
| `body_kubi` | legacy color set; A raw=OK, A efetiva=OK, D raw=OK, D efetiva=OK, E raw=OK, E efetiva=sem flag, S raw=OK, S efetiva=sem flag | diffuse:igorl_t01_body01_512.dds → igorl_t01_body01_512.dds (texture 4); shadow:igorl_t01_body01_shadow.dds → igorl_t01_body01_shadow.dds (texture 5) | Opaque, alphaClip=0/Greater, flags=HasAmbientColor, HasDiffuseColor, ApplyFog, EnableLight, ReceiveShadow, CastShadow, HasAttributes, HasOutline, HasDiffuseMap, HasShadowMap; campos estáticos GFD 16/16 OK; 2 mapas GFD |
| `body_suit` | legacy color set; A raw=OK, A efetiva=OK, D raw=OK, D efetiva=OK, E raw=OK, E efetiva=sem flag, S raw=OK, S efetiva=sem flag | diffuse:igorl_t01_body01_512.dds → igorl_t01_body01_512.dds (texture 4); shadow:igorl_t01_body01_shadow.dds → igorl_t01_body01_shadow.dds (texture 5) | Opaque, alphaClip=0/Greater, flags=HasAmbientColor, HasDiffuseColor, ApplyFog, EnableLight, ReceiveShadow, CastShadow, HasAttributes, HasOutline, HasDiffuseMap, HasShadowMap; campos estáticos GFD 16/16 OK; 2 mapas GFD |
| `body_suit_1` | legacy color set; A raw=OK, A efetiva=OK, D raw=OK, D efetiva=OK, E raw=OK, E efetiva=sem flag, S raw=OK, S efetiva=sem flag | diffuse:igorl_t01_body01_512.dds → igorl_t01_body01_512.dds (texture 4); shadow:igorl_t01_body01_shadow.dds → igorl_t01_body01_shadow.dds (texture 5) | Opaque, alphaClip=0/Greater, flags=HasAmbientColor, HasDiffuseColor, ApplyFog, EnableLight, ReceiveShadow, CastShadow, HasAttributes, HasOutline, HasDiffuseMap, HasShadowMap; campos estáticos GFD 16/16 OK; 2 mapas GFD |
| `igorl_ago` | legacy color set; A raw=OK, A efetiva=OK, D raw=OK, D efetiva=OK, E raw=OK, E efetiva=sem flag, S raw=OK, S efetiva=sem flag | diffuse:igorl_t01_face01.dds → igorl_t01_face01.dds (texture 0); shadow:igorl_face_t01_shadow_256.dds → igorl_face_t01_shadow_256.dds (texture 1) | Opaque, alphaClip=0/Greater, flags=HasAmbientColor, HasDiffuseColor, ApplyFog, Diffusitivity, EnableLight, ReceiveShadow, CastShadow, HasAttributes, HasOutline, HasDiffuseMap, HasShadowMap; campos estáticos GFD 16/16 OK; 2 mapas GFD |
| `igorl_body_outline` | legacy color set; A raw=OK, A efetiva=OK, D raw=OK, D efetiva=OK, E raw=OK, E efetiva=sem flag, S raw=OK, S efetiva=sem flag | diffuse:igorl_t01_body01_512.dds → igorl_t01_body01_512.dds (texture 4) | Opaque, alphaClip=0/Greater, flags=HasAmbientColor, HasDiffuseColor, ApplyFog, EnableLight, CastShadow, HasAttributes, HasDiffuseMap; campos estáticos GFD 16/16 OK; 1 mapas GFD |
| `igorl_eye` | legacy color set; A raw=OK, A efetiva=OK, D raw=OK, D efetiva=OK, E raw=OK, E efetiva=sem flag, S raw=OK, S efetiva=sem flag | diffuse:igorl_t01_face01.dds → igorl_t01_face01.dds (texture 0); shadow:igorl_face_t01_shadow_256.dds → igorl_face_t01_shadow_256.dds (texture 1) | Opaque, alphaClip=0/Greater, flags=HasAmbientColor, HasDiffuseColor, ApplyFog, Diffusitivity, EnableLight, ReceiveShadow, CastShadow, HasAttributes, HasDiffuseMap, HasShadowMap; campos estáticos GFD 16/16 OK; 2 mapas GFD |
| `igorl_eye_kasan` | legacy color set; A raw=OK, A efetiva=OK, D raw=OK, D efetiva=OK, E raw=OK, E efetiva=sem flag, S raw=OK, S efetiva=sem flag | diffuse:igorl_t01_face01.dds → igorl_t01_face01.dds (texture 0); shadow:igorl_face_t01_shadow_256.dds → igorl_face_t01_shadow_256.dds (texture 1) | Add, alphaClip=0/Greater, flags=HasAmbientColor, HasDiffuseColor, Transparency, ApplyFog, Diffusitivity, CastShadow, HasAttributes, HasDiffuseMap, HasShadowMap; campos estáticos GFD 16/16 OK; 2 mapas GFD |
| `igorl_face_outline` | legacy color set; A raw=OK, A efetiva=OK, D raw=OK, D efetiva=OK, E raw=OK, E efetiva=sem flag, S raw=OK, S efetiva=sem flag | diffuse:igorl_t01_face01.dds → igorl_t01_face01.dds (texture 0) | Opaque, alphaClip=0/Greater, flags=HasAmbientColor, HasDiffuseColor, ApplyFog, Diffusitivity, EnableLight, CastShadow, HasAttributes, HasDiffuseMap; campos estáticos GFD 16/16 OK; 1 mapas GFD |
| `igorl_hair` | legacy color set; A raw=OK, A efetiva=OK, D raw=OK, D efetiva=OK, E raw=OK, E efetiva=sem flag, S raw=OK, S efetiva=sem flag | diffuse:igorl_t01_hair01.dds → igorl_t01_hair01.dds (texture 2); shadow:igorl_t01_hair01_shadow_256.dds → igorl_t01_hair01_shadow_256.dds (texture 3) | Opaque, alphaClip=0/Greater, flags=HasAmbientColor, HasDiffuseColor, ApplyFog, EnableLight, ReceiveShadow, CastShadow, HasAttributes, HasOutline, HasDiffuseMap, HasShadowMap; campos estáticos GFD 16/16 OK; 2 mapas GFD |
| `igorl_hair_outline` | legacy color set; A raw=OK, A efetiva=OK, D raw=OK, D efetiva=OK, E raw=OK, E efetiva=sem flag, S raw=OK, S efetiva=sem flag | diffuse:igorl_t01_hair01.dds → igorl_t01_hair01.dds (texture 2) | Opaque, alphaClip=0/Greater, flags=HasAmbientColor, HasDiffuseColor, ApplyFog, EnableLight, CastShadow, HasAttributes, HasDiffuseMap; campos estáticos GFD 16/16 OK; 1 mapas GFD |
| `igorl_kubi` | legacy color set; A raw=OK, A efetiva=OK, D raw=OK, D efetiva=OK, E raw=OK, E efetiva=sem flag, S raw=OK, S efetiva=sem flag | diffuse:igorl_t01_face01.dds → igorl_t01_face01.dds (texture 0); shadow:igorl_face_t01_shadow_256.dds → igorl_face_t01_shadow_256.dds (texture 1) | Opaque, alphaClip=0/Greater, flags=HasAmbientColor, HasDiffuseColor, ApplyFog, Diffusitivity, EnableLight, ReceiveShadow, CastShadow, HasAttributes, HasOutline, HasDiffuseMap, HasShadowMap; campos estáticos GFD 16/16 OK; 2 mapas GFD |
| `igorl_kubi:1` | legacy color set; A raw=OK, A efetiva=OK, D raw=OK, D efetiva=OK, E raw=OK, E efetiva=sem flag, S raw=OK, S efetiva=sem flag | diffuse:igorl_t01_face01.dds → igorl_t01_face01.dds (texture 0); shadow:igorl_face_t01_shadow_256.dds → igorl_face_t01_shadow_256.dds (texture 1) | Opaque, alphaClip=0/Greater, flags=HasAmbientColor, HasDiffuseColor, ApplyFog, Diffusitivity, EnableLight, HasAttributes, HasOutline, HasDiffuseMap, HasShadowMap; campos estáticos GFD 16/16 OK; 2 mapas GFD |
| `igorl_skin` | legacy color set; A raw=OK, A efetiva=OK, D raw=OK, D efetiva=OK, E raw=OK, E efetiva=OK, S raw=OK, S efetiva=sem flag | diffuse:igorl_t01_face01.dds → igorl_t01_face01.dds (texture 0); shadow:igorl_face_t01_shadow_256.dds → igorl_face_t01_shadow_256.dds (texture 1) | Opaque, alphaClip=0/Greater, flags=HasAmbientColor, HasDiffuseColor, ApplyFog, Diffusitivity, HasEmissiveColor, EnableLight, ReceiveShadow, CastShadow, HasAttributes, HasOutline, HasDiffuseMap, HasShadowMap; campos estáticos GFD 16/16 OK; 2 mapas GFD |
| `igorl_skin:1` | legacy color set; A raw=OK, A efetiva=OK, D raw=OK, D efetiva=OK, E raw=OK, E efetiva=OK, S raw=OK, S efetiva=sem flag | diffuse:igorl_t01_face01.dds → igorl_t01_face01.dds (texture 0); shadow:igorl_face_t01_shadow_256.dds → igorl_face_t01_shadow_256.dds (texture 1) | Opaque, alphaClip=0/Greater, flags=HasAmbientColor, HasDiffuseColor, ApplyFog, Diffusitivity, HasEmissiveColor, EnableLight, CastShadow, HasAttributes, HasOutline, HasDiffuseMap, HasShadowMap; campos estáticos GFD 16/16 OK; 2 mapas GFD |

Resumo de materiais: 0 materiais fonte ausentes no GLB; 0 mapas fonte sem entrada em extras.gfd; cores com 0/344 componentes diferentes; flags/configurações com 0/224 campos diferentes.

### Texturas, esqueleto e animações

- Texturas nomeadas em materiais: 6; entradas no dicionário do GMD: 6; imagens incorporadas no GLB: 6 (image/png: 6).
- Samplers por mapa: comparados 25; diferenças glTF em minificação 0, magnificação 0, wrap U 0, wrap V 0; parâmetros GFD originais ausentes/diferentes em extras 0.
- Os parâmetros de sampler por mapa conferem com o GLB.
- Esqueleto: 128 entradas de paleta no GMD, 123 nós de osso únicos → 123 joints GLB; inverseBindMatrices presente; repetição de nó com matrizes diferentes: 3 grupo(s); entradas GMD iguais à matriz GLB: 0/128.
  A comparação acima é de valores armazenados. O exportador usa as matrizes de paleta GFD para assar a pose de repouso nos vértices (`Mesh.Transform`) e então grava a inversa do transform do nó como inverse bind GLB. Assim, igualdade numérica direta não é esperada; os grupos repetidos ainda pedem validação de deformação em animação.
- Pesos GLB: até 4 influências por vértice. 0 malhas fonte excedem esse limite; diferenças numéricas de peso: 0 componentes; índices de joint remapeados diferentes: 0.
- Tracks de nó no GMD pack: 2125, tracks de material 0; GLB: channels de nó 3641, tracks em extras.gfdMaterialTracks 0.
  As 49 entradas GMD sem controladores são placeholders vazios e não geram clips GLB.
- Materiais com flag HasUVAnimation: GMD 0, GLB extras.gfd 0; tracks materiais enumerados no próprio GMD: 0, tracks no GLB: 0.
- Observação: esta contagem cobre apenas animações contidas no próprio GMD; clips vindos de GAP/GAPs ou de outros assets associados não podem ser pareados por este utilitário sem esses arquivos.

### Exporter warnings

- Animação 'clip-003' não tem canais que eu consiga exportar (sem controladores).
- Animação 'clip-004' não tem canais que eu consiga exportar (sem controladores).
- Animação 'clip-006' não tem canais que eu consiga exportar (sem controladores).
- Animação 'clip-007' não tem canais que eu consiga exportar (sem controladores).
- Animação 'clip-015' não tem canais que eu consiga exportar (sem controladores).
- Animação 'clip-016' não tem canais que eu consiga exportar (sem controladores).
- Animação 'clip-017' não tem canais que eu consiga exportar (sem controladores).
- Animação 'clip-018' não tem canais que eu consiga exportar (sem controladores).
- Animação 'clip-019' não tem canais que eu consiga exportar (sem controladores).
- Animação 'clip-020' não tem canais que eu consiga exportar (sem controladores).
- Animação 'clip-021' não tem canais que eu consiga exportar (sem controladores).
- Animação 'clip-022' não tem canais que eu consiga exportar (sem controladores).
- Animação 'clip-023' não tem canais que eu consiga exportar (sem controladores).
- Animação 'clip-024' não tem canais que eu consiga exportar (sem controladores).
- Animação 'clip-025' não tem canais que eu consiga exportar (sem controladores).
- Animação 'clip-026' não tem canais que eu consiga exportar (sem controladores).
- Animação 'clip-027' não tem canais que eu consiga exportar (sem controladores).
- Animação 'clip-028' não tem canais que eu consiga exportar (sem controladores).
- Animação 'clip-029' não tem canais que eu consiga exportar (sem controladores).
- Animação 'clip-030' não tem canais que eu consiga exportar (sem controladores).
- Animação 'clip-031' não tem canais que eu consiga exportar (sem controladores).
- Animação 'clip-032' não tem canais que eu consiga exportar (sem controladores).
- Animação 'clip-033' não tem canais que eu consiga exportar (sem controladores).
- Animação 'clip-034' não tem canais que eu consiga exportar (sem controladores).
- Animação 'clip-035' não tem canais que eu consiga exportar (sem controladores).
- Animação 'clip-037' não tem canais que eu consiga exportar (sem controladores).
- Animação 'clip-039' não tem canais que eu consiga exportar (sem controladores).
- Animação 'clip-040' não tem canais que eu consiga exportar (sem controladores).
- Animação 'clip-041' não tem canais que eu consiga exportar (sem controladores).
- Animação 'clip-042' não tem canais que eu consiga exportar (sem controladores).
- Animação 'clip-043' não tem canais que eu consiga exportar (sem controladores).
- Animação 'clip-044' não tem canais que eu consiga exportar (sem controladores).
- Animação 'clip-045' não tem canais que eu consiga exportar (sem controladores).
- Animação 'clip-046' não tem canais que eu consiga exportar (sem controladores).
- Animação 'clip-047' não tem canais que eu consiga exportar (sem controladores).
- Animação 'clip-048' não tem canais que eu consiga exportar (sem controladores).
- Animação 'clip-049' não tem canais que eu consiga exportar (sem controladores).
- Animação 'clip-050' não tem canais que eu consiga exportar (sem controladores).
- Animação 'clip-051' não tem canais que eu consiga exportar (sem controladores).
- Animação 'clip-052' não tem canais que eu consiga exportar (sem controladores).
- Animação 'clip-053' não tem canais que eu consiga exportar (sem controladores).
- Animação 'clip-054' não tem canais que eu consiga exportar (sem controladores).
- Animação 'clip-055' não tem canais que eu consiga exportar (sem controladores).
- Animação 'clip-056' não tem canais que eu consiga exportar (sem controladores).
- Animação 'clip-057' não tem canais que eu consiga exportar (sem controladores).
- Animação 'clip-058' não tem canais que eu consiga exportar (sem controladores).
- Animação 'clip-059' não tem canais que eu consiga exportar (sem controladores).
- Animação 'clip-060' não tem canais que eu consiga exportar (sem controladores).
- Animação 'clip-061' não tem canais que eu consiga exportar (sem controladores).

## asset-002

- GMD: `S:\vv\room\scene\assets\asset-002.GMD` (21.706.146 bytes)
- GLB: exportação temporária atual (18.699.368 bytes; removida após a auditoria)
- Meshes: GMD 81, GLB 81; nodes: GMD 84, GLB 165
- Materials: GMD 57, GLB 57; embedded images: 20, textures: 20
- Skeleton: GMD bones 0, GLB skins 0
- Animations in this GMD pack: 0 regular (0 with controllers, 0 without controllers), 0 blend; GLB: 0 animations

### Meshes (GMD → GLB)

Cores e UVs listam canal por canal; `OK` significa que os valores foram comparados vértice a vértice (tolerância 1/255 para cor e 1e-6 para UV). `ausente`/`diferente` indica perda ou alteração.

| # | GMD node / mesh | Vértices GMD / GLB | Triângulos GMD / GLB | Valores de cor | Valores UV | Vértices com peso | >4 influências / soma descartada | Material GMD → GLB |
|---:|---|---:|---:|---|---|---:|---:|---|
| 0 | `Arch50_016_Mesh1[0]` | 2215 / 2215 | 2844 / 2844 | — | 0=OK | 0 | 0 / 0,0000 | `gold.001` → `gold.001` |
| 1 | `Box01_Mesh1[0]` | 4 / 4 | 2 / 2 | — | 0=OK | 0 | 0 / 0,0000 | `floor03.008` → `floor03.008` |
| 2 | `Box03_Mesh1[0]` | 157 / 157 | 224 / 224 | — | 0=OK | 0 | 0 / 0,0000 | `13 - Default.003` → `13 - Default.003` |
| 3 | `Box04_Mesh1[0]` | 458 / 458 | 252 / 252 | — | 0=OK | 0 | 0 / 0,0000 | `shadow02.008` → `shadow02.008` |
| 4 | `Box05_Mesh1[0]` | 4 / 4 | 2 / 2 | — | 0=OK | 0 | 0 / 0,0000 | `floor03_shadow.001` → `floor03_shadow.001` |
| 5 | `Box05_Mesh2[0]` | 108 / 108 | 54 / 54 | — | 0=OK | 0 | 0 / 0,0000 | `floor03.009` → `floor03.009` |
| 6 | `Box05_Mesh3[0]` | 168 / 168 | 84 / 84 | — | 0=OK | 0 | 0 / 0,0000 | `wall02.028` → `wall02.028` |
| 7 | `Box06_Mesh1[0]` | 271 / 271 | 364 / 364 | — | 0=OK | 0 | 0 / 0,0000 | `misc01.001` → `misc01.001` |
| 8 | `Box06_Mesh2[0]` | 10 / 10 | 8 / 8 | — | 0=OK | 0 | 0 / 0,0000 | `misc02.001` → `misc02.001` |
| 9 | `Box07_Mesh1[0]` | 460 / 460 | 348 / 348 | — | 0=OK | 0 | 0 / 0,0000 | `13 - Default.004` → `13 - Default.004` |
| 10 | `Box12_Mesh1[0]` | 157 / 157 | 224 / 224 | — | 0=OK | 0 | 0 / 0,0000 | `13 - Default_1_1.001` → `13 - Default_1_1.001` |
| 11 | `Cylinder02_Mesh1[0]` | 147 / 147 | 192 / 192 | — | 0=OK | 0 | 0 / 0,0000 | `floor.004` → `floor.004` |
| 12 | `Cylinder02_Mesh2[0]` | 97 / 97 | 144 / 144 | — | 0=OK | 0 | 0 / 0,0000 | `floor02.001` → `floor02.001` |
| 13 | `Cylinder02_Mesh3[0]` | 147 / 147 | 192 / 192 | — | 0=OK | 0 | 0 / 0,0000 | `side.001` → `side.001` |
| 14 | `Line05_Mesh1[0]` | 480 / 480 | 392 / 392 | — | 0=OK | 0 | 0 / 0,0000 | `wood:1.001` → `wood:1.001` |
| 15 | `Sphere01_Mesh1[0]` | 636 / 636 | 1104 / 1104 | — | 0=OK | 0 | 0 / 0,0000 | `floor.005` → `floor.005` |
| 16 | `Sphere01_Mesh2[0]` | 98 / 98 | 96 / 96 | — | 0=OK | 0 | 0 / 0,0000 | `Material #27_1.001` → `Material #27_1.001` |
| 17 | `Torus02_Mesh1[0]` | 3148 / 3148 | 1792 / 1792 | — | 0=OK | 0 | 0 / 0,0000 | `grill_1_1.007` → `grill_1_1.007` |
| 18 | `Torus03_Mesh1[0]` | 12270 / 12270 | 6984 / 6984 | — | 0=OK | 0 | 0 / 0,0000 | `grill_1_1.008` → `grill_1_1.008` |
| 19 | `Torus03_Mesh2[0]` | 12269 / 12269 | 6983 / 6983 | — | 0=OK | 0 | 0 / 0,0000 | `grill_1_1.009` → `grill_1_1.009` |
| 20 | `Torus03_Mesh3[0]` | 12266 / 12266 | 6980 / 6980 | — | 0=OK | 0 | 0 / 0,0000 | `grill_1_1.010` → `grill_1_1.010` |
| 21 | `Torus03_Mesh4[0]` | 7271 / 7271 | 4141 / 4141 | — | 0=OK | 0 | 0 / 0,0000 | `grill_1_1.011` → `grill_1_1.011` |
| 22 | `chain01_Mesh1[0]` | 1411 / 1411 | 832 / 832 | — | 0=OK | 0 | 0 / 0,0000 | `chain.002` → `chain.002` |
| 23 | `chain02_Mesh1[0]` | 2211 / 2211 | 1280 / 1280 | — | 0=OK | 0 | 0 / 0,0000 | `chain.003` → `chain.003` |
| 24 | `chainB_Mesh1[0]` | 11000 / 11000 | 6400 / 6400 | — | 0=OK | 0 | 0 / 0,0000 | `glow.001` → `glow.001` |
| 25 | `chain_Mesh1[0]` | 11405 / 11405 | 6400 / 6400 | — | 0=OK | 0 | 0 / 0,0000 | `grill:1.001` → `grill:1.001` |
| 26 | `chain_door_Mesh1[0]` | 370 / 370 | 224 / 224 | — | 0=OK | 0 | 0 / 0,0000 | `chain_1.001` → `chain_1.001` |
| 27 | `chair01_Mesh1[0]` | 270 / 270 | 126 / 126 | — | 0=OK | 0 | 0 / 0,0000 | `chair02.001` → `chair02.001` |
| 28 | `chair_Mesh1[0]` | 1207 / 1207 | 1540 / 1540 | — | 0=OK | 0 | 0 / 0,0000 | `chair01.001` → `chair01.001` |
| 29 | `circle_floor_hashira_Mesh1[0]` | 4 / 4 | 2 / 2 | — | 0=OK | 0 | 0 / 0,0000 | `floor.006` → `floor.006` |
| 30 | `circle_floor_hashira_Mesh2[0]` | 628 / 628 | 358 / 358 | — | 0=OK | 0 | 0 / 0,0000 | `Material #27.002` → `Material #27.002` |
| 31 | `desk01_Mesh1[0]` | 238 / 238 | 248 / 248 | — | 0=OK | 0 | 0 / 0,0000 | `wood.001` → `wood.001` |
| 32 | `door_01_Mesh1[0]` | 609 / 609 | 478 / 478 | — | 0=OK | 0 | 0 / 0,0000 | `grill.003` → `grill.003` |
| 33 | `door_B_Mesh1[0]` | 624 / 624 | 478 / 478 | — | 0=OK | 0 | 0 / 0,0000 | `glow_door.001` → `glow_door.001` |
| 34 | `gate_Mesh1[0]` | 708 / 708 | 444 / 444 | — | 0=OK | 0 | 0 / 0,0000 | `grill.004` → `grill.004` |
| 35 | `kouro_base_Mesh1[0]` | 3614 / 3614 | 4212 / 4212 | — | 0=OK | 0 | 0 / 0,0000 | `kouro.002` → `kouro.002` |
| 36 | `kouro_kusari_center_Mesh1[0]` | 6963 / 6963 | 4128 / 4128 | — | 0=OK | 0 | 0 / 0,0000 | `chain_1_1.002` → `chain_1_1.002` |
| 37 | `kouro_kusari_top_Mesh1[0]` | 615 / 615 | 416 / 416 | — | 0=OK | 0 | 0 / 0,0000 | `chain_1_1.003` → `chain_1_1.003` |
| 38 | `kouro_top_Mesh1[0]` | 442 / 442 | 524 / 524 | — | 0=OK | 0 | 0 / 0,0000 | `kouro.003` → `kouro.003` |
| 39 | `number01_Mesh1[0]` | 3723 / 3723 | 2556 / 2556 | — | 0=OK | 0 | 0 / 0,0000 | `number_1.001` → `number_1.001` |
| 40 | `sadg_Mesh1[0]` | 66 / 66 | 48 / 48 | — | 0=OK | 0 | 0 / 0,0000 | `toilet:1.001` → `toilet:1.001` |
| 41 | `sdfgsdfh_Mesh1[0]` | 167 / 167 | 114 / 114 | — | 0=OK | 0 | 0 / 0,0000 | `bed01.001` → `bed01.001` |
| 42 | `sdg02_Mesh1[0]` | 5628 / 5628 | 4404 / 4404 | — | 0=OK | 0 | 0 / 0,0000 | `grill_1_1.012` → `grill_1_1.012` |
| 43 | `shadow_model_Mesh1[0]` | 34 / 34 | 16 / 16 | — | 0=OK | 0 | 0 / 0,0000 | `replace_0.001` → `replace_0.001` |
| 44 | `speaker_Mesh1[0]` | 726 / 726 | 676 / 676 | — | 0=OK | 0 | 0 / 0,0000 | `13 - Default.005` → `13 - Default.005` |
| 45 | `toilet_L01_Mesh1[0]` | 1228 / 1228 | 1832 / 1832 | — | 0=OK | 0 | 0 / 0,0000 | `toilet.001` → `toilet.001` |
| 46 | `turo_wall_Mesh1[0]` | 18 / 18 | 20 / 20 | — | 0=OK | 0 | 0 / 0,0000 | `pass01.004` → `pass01.004` |
| 47 | `turo_wall_Mesh2[0]` | 120 / 120 | 132 / 132 | — | 0=OK | 0 | 0 / 0,0000 | `Material #644.006` → `Material #644.006` |
| 48 | `v_door01_Mesh1[0]` | 405 / 405 | 352 / 352 | — | 0=OK | 0 | 0 / 0,0000 | `grill.005` → `grill.005` |
| 49 | `v_door01_Mesh1.001[0]` | 405 / 405 | 352 / 352 | — | 0=OK | 0 | 0 / 0,0000 | `grill.005` → `grill.005` |
| 50 | `v_door01_Mesh1.002[0]` | 405 / 405 | 352 / 352 | — | 0=OK | 0 | 0 / 0,0000 | `grill.005` → `grill.005` |
| 51 | `v_door01_Mesh1.003[0]` | 405 / 405 | 352 / 352 | — | 0=OK | 0 | 0 / 0,0000 | `grill.005` → `grill.005` |
| 52 | `v_door01_Mesh1.004[0]` | 405 / 405 | 352 / 352 | — | 0=OK | 0 | 0 / 0,0000 | `grill.005` → `grill.005` |
| 53 | `v_door01_Mesh1.005[0]` | 405 / 405 | 352 / 352 | — | 0=OK | 0 | 0 / 0,0000 | `grill.005` → `grill.005` |
| 54 | `v_door01_Mesh1.006[0]` | 405 / 405 | 352 / 352 | — | 0=OK | 0 | 0 / 0,0000 | `grill.005` → `grill.005` |
| 55 | `v_door01_Mesh1.007[0]` | 405 / 405 | 352 / 352 | — | 0=OK | 0 | 0 / 0,0000 | `grill.005` → `grill.005` |
| 56 | `v_door01_Mesh1.008[0]` | 405 / 405 | 352 / 352 | — | 0=OK | 0 | 0 / 0,0000 | `grill.005` → `grill.005` |
| 57 | `v_door01_Mesh1.009[0]` | 405 / 405 | 352 / 352 | — | 0=OK | 0 | 0 / 0,0000 | `grill.005` → `grill.005` |
| 58 | `v_door01_Mesh1.010[0]` | 405 / 405 | 352 / 352 | — | 0=OK | 0 | 0 / 0,0000 | `grill.005` → `grill.005` |
| 59 | `v_door01_Mesh1.011[0]` | 405 / 405 | 352 / 352 | — | 0=OK | 0 | 0 / 0,0000 | `grill.005` → `grill.005` |
| 60 | `v_door01_Mesh1.012[0]` | 405 / 405 | 352 / 352 | — | 0=OK | 0 | 0 / 0,0000 | `grill.005` → `grill.005` |
| 61 | `v_door02_Mesh1[0]` | 405 / 405 | 352 / 352 | — | 0=OK | 0 | 0 / 0,0000 | `grill2.001` → `grill2.001` |
| 62 | `v_door02_Mesh1.001[0]` | 405 / 405 | 352 / 352 | — | 0=OK | 0 | 0 / 0,0000 | `grill2.001` → `grill2.001` |
| 63 | `v_door02_Mesh1.002[0]` | 405 / 405 | 352 / 352 | — | 0=OK | 0 | 0 / 0,0000 | `grill2.001` → `grill2.001` |
| 64 | `v_door02_Mesh1.003[0]` | 405 / 405 | 352 / 352 | — | 0=OK | 0 | 0 / 0,0000 | `grill2.001` → `grill2.001` |
| 65 | `v_door02_Mesh1.004[0]` | 405 / 405 | 352 / 352 | — | 0=OK | 0 | 0 / 0,0000 | `grill2.001` → `grill2.001` |
| 66 | `v_door02_Mesh1.005[0]` | 405 / 405 | 352 / 352 | — | 0=OK | 0 | 0 / 0,0000 | `grill2.001` → `grill2.001` |
| 67 | `v_door02_Mesh1.006[0]` | 405 / 405 | 352 / 352 | — | 0=OK | 0 | 0 / 0,0000 | `grill2.001` → `grill2.001` |
| 68 | `v_door02_Mesh1.007[0]` | 405 / 405 | 352 / 352 | — | 0=OK | 0 | 0 / 0,0000 | `grill2.001` → `grill2.001` |
| 69 | `v_door02_Mesh1.008[0]` | 405 / 405 | 352 / 352 | — | 0=OK | 0 | 0 / 0,0000 | `grill2.001` → `grill2.001` |
| 70 | `v_door02_Mesh1.009[0]` | 405 / 405 | 352 / 352 | — | 0=OK | 0 | 0 / 0,0000 | `grill2.001` → `grill2.001` |
| 71 | `v_door02_Mesh1.010[0]` | 405 / 405 | 352 / 352 | — | 0=OK | 0 | 0 / 0,0000 | `grill2.001` → `grill2.001` |
| 72 | `v_door02_Mesh1.011[0]` | 405 / 405 | 352 / 352 | — | 0=OK | 0 | 0 / 0,0000 | `grill2.001` → `grill2.001` |
| 73 | `v_door02_Mesh1.012[0]` | 405 / 405 | 352 / 352 | — | 0=OK | 0 | 0 / 0,0000 | `grill2.001` → `grill2.001` |
| 74 | `wall_01_Mesh1[0]` | 282 / 282 | 440 / 440 | — | 0=OK | 0 | 0 / 0,0000 | `wall02.029` → `wall02.029` |
| 75 | `wall_02_Mesh1[0]` | 282 / 282 | 440 / 440 | — | 0=OK | 0 | 0 / 0,0000 | `wall02.030` → `wall02.030` |
| 76 | `wall_03_Mesh1[0]` | 282 / 282 | 440 / 440 | — | 0=OK | 0 | 0 / 0,0000 | `wall02.031` → `wall02.031` |
| 77 | `a?aa??a?，a?§a?￣a??E9_Mesh1[0]` | 362 / 362 | 280 / 280 | — | 0=OK | 0 | 0 / 0,0000 | `grill_1_1.013` → `grill_1_1.013` |
| 78 | `a?・a?§a??a??E3_Mesh1[0]` | 4 / 4 | 2 / 2 | — | 0=OK | 0 | 0 / 0,0000 | `floor.007` → `floor.007` |
| 79 | `a?・a?§a??a??E3_Mesh2[0]` | 628 / 628 | 358 / 358 | — | 0=OK | 0 | 0 / 0,0000 | `Material #27.003` → `Material #27.003` |
| 80 | `dsfh_Mesh1[0]` | 8 / 8 | 4 / 4 | — | 0=OK | 0 | 0 / 0,0000 | `Material_#96.001` → `Material_#96.001` |

Resumo de atributos: 0/81 malhas perdem canal de cor; 0/81 perdem canal UV; 0 valores de cor e 0 valores UV diferentes. 0 malhas têm vértices com mais de quatro influências; soma dos pesos a partir da quinta entrada (a ordem original da paleta, sem normalizar) = 0,0000. Diferenças de pesos: 0 componentes; diferenças de joint remapeado: 0.

### Materiais (GMD → GLB)

| Material | Cores GFD / extras | Mapas GFD → extras.gfd | Configuração GFD → glTF core/extras |
|---|---|---|---|
| `13 - Default.003` | legacy color set; A raw=OK, A efetiva=OK, D raw=OK, D efetiva=OK, E raw=OK, E efetiva=OK, S raw=OK, S efetiva=sem flag | diffuse:f010_misc_dk.dds → f010_misc_dk.dds (texture 2) | Opaque, alphaClip=0/Greater, flags=HasAmbientColor, HasDiffuseColor, ApplyFog, HasEmissiveColor, EnableLight, ReceiveShadow, CastShadow, HasAttributes, HasDiffuseMap; campos estáticos GFD 16/16 OK; 1 mapas GFD |
| `13 - Default.004` | legacy color set; A raw=OK, A efetiva=OK, D raw=OK, D efetiva=OK, E raw=OK, E efetiva=OK, S raw=OK, S efetiva=sem flag | diffuse:f010_misc_dk.dds → f010_misc_dk.dds (texture 2) | Opaque, alphaClip=0/Greater, flags=HasAmbientColor, HasDiffuseColor, ApplyFog, HasEmissiveColor, EnableLight, ReceiveShadow, CastShadow, HasAttributes, HasDiffuseMap; campos estáticos GFD 16/16 OK; 1 mapas GFD |
| `13 - Default.005` | legacy color set; A raw=OK, A efetiva=OK, D raw=OK, D efetiva=OK, E raw=OK, E efetiva=OK, S raw=OK, S efetiva=sem flag | diffuse:f010_misc_dk.dds → f010_misc_dk.dds (texture 2) | Opaque, alphaClip=0/Greater, flags=HasAmbientColor, HasDiffuseColor, ApplyFog, HasEmissiveColor, EnableLight, ReceiveShadow, CastShadow, HasAttributes, HasDiffuseMap; campos estáticos GFD 16/16 OK; 1 mapas GFD |
| `13 - Default_1_1.001` | legacy color set; A raw=OK, A efetiva=OK, D raw=OK, D efetiva=OK, E raw=OK, E efetiva=OK, S raw=OK, S efetiva=sem flag | diffuse:f010_misc_dk.dds → f010_misc_dk.dds (texture 2) | Opaque, alphaClip=0/Greater, flags=HasAmbientColor, HasDiffuseColor, ApplyFog, HasEmissiveColor, EnableLight, ReceiveShadow, CastShadow, HasAttributes, HasDiffuseMap; campos estáticos GFD 16/16 OK; 1 mapas GFD |
| `bed01.001` | legacy color set; A raw=OK, A efetiva=OK, D raw=OK, D efetiva=OK, E raw=OK, E efetiva=OK, S raw=OK, S efetiva=sem flag | diffuse:f010_bed.dds → f010_bed.dds (texture 17) | Opaque, alphaClip=0/Greater, flags=HasAmbientColor, HasDiffuseColor, ApplyFog, HasEmissiveColor, EnableLight, ReceiveShadow, CastShadow, HasAttributes, HasDiffuseMap; campos estáticos GFD 16/16 OK; 1 mapas GFD |
| `chain.002` | legacy color set; A raw=OK, A efetiva=OK, D raw=OK, D efetiva=OK, E raw=OK, E efetiva=OK, S raw=OK, S efetiva=sem flag | diffuse:f010_003_iron.dds → f010_003_iron.dds (texture 11) | Opaque, alphaClip=0/Greater, flags=HasAmbientColor, HasDiffuseColor, ApplyFog, HasEmissiveColor, EnableLight, ReceiveShadow, CastShadow, HasAttributes, HasDiffuseMap; campos estáticos GFD 16/16 OK; 1 mapas GFD |
| `chain.003` | legacy color set; A raw=OK, A efetiva=OK, D raw=OK, D efetiva=OK, E raw=OK, E efetiva=OK, S raw=OK, S efetiva=sem flag | diffuse:f010_003_iron.dds → f010_003_iron.dds (texture 11) | Opaque, alphaClip=0/Greater, flags=HasAmbientColor, HasDiffuseColor, ApplyFog, HasEmissiveColor, EnableLight, ReceiveShadow, CastShadow, HasAttributes, HasDiffuseMap; campos estáticos GFD 16/16 OK; 1 mapas GFD |
| `chain_1.001` | legacy color set; A raw=OK, A efetiva=OK, D raw=OK, D efetiva=OK, E raw=OK, E efetiva=OK, S raw=OK, S efetiva=sem flag | diffuse:f010_003_iron.dds → f010_003_iron.dds (texture 11) | Opaque, alphaClip=0/Greater, flags=HasAmbientColor, HasDiffuseColor, ApplyFog, HasEmissiveColor, EnableLight, ReceiveShadow, CastShadow, HasAttributes, HasDiffuseMap; campos estáticos GFD 16/16 OK; 1 mapas GFD |
| `chain_1_1.002` | legacy color set; A raw=OK, A efetiva=OK, D raw=OK, D efetiva=OK, E raw=OK, E efetiva=OK, S raw=OK, S efetiva=sem flag | diffuse:f010_003_iron.dds → f010_003_iron.dds (texture 11) | Opaque, alphaClip=0/Greater, flags=HasAmbientColor, HasDiffuseColor, ApplyFog, HasEmissiveColor, EnableLight, ReceiveShadow, CastShadow, HasAttributes, HasDiffuseMap; campos estáticos GFD 16/16 OK; 1 mapas GFD |
| `chain_1_1.003` | legacy color set; A raw=OK, A efetiva=OK, D raw=OK, D efetiva=OK, E raw=OK, E efetiva=OK, S raw=OK, S efetiva=sem flag | diffuse:f010_003_iron.dds → f010_003_iron.dds (texture 11) | Opaque, alphaClip=0/Greater, flags=HasAmbientColor, HasDiffuseColor, ApplyFog, HasEmissiveColor, EnableLight, ReceiveShadow, CastShadow, HasAttributes, HasDiffuseMap; campos estáticos GFD 16/16 OK; 1 mapas GFD |
| `chair01.001` | legacy color set; A raw=OK, A efetiva=OK, D raw=OK, D efetiva=OK, E raw=OK, E efetiva=OK, S raw=OK, S efetiva=sem flag | diffuse:f010_chair.dds → f010_chair.dds (texture 12) | Opaque, alphaClip=0/Greater, flags=HasAmbientColor, HasDiffuseColor, ApplyFog, HasEmissiveColor, EnableLight, ReceiveShadow, CastShadow, HasAttributes, HasDiffuseMap; campos estáticos GFD 16/16 OK; 1 mapas GFD |
| `chair02.001` | legacy color set; A raw=OK, A efetiva=OK, D raw=OK, D efetiva=OK, E raw=OK, E efetiva=OK, S raw=OK, S efetiva=sem flag | diffuse:f010_chair.dds → f010_chair.dds (texture 12) | Opaque, alphaClip=0/Greater, flags=HasAmbientColor, HasDiffuseColor, ApplyFog, HasEmissiveColor, EnableLight, ReceiveShadow, CastShadow, HasAttributes, HasDiffuseMap; campos estáticos GFD 16/16 OK; 1 mapas GFD |
| `floor.004` | legacy color set; A raw=OK, A efetiva=OK, D raw=OK, D efetiva=OK, E raw=OK, E efetiva=OK, S raw=OK, S efetiva=sem flag | diffuse:f010_003_floor01.dds → f010_003_floor01.dds (texture 6) | Opaque, alphaClip=0/Greater, flags=HasAmbientColor, HasDiffuseColor, ApplyFog, HasEmissiveColor, EnableLight, ReceiveShadow, CastShadow, HasAttributes, HasDiffuseMap; campos estáticos GFD 16/16 OK; 1 mapas GFD |
| `floor.005` | legacy color set; A raw=OK, A efetiva=OK, D raw=OK, D efetiva=OK, E raw=OK, E efetiva=OK, S raw=OK, S efetiva=sem flag | diffuse:f010_003_floor01.dds → f010_003_floor01.dds (texture 6) | Opaque, alphaClip=0/Greater, flags=HasAmbientColor, HasDiffuseColor, ApplyFog, HasEmissiveColor, EnableLight, ReceiveShadow, CastShadow, HasAttributes, HasDiffuseMap; campos estáticos GFD 16/16 OK; 1 mapas GFD |
| `floor.006` | legacy color set; A raw=OK, A efetiva=OK, D raw=OK, D efetiva=OK, E raw=OK, E efetiva=OK, S raw=OK, S efetiva=sem flag | diffuse:f010_003_floor01.dds → f010_003_floor01.dds (texture 6) | Opaque, alphaClip=0/Greater, flags=HasAmbientColor, HasDiffuseColor, ApplyFog, HasEmissiveColor, EnableLight, ReceiveShadow, CastShadow, HasAttributes, HasDiffuseMap; campos estáticos GFD 16/16 OK; 1 mapas GFD |
| `floor.007` | legacy color set; A raw=OK, A efetiva=OK, D raw=OK, D efetiva=OK, E raw=OK, E efetiva=OK, S raw=OK, S efetiva=sem flag | diffuse:f010_003_floor01.dds → f010_003_floor01.dds (texture 6) | Opaque, alphaClip=0/Greater, flags=HasAmbientColor, HasDiffuseColor, ApplyFog, HasEmissiveColor, EnableLight, ReceiveShadow, CastShadow, HasAttributes, HasDiffuseMap; campos estáticos GFD 16/16 OK; 1 mapas GFD |
| `floor02.001` | legacy color set; A raw=OK, A efetiva=OK, D raw=OK, D efetiva=OK, E raw=OK, E efetiva=OK, S raw=OK, S efetiva=sem flag | diffuse:f010_003_floor02.dds → f010_003_floor02.dds (texture 7) | Opaque, alphaClip=0/Greater, flags=HasAmbientColor, HasDiffuseColor, ApplyFog, HasEmissiveColor, EnableLight, ReceiveShadow, CastShadow, HasAttributes, HasDiffuseMap; campos estáticos GFD 16/16 OK; 1 mapas GFD |
| `floor03.008` | legacy color set; A raw=OK, A efetiva=OK, D raw=OK, D efetiva=OK, E raw=OK, E efetiva=OK, S raw=OK, S efetiva=sem flag | diffuse:f010_003_floor03.dds → f010_003_floor03.dds (texture 1) | Opaque, alphaClip=0/Greater, flags=HasAmbientColor, HasDiffuseColor, ApplyFog, HasEmissiveColor, EnableLight, ReceiveShadow, CastShadow, HasAttributes, HasDiffuseMap; campos estáticos GFD 16/16 OK; 1 mapas GFD |
| `floor03.009` | legacy color set; A raw=OK, A efetiva=OK, D raw=OK, D efetiva=OK, E raw=OK, E efetiva=OK, S raw=OK, S efetiva=sem flag | diffuse:f010_103_floor03.dds → f010_103_floor03.dds (texture 3) | Opaque, alphaClip=0/Greater, flags=HasAmbientColor, HasDiffuseColor, ApplyFog, HasEmissiveColor, EnableLight, ReceiveShadow, CastShadow, HasAttributes, HasDiffuseMap; campos estáticos GFD 16/16 OK; 1 mapas GFD |
| `floor03_shadow.001` | legacy color set; A raw=OK, A efetiva=OK, D raw=OK, D efetiva=OK, E raw=OK, E efetiva=OK, S raw=OK, S efetiva=sem flag | diffuse:f010_003_floor03.dds → f010_003_floor03.dds (texture 1) | Opaque, alphaClip=0/Greater, flags=HasAmbientColor, HasDiffuseColor, ApplyFog, HasEmissiveColor, EnableLight, ReceiveShadow, CastShadow, HasAttributes, HasDiffuseMap; campos estáticos GFD 16/16 OK; 1 mapas GFD |
| `glow.001` | legacy color set; A raw=OK, A efetiva=OK, D raw=OK, D efetiva=OK, E raw=OK, E efetiva=OK, S raw=OK, S efetiva=sem flag | diffuse:f010_003_iron.dds → f010_003_iron.dds (texture 11) | Opaque, alphaClip=0/Greater, flags=HasAmbientColor, HasDiffuseColor, ApplyFog, HasEmissiveColor, EnableLight, ReceiveShadow, CastShadow, HasAttributes, HasDiffuseMap; campos estáticos GFD 16/16 OK; 1 mapas GFD |
| `glow_door.001` | legacy color set; A raw=OK, A efetiva=OK, D raw=OK, D efetiva=OK, E raw=OK, E efetiva=OK, S raw=OK, S efetiva=sem flag | diffuse:f010_003_iron.dds → f010_003_iron.dds (texture 11) | Opaque, alphaClip=0/Greater, flags=HasAmbientColor, HasDiffuseColor, ApplyFog, HasEmissiveColor, EnableLight, ReceiveShadow, CastShadow, HasAttributes, HasDiffuseMap; campos estáticos GFD 16/16 OK; 1 mapas GFD |
| `gold.001` | legacy color set; A raw=OK, A efetiva=OK, D raw=OK, D efetiva=OK, E raw=OK, E efetiva=OK, S raw=OK, S efetiva=sem flag | diffuse:f010_003_light_stand.dds → f010_003_light_stand.dds (texture 0) | Opaque, alphaClip=0/Greater, flags=HasAmbientColor, HasDiffuseColor, ApplyFog, HasEmissiveColor, EnableLight, ReceiveShadow, CastShadow, HasAttributes, HasDiffuseMap; campos estáticos GFD 16/16 OK; 1 mapas GFD |
| `grill.003` | legacy color set; A raw=OK, A efetiva=OK, D raw=OK, D efetiva=OK, E raw=OK, E efetiva=OK, S raw=OK, S efetiva=sem flag | diffuse:f010_003_iron.dds → f010_003_iron.dds (texture 11) | Opaque, alphaClip=0/Greater, flags=HasAmbientColor, HasDiffuseColor, ApplyFog, HasEmissiveColor, EnableLight, ReceiveShadow, CastShadow, HasAttributes, HasDiffuseMap; campos estáticos GFD 16/16 OK; 1 mapas GFD |
| `grill.004` | legacy color set; A raw=OK, A efetiva=OK, D raw=OK, D efetiva=OK, E raw=OK, E efetiva=OK, S raw=OK, S efetiva=sem flag | diffuse:f010_003_iron.dds → f010_003_iron.dds (texture 11) | Opaque, alphaClip=0/Greater, flags=HasAmbientColor, HasDiffuseColor, ApplyFog, HasEmissiveColor, EnableLight, ReceiveShadow, CastShadow, HasAttributes, HasDiffuseMap; campos estáticos GFD 16/16 OK; 1 mapas GFD |
| `grill.005` | legacy color set; A raw=OK, A efetiva=OK, D raw=OK, D efetiva=OK, E raw=OK, E efetiva=OK, S raw=OK, S efetiva=sem flag | diffuse:f010_003_iron.dds → f010_003_iron.dds (texture 11) | Opaque, alphaClip=0/Greater, flags=HasAmbientColor, HasDiffuseColor, ApplyFog, HasEmissiveColor, EnableLight, ReceiveShadow, CastShadow, HasAttributes, HasDiffuseMap; campos estáticos GFD 16/16 OK; 1 mapas GFD |
| `grill2.001` | legacy color set; A raw=OK, A efetiva=OK, D raw=OK, D efetiva=OK, E raw=OK, E efetiva=OK, S raw=OK, S efetiva=sem flag | diffuse:f010_003_iron.dds → f010_003_iron.dds (texture 11) | Opaque, alphaClip=0/Greater, flags=HasAmbientColor, HasDiffuseColor, ApplyFog, HasEmissiveColor, EnableLight, ReceiveShadow, CastShadow, HasAttributes, HasDiffuseMap; campos estáticos GFD 16/16 OK; 1 mapas GFD |
| `grill:1.001` | legacy color set; A raw=OK, A efetiva=OK, D raw=OK, D efetiva=OK, E raw=OK, E efetiva=OK, S raw=OK, S efetiva=sem flag | diffuse:f010_003_iron.dds → f010_003_iron.dds (texture 11) | Opaque, alphaClip=0/Greater, flags=HasAmbientColor, HasDiffuseColor, ApplyFog, HasEmissiveColor, EnableLight, ReceiveShadow, CastShadow, HasAttributes, HasDiffuseMap; campos estáticos GFD 16/16 OK; 1 mapas GFD |
| `grill_1_1.007` | legacy color set; A raw=OK, A efetiva=OK, D raw=OK, D efetiva=OK, E raw=OK, E efetiva=OK, S raw=OK, S efetiva=sem flag | diffuse:f010_003_iron.dds → f010_003_iron.dds (texture 11) | Opaque, alphaClip=0/Greater, flags=HasAmbientColor, HasDiffuseColor, ApplyFog, HasEmissiveColor, EnableLight, ReceiveShadow, CastShadow, HasAttributes, HasDiffuseMap; campos estáticos GFD 16/16 OK; 1 mapas GFD |
| `grill_1_1.008` | legacy color set; A raw=OK, A efetiva=OK, D raw=OK, D efetiva=OK, E raw=OK, E efetiva=OK, S raw=OK, S efetiva=sem flag | diffuse:f010_003_iron.dds → f010_003_iron.dds (texture 11) | Opaque, alphaClip=0/Greater, flags=HasAmbientColor, HasDiffuseColor, ApplyFog, HasEmissiveColor, EnableLight, ReceiveShadow, CastShadow, HasAttributes, HasDiffuseMap; campos estáticos GFD 16/16 OK; 1 mapas GFD |
| `grill_1_1.009` | legacy color set; A raw=OK, A efetiva=OK, D raw=OK, D efetiva=OK, E raw=OK, E efetiva=OK, S raw=OK, S efetiva=sem flag | diffuse:f010_003_iron.dds → f010_003_iron.dds (texture 11) | Opaque, alphaClip=0/Greater, flags=HasAmbientColor, HasDiffuseColor, ApplyFog, HasEmissiveColor, EnableLight, ReceiveShadow, CastShadow, HasAttributes, HasDiffuseMap; campos estáticos GFD 16/16 OK; 1 mapas GFD |
| `grill_1_1.010` | legacy color set; A raw=OK, A efetiva=OK, D raw=OK, D efetiva=OK, E raw=OK, E efetiva=OK, S raw=OK, S efetiva=sem flag | diffuse:f010_003_iron.dds → f010_003_iron.dds (texture 11) | Opaque, alphaClip=0/Greater, flags=HasAmbientColor, HasDiffuseColor, ApplyFog, HasEmissiveColor, EnableLight, ReceiveShadow, CastShadow, HasAttributes, HasDiffuseMap; campos estáticos GFD 16/16 OK; 1 mapas GFD |
| `grill_1_1.011` | legacy color set; A raw=OK, A efetiva=OK, D raw=OK, D efetiva=OK, E raw=OK, E efetiva=OK, S raw=OK, S efetiva=sem flag | diffuse:f010_003_iron.dds → f010_003_iron.dds (texture 11) | Opaque, alphaClip=0/Greater, flags=HasAmbientColor, HasDiffuseColor, ApplyFog, HasEmissiveColor, EnableLight, ReceiveShadow, CastShadow, HasAttributes, HasDiffuseMap; campos estáticos GFD 16/16 OK; 1 mapas GFD |
| `grill_1_1.012` | legacy color set; A raw=OK, A efetiva=OK, D raw=OK, D efetiva=OK, E raw=OK, E efetiva=OK, S raw=OK, S efetiva=sem flag | diffuse:f010_003_iron.dds → f010_003_iron.dds (texture 11) | Opaque, alphaClip=0/Greater, flags=HasAmbientColor, HasDiffuseColor, ApplyFog, HasEmissiveColor, EnableLight, ReceiveShadow, CastShadow, HasAttributes, HasDiffuseMap; campos estáticos GFD 16/16 OK; 1 mapas GFD |
| `grill_1_1.013` | legacy color set; A raw=OK, A efetiva=OK, D raw=OK, D efetiva=OK, E raw=OK, E efetiva=OK, S raw=OK, S efetiva=sem flag | diffuse:f010_003_iron.dds → f010_003_iron.dds (texture 11) | Opaque, alphaClip=0/Greater, flags=HasAmbientColor, HasDiffuseColor, ApplyFog, HasEmissiveColor, EnableLight, ReceiveShadow, CastShadow, HasAttributes, HasDiffuseMap; campos estáticos GFD 16/16 OK; 1 mapas GFD |
| `kouro.002` | legacy color set; A raw=OK, A efetiva=OK, D raw=OK, D efetiva=OK, E raw=OK, E efetiva=OK, S raw=OK, S efetiva=sem flag | diffuse:f010_003_kouro.dds → f010_003_kouro.dds (texture 14) | Opaque, alphaClip=16/Greater, flags=HasAmbientColor, HasDiffuseColor, ApplyFog, HasEmissiveColor, EnableLight, AlphaTest, ReceiveShadow, CastShadow, HasAttributes, HasDiffuseMap; campos estáticos GFD 16/16 OK; 1 mapas GFD |
| `kouro.003` | legacy color set; A raw=OK, A efetiva=OK, D raw=OK, D efetiva=OK, E raw=OK, E efetiva=OK, S raw=OK, S efetiva=sem flag | diffuse:f010_003_kouro.dds → f010_003_kouro.dds (texture 14) | Opaque, alphaClip=16/Greater, flags=HasAmbientColor, HasDiffuseColor, ApplyFog, HasEmissiveColor, EnableLight, AlphaTest, ReceiveShadow, CastShadow, HasAttributes, HasDiffuseMap; campos estáticos GFD 16/16 OK; 1 mapas GFD |
| `Material #27.002` | legacy color set; A raw=OK, A efetiva=OK, D raw=OK, D efetiva=OK, E raw=OK, E efetiva=OK, S raw=OK, S efetiva=sem flag | diffuse:f010_003_wall01.dds → f010_003_wall01.dds (texture 13) | Opaque, alphaClip=0/Greater, flags=HasAmbientColor, HasDiffuseColor, ApplyFog, HasEmissiveColor, EnableLight, ReceiveShadow, CastShadow, HasAttributes, HasDiffuseMap; campos estáticos GFD 16/16 OK; 1 mapas GFD |
| `Material #27.003` | legacy color set; A raw=OK, A efetiva=OK, D raw=OK, D efetiva=OK, E raw=OK, E efetiva=OK, S raw=OK, S efetiva=sem flag | diffuse:f010_003_wall01.dds → f010_003_wall01.dds (texture 13) | Opaque, alphaClip=0/Greater, flags=HasAmbientColor, HasDiffuseColor, ApplyFog, HasEmissiveColor, EnableLight, ReceiveShadow, CastShadow, HasAttributes, HasDiffuseMap; campos estáticos GFD 16/16 OK; 1 mapas GFD |
| `Material #27_1.001` | legacy color set; A raw=OK, A efetiva=OK, D raw=OK, D efetiva=OK, E raw=OK, E efetiva=OK, S raw=OK, S efetiva=sem flag | diffuse:f010_003_wall03.dds → f010_003_wall03.dds (texture 10) | Opaque, alphaClip=0/Greater, flags=HasAmbientColor, HasDiffuseColor, ApplyFog, HasEmissiveColor, EnableLight, ReceiveShadow, CastShadow, HasAttributes, HasDiffuseMap; campos estáticos GFD 16/16 OK; 1 mapas GFD |
| `Material #644.006` | legacy color set; A raw=OK, A efetiva=OK, D raw=OK, D efetiva=OK, E raw=OK, E efetiva=OK, S raw=OK, S efetiva=sem flag | diffuse:f010_003_wall.dds → f010_003_wall.dds (texture 19) | Opaque, alphaClip=0/Greater, flags=HasAmbientColor, HasDiffuseColor, ApplyFog, HasEmissiveColor, EnableLight, ReceiveShadow, CastShadow, HasAttributes, HasDiffuseMap; campos estáticos GFD 16/16 OK; 1 mapas GFD |
| `Material_#96.001` | legacy color set; A raw=OK, A efetiva=OK, D raw=OK, D efetiva=OK, E raw=OK, E efetiva=OK, S raw=OK, S efetiva=sem flag | diffuse:f010_misc_01.dds → f010_misc_01.dds (texture 5) | Opaque, alphaClip=16/Greater, flags=HasAmbientColor, HasDiffuseColor, ApplyFog, HasEmissiveColor, EnableLight, AlphaTest, ReceiveShadow, CastShadow, HasAttributes, HasDiffuseMap; campos estáticos GFD 16/16 OK; 1 mapas GFD |
| `misc01.001` | legacy color set; A raw=OK, A efetiva=OK, D raw=OK, D efetiva=OK, E raw=OK, E efetiva=OK, S raw=OK, S efetiva=sem flag | diffuse:f010_misc_01.dds → f010_misc_01.dds (texture 5) | Opaque, alphaClip=16/Greater, flags=HasAmbientColor, HasDiffuseColor, ApplyFog, HasEmissiveColor, EnableLight, AlphaTest, ReceiveShadow, CastShadow, HasAttributes, HasDiffuseMap; campos estáticos GFD 16/16 OK; 1 mapas GFD |
| `misc02.001` | legacy color set; A raw=OK, A efetiva=OK, D raw=OK, D efetiva=OK, E raw=OK, E efetiva=OK, S raw=OK, S efetiva=sem flag | diffuse:f010_misc_01.dds → f010_misc_01.dds (texture 5) | Opaque, alphaClip=16/Greater, flags=HasAmbientColor, HasDiffuseColor, ApplyFog, HasEmissiveColor, EnableLight, AlphaTest, ReceiveShadow, CastShadow, HasAttributes, HasDiffuseMap; campos estáticos GFD 16/16 OK; 1 mapas GFD |
| `number_1.001` | legacy color set; A raw=OK, A efetiva=OK, D raw=OK, D efetiva=OK, E raw=OK, E efetiva=OK, S raw=OK, S efetiva=sem flag | diffuse:f010_003_number_font.dds → f010_003_number_font.dds (texture 15) | Opaque, alphaClip=0/Greater, flags=HasAmbientColor, HasDiffuseColor, ApplyFog, HasEmissiveColor, EnableLight, ReceiveShadow, CastShadow, HasAttributes, HasDiffuseMap; campos estáticos GFD 16/16 OK; 1 mapas GFD |
| `pass01.004` | legacy color set; A raw=OK, A efetiva=OK, D raw=OK, D efetiva=OK, E raw=OK, E efetiva=OK, S raw=OK, S efetiva=sem flag | diffuse:f010_003_floor03b.dds → f010_003_floor03b.dds (texture 18) | Opaque, alphaClip=0/Greater, flags=HasAmbientColor, HasDiffuseColor, ApplyFog, HasEmissiveColor, EnableLight, ReceiveShadow, CastShadow, HasAttributes, HasDiffuseMap; campos estáticos GFD 16/16 OK; 1 mapas GFD |
| `replace_0.001` | legacy color set; A raw=OK, A efetiva=OK, D raw=OK, D efetiva=OK, E raw=OK, E efetiva=sem flag, S raw=OK, S efetiva=sem flag |  | Opaque, alphaClip=0/Greater, flags=HasAmbientColor, HasDiffuseColor; campos estáticos GFD 16/16 OK; 0 mapas GFD |
| `shadow02.008` | legacy color set; A raw=OK, A efetiva=OK, D raw=OK, D efetiva=OK, E raw=OK, E efetiva=sem flag, S raw=OK, S efetiva=sem flag |  | Opaque, alphaClip=0/Greater, flags=HasAmbientColor, HasDiffuseColor; campos estáticos GFD 16/16 OK; 0 mapas GFD |
| `side.001` | legacy color set; A raw=OK, A efetiva=OK, D raw=OK, D efetiva=OK, E raw=OK, E efetiva=OK, S raw=OK, S efetiva=sem flag | diffuse:f010_003_side01.dds → f010_003_side01.dds (texture 8) | Opaque, alphaClip=0/Greater, flags=HasAmbientColor, HasDiffuseColor, ApplyFog, HasEmissiveColor, EnableLight, ReceiveShadow, CastShadow, HasAttributes, HasDiffuseMap; campos estáticos GFD 16/16 OK; 1 mapas GFD |
| `toilet.001` | legacy color set; A raw=OK, A efetiva=OK, D raw=OK, D efetiva=OK, E raw=OK, E efetiva=OK, S raw=OK, S efetiva=sem flag | diffuse:f010_003_misc01.dds → f010_003_misc01.dds (texture 16) | Opaque, alphaClip=0/Greater, flags=HasAmbientColor, HasDiffuseColor, ApplyFog, HasEmissiveColor, EnableLight, ReceiveShadow, CastShadow, HasAttributes, HasDiffuseMap; campos estáticos GFD 16/16 OK; 1 mapas GFD |
| `toilet:1.001` | legacy color set; A raw=OK, A efetiva=OK, D raw=OK, D efetiva=OK, E raw=OK, E efetiva=OK, S raw=OK, S efetiva=sem flag | diffuse:f010_003_misc01.dds → f010_003_misc01.dds (texture 16) | Opaque, alphaClip=0/Greater, flags=HasAmbientColor, HasDiffuseColor, ApplyFog, HasEmissiveColor, EnableLight, ReceiveShadow, CastShadow, HasAttributes, HasDiffuseMap; campos estáticos GFD 16/16 OK; 1 mapas GFD |
| `wall02.028` | legacy color set; A raw=OK, A efetiva=OK, D raw=OK, D efetiva=OK, E raw=OK, E efetiva=OK, S raw=OK, S efetiva=sem flag | diffuse:f010_003_wall02.dds → f010_003_wall02.dds (texture 4) | Opaque, alphaClip=0/Greater, flags=HasAmbientColor, HasDiffuseColor, ApplyFog, HasEmissiveColor, EnableLight, ReceiveShadow, CastShadow, HasAttributes, HasDiffuseMap; campos estáticos GFD 16/16 OK; 1 mapas GFD |
| `wall02.029` | legacy color set; A raw=OK, A efetiva=OK, D raw=OK, D efetiva=OK, E raw=OK, E efetiva=OK, S raw=OK, S efetiva=sem flag | diffuse:f010_003_wall02.dds → f010_003_wall02.dds (texture 4) | Opaque, alphaClip=0/Greater, flags=HasAmbientColor, HasDiffuseColor, ApplyFog, HasEmissiveColor, EnableLight, ReceiveShadow, CastShadow, HasAttributes, HasDiffuseMap; campos estáticos GFD 16/16 OK; 1 mapas GFD |
| `wall02.030` | legacy color set; A raw=OK, A efetiva=OK, D raw=OK, D efetiva=OK, E raw=OK, E efetiva=OK, S raw=OK, S efetiva=sem flag | diffuse:f010_003_wall02.dds → f010_003_wall02.dds (texture 4) | Opaque, alphaClip=0/Greater, flags=HasAmbientColor, HasDiffuseColor, ApplyFog, HasEmissiveColor, EnableLight, ReceiveShadow, CastShadow, HasAttributes, HasDiffuseMap; campos estáticos GFD 16/16 OK; 1 mapas GFD |
| `wall02.031` | legacy color set; A raw=OK, A efetiva=OK, D raw=OK, D efetiva=OK, E raw=OK, E efetiva=OK, S raw=OK, S efetiva=sem flag | diffuse:f010_003_wall02.dds → f010_003_wall02.dds (texture 4) | Opaque, alphaClip=0/Greater, flags=HasAmbientColor, HasDiffuseColor, ApplyFog, HasEmissiveColor, EnableLight, ReceiveShadow, CastShadow, HasAttributes, HasDiffuseMap; campos estáticos GFD 16/16 OK; 1 mapas GFD |
| `wood.001` | legacy color set; A raw=OK, A efetiva=OK, D raw=OK, D efetiva=OK, E raw=OK, E efetiva=OK, S raw=OK, S efetiva=sem flag | diffuse:f010_003_desk_l.dds → f010_003_desk_l.dds (texture 9) | Opaque, alphaClip=0/Greater, flags=HasAmbientColor, HasDiffuseColor, ApplyFog, HasEmissiveColor, EnableLight, ReceiveShadow, CastShadow, HasAttributes, HasDiffuseMap; campos estáticos GFD 16/16 OK; 1 mapas GFD |
| `wood:1.001` | legacy color set; A raw=OK, A efetiva=OK, D raw=OK, D efetiva=OK, E raw=OK, E efetiva=OK, S raw=OK, S efetiva=sem flag | diffuse:f010_003_desk_l.dds → f010_003_desk_l.dds (texture 9) | Opaque, alphaClip=0/Greater, flags=HasAmbientColor, HasDiffuseColor, ApplyFog, HasEmissiveColor, EnableLight, ReceiveShadow, CastShadow, HasAttributes, HasDiffuseMap; campos estáticos GFD 16/16 OK; 1 mapas GFD |

Resumo de materiais: 0 materiais fonte ausentes no GLB; 0 mapas fonte sem entrada em extras.gfd; cores com 0/1588 componentes diferentes; flags/configurações com 0/912 campos diferentes.

### Texturas, esqueleto e animações

- Texturas nomeadas em materiais: 20; entradas no dicionário do GMD: 20; imagens incorporadas no GLB: 20 (image/png: 20).
- Samplers por mapa: comparados 55; diferenças glTF em minificação 0, magnificação 0, wrap U 0, wrap V 0; parâmetros GFD originais ausentes/diferentes em extras 0.
- Os parâmetros de sampler por mapa conferem com o GLB.
- Esqueleto: 0 entradas de paleta no GMD, 0 nós de osso únicos → 0 joints GLB; inverseBindMatrices ausente; repetição de nó com matrizes diferentes: 0 grupo(s); entradas GMD iguais à matriz GLB: 0/0.
- Pesos GLB: até 4 influências por vértice. 0 malhas fonte excedem esse limite; diferenças numéricas de peso: 0 componentes; índices de joint remapeados diferentes: 0.
- Tracks de nó no GMD pack: 0, tracks de material 0; GLB: channels de nó 0, tracks em extras.gfdMaterialTracks 0.
- Materiais com flag HasUVAnimation: GMD 0, GLB extras.gfd 0; tracks materiais enumerados no próprio GMD: 0, tracks no GLB: 0.
- Observação: esta contagem cobre apenas animações contidas no próprio GMD; clips vindos de GAP/GAPs ou de outros assets associados não podem ser pareados por este utilitário sem esses arquivos.

### Exporter warnings

- Nó 'Arch50_016_Mesh1' tem escala não uniforme; a ordem de rotação/escala pode divergir.
- Nó 'Line05_Mesh1' tem escala não uniforme; a ordem de rotação/escala pode divergir.

