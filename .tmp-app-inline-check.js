
(function(){
if(/widget=|quick=/.test(location.search+location.hash))return;
const box=document.getElementById('vr'),cv=box.querySelector('canvas'),msg=box.querySelector('p'),diag=box.querySelector('#vr-diag'),diagText=box.querySelector('#vr-diag-text'),diagButton=box.querySelector('#vr-diag-toggle'),diagCopy=box.querySelector('#vr-diag-copy'),time={value:0};
const diagState={scene:'não carregada',assets:[],assetDefinitions:[],objects:0,objectDetails:[],meshes:0,materials:0,texturedMaterials:0,materialDetails:[],camera:null,runtimeCamera:null,environment:null,gfdCandidates:new Set(),gfdApplied:new Set(),gfdFallback:new Set(),withoutGfd:new Set(),gfdMismatch:[],lights:[],lightDefinitions:[],rendererCapabilities:null,attributeStats:null,shaderErrors:[],runtimeErrors:[]};
let R,cam,room,chars,mixers=[],pulses=[],gfdMaterials=[],raf=0,last=0,ready=false,busy=false;
function updateDiag(){const lines=['Cena: '+diagState.scene,'Assets carregados: '+(diagState.assets.join(', ')||'nenhum'),'Objetos: '+diagState.objects+' | malhas: '+diagState.meshes,'Materiais: '+diagState.materials+' | com textura: '+diagState.texturedMaterials,'Perfil GFD: '+diagState.gfdCandidates.size+' materiais | shader aplicado: '+diagState.gfdApplied.size+' | fallback: '+diagState.gfdFallback.size+' | sem extras: '+diagState.withoutGfd.size,'Atributos: '+(diagState.attributeStats?JSON.stringify(diagState.attributeStats):'pendente'),'Renderer: Three r'+THREE.REVISION+' | saída='+(R?(R.outputEncoding===THREE.sRGBEncoding?'sRGB':'linear'):'—')+' | pixelRatio='+(R?R.getPixelRatio():'—'),'Câmera: '+(diagState.runtimeCamera?JSON.stringify(diagState.runtimeCamera):'não inicializada'),'Luzes:',...(diagState.lights.length?diagState.lights.map(x=>'  '+x):['  nenhuma']),'Compatibilidade shader:',...(diagState.gfdMismatch.length?diagState.gfdMismatch.map(x=>'  '+x):['  GLSL legado do GFD; UV0–2, cores 0–2 e skinning']),'Erros de shader:',...(diagState.shaderErrors.length?diagState.shaderErrors.map(x=>'  '+x):['  nenhum registrado']),'Erros de execução:',...(diagState.runtimeErrors.length?diagState.runtimeErrors.map(x=>'  '+x):['  nenhum'])];diagText.textContent=lines.join(String.fromCharCode(10));}
function diagnosticReport(){return {format:'gfd-velvet-render-diagnostics',version:1,scene:diagState.scene,renderer:{name:'Three.js',revision:THREE.REVISION,outputEncoding:R&&R.outputEncoding===THREE.sRGBEncoding?'sRGB':'linear',toneMapping:R?R.toneMapping:'—',pixelRatio:R?R.getPixelRatio():0,viewport:{cssWidth:cv.clientWidth,cssHeight:cv.clientHeight,drawingBufferWidth:cv.width,drawingBufferHeight:cv.height},capabilities:diagState.rendererCapabilities},camera:{exported:diagState.camera,runtime:diagState.runtimeCamera},lights:diagState.lightDefinitions,environment:diagState.environment,objects:diagState.objectDetails,assets:diagState.assetDefinitions,materials:diagState.materialDetails.map(m=>Object.assign({},m,{gfdProfileStatus:diagState.gfdApplied.has(m.uuid)?'applied':diagState.gfdFallback.has(m.uuid)?'fallback':diagState.withoutGfd.has(m.uuid)?'no-gfd-data':'not-compiled'})),summary:{meshCount:diagState.meshes,materialCount:diagState.materials,texturedMaterials:diagState.texturedMaterials,gfdCandidates:Array.from(diagState.gfdCandidates),gfdApplied:Array.from(diagState.gfdApplied),gfdFallback:Array.from(diagState.gfdFallback),withoutGfd:Array.from(diagState.withoutGfd),attributeStats:diagState.attributeStats,gfdShader:'default.glsl.fs ported',shaderMismatch:diagState.gfdMismatch},errors:{shader:diagState.shaderErrors,runtime:diagState.runtimeErrors}};}
const load=src=>new Promise((ok,no)=>{const s=document.createElement('script');s.src=src;s.onload=()=>{s.remove();ok()};s.onerror=()=>no(new Error('faltou '+src));document.head.appendChild(s)});
const col=a=>{if(Array.isArray(a))return new THREE.Color(a[0],a[1],a[2]);if(typeof a==='string'&&/^#?[0-9a-f]{6}$/i.test(a)){const h=a.replace('#','');return new THREE.Color(parseInt(h.slice(0,2),16)/255,parseInt(h.slice(2,4),16)/255,parseInt(h.slice(4,6),16)/255)}return new THREE.Color(a)};
// Velvet Room legacy material port. Keep this source synchronized with the
// inline implementation in the Android app's assets/index.html.
// Velvet Room legacy material port. Keep this source synchronized with the
// inline implementation in the Android app's assets/index.html.
// Velvet Room legacy material port. Keep this source synchronized with the
// inline implementation in the Android app's assets/index.html.
// Velvet Room legacy material port. Keep this source synchronized with the
// inline implementation in the Android app's assets/index.html.
// Velvet Room legacy material port. Keep this source synchronized with the
// inline implementation in the Android app's assets/index.html.
// Velvet Room legacy material port. Keep this source synchronized with the
// inline implementation in the Android app's assets/index.html.
// Velvet Room legacy material port. Keep this source synchronized with the
// inline implementation in the Android app's assets/index.html.
// Velvet Room legacy material port. Keep this source synchronized with the
// inline implementation in the Android app's assets/index.html.
// Velvet Room legacy material port. Keep this source synchronized with the
// inline implementation in the Android app's assets/index.html.
const GFD_VERTEX_SHADER = `
#include <common>
#include <skinning_pars_vertex>
attribute vec3 position;
attribute vec3 normal;
attribute vec2 uv;
attribute vec2 uv2;
attribute vec2 uv3;
attribute vec4 color;
attribute vec4 color1;
attribute vec4 color2;
varying vec3 fPosition;
varying vec3 fFacingNormal;
varying vec3 fWorldPosition;
varying vec2 fTex0;
varying vec2 fTex1;
varying vec2 fTex2;
varying vec4 fColor0;
varying vec4 fColor1;
varying vec4 fColor2;
void main() {
  #include <skinbase_vertex>
  #include <beginnormal_vertex>
  #include <skinnormal_vertex>
  #include <begin_vertex>
  #include <skinning_vertex>
  vec4 mvPosition = modelViewMatrix * vec4(transformed, 1.0);
  fPosition = mvPosition.xyz;
  fFacingNormal = mat3(modelViewMatrix) * objectNormal;
  fWorldPosition = (modelMatrix * vec4(transformed, 1.0)).xyz;
  fTex0 = uv;
  fTex1 = uv2;
  fTex2 = uv3;
  fColor0 = color;
  fColor1 = color1;
  fColor2 = color2;
  gl_Position = projectionMatrix * mvPosition;
}
`;

const GFD_FRAGMENT_SHADER = `
precision highp float;
varying vec3 fPosition;
varying vec3 fFacingNormal;
varying vec3 fWorldPosition;
varying vec2 fTex0;
varying vec2 fTex1;
varying vec2 fTex2;
varying vec4 fColor0;
varying vec4 fColor1;
varying vec4 fColor2;
uniform sampler2D uDiffuse;
uniform sampler2D uNormal;
uniform sampler2D uSpecular;
uniform sampler2D uReflection;
uniform sampler2D uHighlight;
uniform sampler2D uGlow;
uniform sampler2D uNight;
uniform sampler2D uDetail;
uniform sampler2D uShadow;
uniform vec4 uMatAmbient;
uniform vec4 uMatDiffuse;
uniform vec4 uMatEmissive;
uniform vec4 uMatSpecular;
uniform float uMatReflectivity;
uniform int uHighlightMapBlendMode;
uniform int uAlphaClip;
uniform vec3 uSceneAmbientColor;
uniform vec3 uSceneDiffuseColor;
uniform vec3 uSceneLightDirection;
uniform vec4 uMatToonLightColor;
uniform float uMatToonLightThreshold;
uniform float uMatToonLightFactor;
uniform float uMatToonShadowBrightness;
uniform float uMatToonShadowThreshold;
uniform float uMatToonShadowFactor;
uniform bool uHasDiffuseMap;
uniform bool uHasNormalMap;
uniform bool uHasSpecularMap;
uniform bool uHasReflectionMap;
uniform bool uHasHighlightMap;
uniform bool uHasGlowMap;
uniform bool uHasNightMap;
uniform bool uHasDetailMap;
uniform bool uHasShadowMap;
uniform bool uNormalMapSpecular;
uniform bool uAlphaTest;
uniform bool uEnableLight2;
uniform bool uHasEmissiveFlag2;
uniform bool uHasVertexColors;
uniform bool uShadowMapAdd;
uniform bool uShadowMapMultiply;
uniform bool uColorOrLerp;
uniform bool uReflectMapAdd;
uniform bool uGrayscale;
uniform bool uMatHasType0;
uniform bool uMatHasType1;
uniform bool uMatHasType4;
uniform bool uToonLightSemiTrans;
uniform bool uIsSelected;
uniform bool uOpaqueOutput;
uniform int uUvDiffuse;
uniform int uUvNormal;
uniform int uUvSpecular;
uniform int uUvHighlight;
uniform int uUvGlow;
uniform int uUvNight;
uniform int uUvDetail;
uniform int uUvShadow;

vec2 uvFor(int channel) {
  if (channel == 1) return fTex1;
  if (channel == 2) return fTex2;
  return fTex0;
}
vec3 calcTangent(vec3 pos, vec2 texCoord) {
  vec3 edge1 = dFdx(pos);
  vec3 edge2 = dFdy(pos);
  vec2 deltaUV1 = dFdx(texCoord);
  vec2 deltaUV2 = dFdy(texCoord);
  float f = 1.0 / (deltaUV1.x * deltaUV2.y - deltaUV2.x * deltaUV1.y);
  vec3 tangent;
  tangent.x = f * (deltaUV2.y * edge1.x - deltaUV1.y * edge2.x);
  tangent.y = f * (deltaUV2.y * edge1.y - deltaUV1.y * edge2.y);
  tangent.z = f * (deltaUV2.y * edge1.z - deltaUV1.y * edge2.z);
  return normalize(tangent);
}
vec4 shaderInfo(vec3 normalColor) {
  float phongShadow = 1.0;
  vec3 lightDirection = normalize(uSceneLightDirection);
  vec3 eyePos = normalize(-fPosition);
  if (uEnableLight2) phongShadow = dot(lightDirection, normalColor);
  float clampedPhongShadow = clamp(phongShadow, 0.0, 1.0);
  vec3 H = normalize(eyePos + lightDirection);
  float specular = uMatSpecular.a > 0.0 ? pow(max(dot(H, normalColor), 0.0), uMatSpecular.a) : 0.0;
  float baseRimLight = clamp(dot(normalColor, mix(eyePos, normalColor, -min(phongShadow, 0.0))), 0.0, 1.0);
  float rampedRimLight = pow(min(1.0 - baseRimLight, uMatToonLightThreshold) / uMatToonLightThreshold, uMatToonLightFactor);
  return vec4(phongShadow, clampedPhongShadow, specular, rampedRimLight);
}
void defaultShader(inout vec4 color, vec3 specularColor, vec4 shadowColor, vec4 info) {
  vec3 lightDiffuse = info.y * uSceneDiffuseColor;
  if (uShadowMapAdd) lightDiffuse = mix(uSceneDiffuseColor, lightDiffuse, shadowColor.r);
  else if (uShadowMapMultiply) lightDiffuse *= 1.0 - shadowColor.r;
  else lightDiffuse += shadowColor.rgb;
  if (uHasEmissiveFlag2) {
    if (uShadowMapAdd) {
      vec3 lmAmbient = mix(uSceneAmbientColor, uMatAmbient.rgb * uSceneAmbientColor, shadowColor.r);
      color.rgb *= uMatEmissive.rgb + lmAmbient + uMatDiffuse.rgb * lightDiffuse;
    } else color.rgb *= uMatEmissive.rgb + uMatAmbient.rgb * uSceneAmbientColor + uMatDiffuse.rgb * lightDiffuse;
  } else if (uShadowMapAdd) {
    vec3 lmAmbient = mix(uSceneAmbientColor, uMatAmbient.rgb * uSceneAmbientColor, shadowColor.r);
    color.rgb *= lmAmbient + uMatDiffuse.rgb * lightDiffuse;
  } else color.rgb *= uMatAmbient.rgb * uSceneAmbientColor + uMatDiffuse.rgb * lightDiffuse;
  color.rgb += uMatSpecular.rgb * info.z * mix(vec3(1.0), specularColor, float(uHasSpecularMap));
}
void characterShader(inout vec4 color, vec3 specularColor, vec4 shadowColor, vec4 info) {
  float shadowTex = 1.0 - shadowColor.r;
  float toonShadow = clamp(max(info.y - pow(uMatToonShadowThreshold, 1.8), 0.0) * uMatToonShadowFactor, 0.0, 1.0);
  if (uShadowMapAdd) toonShadow = clamp(toonShadow + uMatToonShadowBrightness + shadowTex, 0.0, 1.0);
  else if (uShadowMapMultiply) toonShadow = clamp(toonShadow * shadowTex + uMatToonShadowBrightness, 0.0, 1.0);
  else toonShadow = clamp(toonShadow + uMatToonShadowBrightness, 0.0, 1.0);
  if (uHasEmissiveFlag2)
    color.rgb *= uMatEmissive.rgb + mix(uMatAmbient.rgb * uSceneAmbientColor, uSceneAmbientColor + uMatDiffuse.rgb * uSceneDiffuseColor, toonShadow);
  else color.rgb *= mix(uMatAmbient.rgb * uSceneAmbientColor, uSceneAmbientColor + uMatDiffuse.rgb * uSceneDiffuseColor, toonShadow);
  color.rgb += uMatSpecular.rgb * info.z * mix(vec3(1.0), specularColor, float(uHasSpecularMap));
}
void personaShader(inout vec4 color, vec3 specularColor, vec4 shadowColor, vec4 info) {
  float shadowTex = 1.0 - shadowColor.r;
  float toonShadow = 1.0;
  if (uShadowMapAdd) toonShadow = clamp(toonShadow + uMatToonShadowBrightness + shadowTex, 0.0, 1.0);
  else if (uShadowMapMultiply) toonShadow = clamp(toonShadow * shadowTex + uMatToonShadowBrightness, 0.0, 1.0);
  if (uHasEmissiveFlag2) {
    if (uShadowMapAdd) {
      vec3 lmAmbient = mix(uSceneAmbientColor, uMatAmbient.rgb * uSceneAmbientColor, shadowColor.r);
      color.rgb *= uMatEmissive.rgb + lmAmbient + uMatDiffuse.rgb * toonShadow;
    } else color.rgb *= uMatEmissive.rgb + uMatAmbient.rgb * uSceneAmbientColor + uMatDiffuse.rgb * toonShadow;
  } else if (uShadowMapAdd) {
    vec3 lmAmbient = mix(uSceneAmbientColor, uMatAmbient.rgb * uSceneAmbientColor, shadowColor.r);
    color.rgb *= lmAmbient + uMatDiffuse.rgb * toonShadow;
  } else color.rgb *= uMatAmbient.rgb * uSceneAmbientColor + uMatDiffuse.rgb * toonShadow;
  color.rgb += uMatSpecular.rgb * info.z * mix(vec3(1.0), specularColor, float(uHasSpecularMap));
}
void applyReflection(inout vec4 color, vec3 reflectionColor, float specularMask) {
  if (uReflectMapAdd || uMatReflectivity >= 1.0) color.rgb += reflectionColor * uMatReflectivity * specularMask;
  else color.rgb = mix(color.rgb, reflectionColor, uMatReflectivity * specularMask);
}
void applyRimLight(inout vec4 color, vec4 info, float rimMask) {
  if (uToonLightSemiTrans) color.rgb += uMatToonLightColor.rgb * uSceneDiffuseColor * info.w * uMatToonLightColor.a * rimMask;
  else color.rgb = mix(color.rgb, uMatToonLightColor.rgb * uSceneDiffuseColor, info.w * uMatToonLightColor.a * rimMask);
}
void main() {
  vec4 color = vec4(1.0);
  vec3 facingNormal = normalize(fFacingNormal);
  vec4 normalColor = vec4(facingNormal, 1.0);
  vec3 specularColor = vec3(0.0);
  vec3 reflectionColor = vec3(0.0);
  vec4 shadowColor = vec4(0.0, 0.0, 0.0, 1.0);
  if (uHasDiffuseMap) { color = texture2D(uDiffuse, uvFor(uUvDiffuse)); color.a *= uMatDiffuse.a; }
  if (uHasNormalMap) {
    vec2 coord = uvFor(uUvNormal);
    normalColor = texture2D(uNormal, uvFor(uUvNormal));
    vec3 tangent = calcTangent(fPosition, coord);
    normalColor.y = 1.0 - normalColor.y;
    vec3 bitangent = cross(facingNormal, tangent);
    mat3 TBN = mat3(tangent, bitangent, facingNormal);
    normalColor.xyz = normalize(normalColor.xyz * 2.0 - 1.0);
    normalColor.xyz = normalize(TBN * normalColor.xyz);
  }
  if (uHasSpecularMap) specularColor = texture2D(uSpecular, uvFor(uUvSpecular)).rgb;
  if (uHasReflectionMap) {
    vec3 eyePos = normalize(-fPosition);
    vec3 reflectionCoord = reflect(eyePos, normalColor.xyz);
    reflectionColor = texture2D(uReflection, reflectionCoord.xy).rgb;
  }
  if (uHasHighlightMap) {
    vec4 highlightColor = texture2D(uHighlight, uvFor(uUvHighlight));
    float blendAmount = highlightColor.a * uMatAmbient.a;
    if (uHighlightMapBlendMode == 1) color.rgb = mix(color.rgb, highlightColor.rgb, blendAmount);
    else if (uHighlightMapBlendMode == 2) color.rgb += highlightColor.rgb * blendAmount;
    else if (uHighlightMapBlendMode == 3) color.rgb -= highlightColor.rgb * blendAmount;
    else if (uHighlightMapBlendMode == 4) color.rgb *= highlightColor.rgb * blendAmount;
  }
  if (uHasShadowMap) shadowColor = texture2D(uShadow, uvFor(uUvShadow));
  float specularMask = mix(specularColor.r, normalColor.a, float(uHasNormalMap && uNormalMapSpecular));
  vec4 info = shaderInfo(normalColor.xyz);
  if (uMatHasType0) { characterShader(color, specularColor, shadowColor, info); applyReflection(color, reflectionColor, specularMask); applyRimLight(color, info, shadowColor.a); }
  else if (uMatHasType1 || uMatHasType4) { personaShader(color, specularColor, shadowColor, info); applyReflection(color, reflectionColor, specularMask); applyRimLight(color, info, color.a); }
  else { defaultShader(color, specularColor, shadowColor, info); applyReflection(color, reflectionColor, specularMask); }
  if (uHasGlowMap) color.rgb += texture2D(uGlow, uvFor(uUvGlow)).rgb;
  if (uHasNightMap) color.rgb *= texture2D(uNight, uvFor(uUvNight)).rgb;
  if (uHasDetailMap) color.rgb *= texture2D(uDetail, uvFor(uUvDetail)).rgb * 2.0;
  if (uGrayscale) color.rgb = mix(color.rgb, vec3((color.r + color.g + color.b) / 3.0), fColor0.a);
  if (uHasVertexColors) color = uColorOrLerp ? vec4(mix(color.rgb, fColor0.rgb, fColor0.a), color.a) : color * fColor0;
  if (uAlphaTest && color.a < float(uAlphaClip) / 256.0) discard;
  if (uIsSelected) color = mix(color, vec4(1.0, 0.0, 0.0, 1.0), 0.5);
  gl_FragColor = color;
  if (uOpaqueOutput) gl_FragColor.a = 1.0;
}
`;

const GFD_FLAGS = new Set([
  'HasAmbientColor','HasDiffuseColor','HasSpecularColor','Transparency','HasVertexColors','ApplyFog','Diffusitivity','HasUVAnimation','HasEmissiveColor','HasReflection','EnableShadow','EnableLight','RenderWireframe','AlphaTest','ReceiveShadow','CastShadow','HasAttributes','HasOutline','SpecularInNormalMap','ReflectionCaster','HasDiffuseMap','HasNormalMap','HasSpecularMap','HasReflectionMap','HasHighlightMap','HasGlowMap','HasNightMap','HasDetailMap','HasShadowMap','HasTextureMap10','ExtraDistortion','Bit31'
]);
function hasNamedFlag(g, name) {
  return String(g.flags || '').split(/[,|]/).some(x => x.trim() === name);
}
function hasBit(value, bit) { return Math.floor((Number(value) || 0) / bit) % 2 >= 1; }
function gfdMapUv(flags, shift) { return Math.floor((Number(flags) || 0) / Math.pow(2, shift)) % 8; }
function gfdColor4(values, fallback) {
  const a = Array.isArray(values) ? values : fallback;
  return new THREE.Vector4(Number(a[0]), Number(a[1]), Number(a[2]), Number(a[3] === undefined ? 1 : a[3]));
}
function gfdNumber(value, fallback) { return value === undefined || value === null || !Number.isFinite(Number(value)) ? fallback : Number(value); }
function gfdDrawMethod(value) {
  const names = ['Opaque','Transparent','Add','Subtract','Modulate','ModulateTransparent','Modulate2Transparent','Advanced'];
  return typeof value === 'number' ? value : Math.max(0, names.indexOf(String(value || 'Opaque')));
}
function gfdHighlightMode(g) {
  if (Number.isFinite(Number(g.highlightMapBlendModeValue))) return Number(g.highlightMapBlendModeValue);
  return ({Lerp:1,Add:2,Subtract:3,Modulate:4})[g.highlightMapBlendMode] || 0;
}
const GFD_TEXTURE_CACHE = new WeakMap();
async function gfdTexture(parser, g, key, fallback) {
  const entry = g.maps && g.maps[key];
  if (entry && Number.isInteger(Number(entry.texture)) && parser && parser.getDependency) {
    let cache=GFD_TEXTURE_CACHE.get(parser);
    if(!cache){cache=new Map();GFD_TEXTURE_CACHE.set(parser,cache)}
    const index=Number(entry.texture);
    if(cache.has(index))return cache.get(index);
    const pending=parser.getDependency('texture',index).then(texture=>{
      if(!texture)return fallback||new THREE.Texture();
      const clone=texture.clone();
      clone.encoding=THREE.LinearEncoding; // GFD samples byte values directly; it has no sRGB decode in default.glsl.fs.
      clone.needsUpdate=true;
      return clone;
    });
    cache.set(index,pending);
    try{return await pending}catch(error){cache.delete(index);throw error}
  }
  return fallback || new THREE.Texture();
}
async function applyGfdMaterial(source, parser, lightingProfile, cache, gfdMaterials) {
  const g = source && source.userData && source.userData.gfd;
  if (!g || !Array.isArray(g.ambientColor) || !Array.isArray(g.diffuseColor)) {
    if (source) diagState.withoutGfd.add(source.uuid);
    return source;
  }
  // Keep the proven GLTF material path active until the custom GLSL path has
  // been validated in the Android WebView. The stage-4 shader currently clears
  // without displaying geometry there, despite successful asset parsing.
  if (!window.VELVET_ENABLE_GFD_SHADER) {
    diagState.gfdCandidates.add(source.uuid);
    diagState.gfdFallback.add(source.uuid);
    if (cache.has(source.uuid)) return cache.get(source.uuid);
    const fallback = new THREE.MeshBasicMaterial({
      name:source.name || 'GFD legacy fallback',
      map:source.map || null,
      color:gfdFallbackTint(g,lightingProfile),
      transparent:source.transparent,
      opacity:source.opacity,
      alphaTest:source.alphaTest,
      side:g.disableBackfaceCulling ? THREE.DoubleSide : (source.side === THREE.DoubleSide ? THREE.DoubleSide : THREE.FrontSide),
      depthTest:source.depthTest,
      depthWrite:source.depthWrite,
      blending:g.drawMethod === 'Add' ? THREE.AdditiveBlending : source.blending
    });
    fallback.userData = source.userData || {};
    fallback.toneMapped = false;
    cache.set(source.uuid,fallback);
    return fallback;
  }
  if (cache.has(source.uuid)) return cache.get(source.uuid);
  const pending = (async () => {
    diagState.gfdCandidates.add(source.uuid);
    const colorFlags = new Set(String(g.flags || '').split(/[,|]/).map(x => x.trim()));
    const maps = g.maps || {};
    const tex = {};
    for (const key of ['diffuse','normal','specular','reflection','highlight','glow','night','detail','shadow'])
      tex[key] = await gfdTexture(parser, g, key, key === 'diffuse' ? source.map : null);
    const fa = Number(g.flags2Value) || 0;
    const attr = g.legacyAttributes || {};
    const t0 = attr.type0 || {};
    const t1 = attr.type1 || {};
    const t4 = attr.type4 || {};
    const ttoon = t0.present ? t0 : (t1.present ? t1 : t4);
    const toonColor = gfdColor4(ttoon.color || ttoon.lightColor, [0.98,0.98,0.98,0.36]);
    const drawMethod = gfdDrawMethod(g.drawMethod);
    // GFD's draw method controls framebuffer blending. Material alpha alone
    // does not turn an Opaque surface into a blended surface.
    const transparent = drawMethod !== 0;
    const uniforms = {
      uDiffuse:{value:tex.diffuse},uNormal:{value:tex.normal},uSpecular:{value:tex.specular},uReflection:{value:tex.reflection},uHighlight:{value:tex.highlight},uGlow:{value:tex.glow},uNight:{value:tex.night},uDetail:{value:tex.detail},uShadow:{value:tex.shadow},
      uMatAmbient:{value:gfdColor4(g.ambientColor,[1,1,1,1])},uMatDiffuse:{value:gfdColor4(g.diffuseColor,[1,1,1,1])},uMatEmissive:{value:gfdColor4(g.emissiveColor,[0,0,0,0])},uMatSpecular:{value:gfdColor4(g.specularColor,[0,0,0,0])},
      uMatReflectivity:{value:Number(g.reflectivity)||0},uHighlightMapBlendMode:{value:gfdHighlightMode(g)},uAlphaClip:{value:Number(g.alphaClip)||0},
      uOpaqueOutput:{value:drawMethod===0},
      uSceneAmbientColor:{value:new THREE.Vector3()},uSceneDiffuseColor:{value:new THREE.Vector3()},uSceneLightDirection:{value:new THREE.Vector3(1,1,1).normalize()},
      uMatToonLightColor:{value:toonColor},uMatToonLightThreshold:{value:gfdNumber(ttoon.lightThreshold===undefined?ttoon.lightTreshold:ttoon.lightThreshold,0.7)},uMatToonLightFactor:{value:gfdNumber(ttoon.lightFactor,14)},
      uMatToonShadowBrightness:{value:gfdNumber(t0.lightBrightness,0.5)},uMatToonShadowThreshold:{value:gfdNumber(t0.shadowThreshold===undefined?t0.shadowTreshold:t0.shadowThreshold,0.5)},uMatToonShadowFactor:{value:gfdNumber(t0.shadowFactor,20)},
      uHasDiffuseMap:{value:colorFlags.has('HasDiffuseMap')},uHasNormalMap:{value:colorFlags.has('HasNormalMap')},uHasSpecularMap:{value:colorFlags.has('HasSpecularMap')},uHasReflectionMap:{value:colorFlags.has('HasReflectionMap')},uHasHighlightMap:{value:colorFlags.has('HasHighlightMap')},uHasGlowMap:{value:colorFlags.has('HasGlowMap')},uHasNightMap:{value:colorFlags.has('HasNightMap')},uHasDetailMap:{value:colorFlags.has('HasDetailMap')},uHasShadowMap:{value:colorFlags.has('HasShadowMap')},
      uNormalMapSpecular:{value:colorFlags.has('SpecularInNormalMap')},uAlphaTest:{value:colorFlags.has('AlphaTest')},uEnableLight2:{value:colorFlags.has('EnableLight')},uHasEmissiveFlag2:{value:hasBit(fa,256)},uHasVertexColors:{value:colorFlags.has('HasVertexColors')},
      uShadowMapAdd:{value:hasBit(fa,2)},uShadowMapMultiply:{value:hasBit(fa,4)},uColorOrLerp:{value:hasBit(fa,128)},uReflectMapAdd:{value:hasBit(fa,256)},uGrayscale:{value:hasBit(fa,512)},
      uMatHasType0:{value:!!t0.present},uMatHasType1:{value:!!t1.present},uMatHasType4:{value:!!t4.present},uToonLightSemiTrans:{value:hasBit(Number(t0.flagsValue)||0,4)},uIsSelected:{value:false},
      uUvDiffuse:{value:gfdMapUv(g.texCoordFlags0,0)},uUvNormal:{value:gfdMapUv(g.texCoordFlags0,3)},uUvSpecular:{value:gfdMapUv(g.texCoordFlags0,6)},uUvHighlight:{value:gfdMapUv(g.texCoordFlags0,12)},uUvGlow:{value:gfdMapUv(g.texCoordFlags0,15)},uUvNight:{value:gfdMapUv(g.texCoordFlags0,18)},uUvDetail:{value:gfdMapUv(g.texCoordFlags0,21)},uUvShadow:{value:gfdMapUv(g.texCoordFlags0,24)}
    };
    const mat = new THREE.ShaderMaterial({
      name:source.name || 'GFD legacy material',
      uniforms,vertexShader:GFD_VERTEX_SHADER,fragmentShader:GFD_FRAGMENT_SHADER,
      lights:false,fog:false,toneMapped:false,
      side:g.disableBackfaceCulling ? THREE.DoubleSide : THREE.FrontSide,
      transparent,depthWrite:!transparent,depthTest:true
    });
    mat.defaultAttributeValues = { color:[1,1,1,1],color1:[1,1,1,1],color2:[1,1,1,1],uv:[0,0],uv2:[0,0],uv3:[0,0],normal:[0,1,0],skinIndex:[0,0,0,0],skinWeight:[1,0,0,0] };
    mat.customProgramCacheKey = () => 'gfd-legacy-glsl-v1-skin-uv3-color3';
    mat.userData = source.userData || {};
    if (drawMethod === 2) {
      mat.blending=THREE.CustomBlending;mat.blendSrc=THREE.SrcAlphaFactor;mat.blendDst=THREE.OneFactor;mat.blendEquation=THREE.AddEquation;
      mat.blendSrcAlpha=THREE.ZeroFactor;mat.blendDstAlpha=THREE.OneFactor;mat.blendEquationAlpha=THREE.AddEquation;
    } else if (drawMethod === 4) {
      mat.blending=THREE.CustomBlending;mat.blendSrc=THREE.DstColorFactor;mat.blendDst=THREE.ZeroFactor;mat.blendEquation=THREE.AddEquation;
    }
    // GFD's OpenGL renderer only defines blend factors for methods 1, 2, and 4.
    // Other non-opaque methods use normal alpha blending here as a deterministic fallback.
    gfdMaterials.push({material:mat,profile:lightingProfile});
    diagState.gfdApplied.add(source.uuid);
    return mat;
  })();
  cache.set(source.uuid,pending);
  try { const material=await pending;cache.set(source.uuid,material);return material; }
  catch(error) { cache.delete(source.uuid);diagState.gfdFallback.add(source.uuid);throw error; }
}

function gfdLightColor(light) {
  return Array.isArray(light.colorLinear) ? light.colorLinear : col(light.color).toArray();
}
function gfdFallbackTint(g, profile) {
  const ambient = gfdColor4(g.ambientColor, [1,1,1,1]).toArray();
  const diffuse = gfdColor4(g.diffuseColor, [1,1,1,1]).toArray();
  const emissive = gfdColor4(g.emissiveColor, [0,0,0,0]).toArray();
  let sceneAmbient, sceneDiffuse;
  if (profile.isCharacter) {
    sceneAmbient = profile.characterAmbient.map(v => Number(v) * profile.ambientIntensity);
    sceneDiffuse = profile.characterDiffuse.map(Number);
  } else {
    sceneAmbient = profile.ambient.map(v => Number(v) * profile.ambientIntensity);
    const lights = profile.lights;
    const intensity = lights.length ? lights.reduce((sum,l) => sum + Math.max(0,Number(l.intensity)||0),0) / lights.length : 0;
    sceneDiffuse = [0,0,0];
    for (const light of lights) {
      const color = gfdLightColor(light);
      for (let i=0;i<3;i++) sceneDiffuse[i] += color[i] * Math.max(0,Number(light.intensity)||0) / Math.max(1,lights.length) * intensity;
    }
  }
  const emissiveEnabled = hasBit(Number(g.flags2Value)||0,256);
  const tint = [0,0,0];
  for (let i=0;i<3;i++) tint[i] = Math.min(1,Math.max(0,ambient[i]*sceneAmbient[i] + diffuse[i]*sceneDiffuse[i] + (emissiveEnabled?emissive[i]:0)));
  return new THREE.Color().setRGB(tint[0],tint[1],tint[2]);
}
function makeGfdLightingProfile(scene, environment, objectName) {
  const ambient = (scene.lights || []).find(light => light.type === 'ambient') || {color:'#DBE6FF',intensity:0.8};
  const isCharacter = !!(environment && environment.hasCharacterLighting && /^C\d/i.test(String(objectName || '')));
  return {
    isCharacter,
    ambient:gfdLightColor(ambient),
    ambientIntensity:Number(ambient.intensity) || 0,
    characterAmbient:environment && environment.characterAmbient || [0,0,0],
    characterDiffuse:environment && environment.characterDiffuse || [0,0,0],
    characterDirection:environment && environment.characterLightDirection || [1,1,1],
    lights:(scene.lights || []).filter(light => light.enabled !== false && light.type !== 'ambient')
  };
}
function updateGfdSceneLighting(entries, timeSeconds) {
  for (const entry of entries) {
    const u = entry.material.uniforms;
    const p = entry.profile;
    let ambient, diffuse, direction;
    if (p.isCharacter) {
      ambient = p.characterAmbient.map(value => Number(value) * p.ambientIntensity);
      diffuse = p.characterDiffuse.map(Number);
      direction = p.characterDirection.map(Number);
    } else {
      ambient = p.ambient.map(value => Number(value) * p.ambientIntensity);
      const lights = p.lights;
      const pulse = lights.reduce((sum, light) => sum + (light.dynamic ? Math.sin(timeSeconds * Number(light.pulseSpeed || 0) * Math.PI * 2) * Number(light.pulseAmount || 0) : 0), 0);
      const scale = lights.length ? Math.max(0, lights.reduce((sum, light) => sum + Number(light.intensity || 0) + (light.dynamic ? pulse : 0), 0) / lights.length) : 0;
      const sumColor = [0,0,0];
      const sumDirection = [0,0,0];
      for (const light of lights) {
        const intensity = Math.max(0, Number(light.intensity || 0) + (light.dynamic ? pulse : 0));
        const color = gfdLightColor(light);
        for (let axis=0;axis<3;axis++) sumColor[axis] += color[axis] * intensity;
        const pos=light.position||[0,0,0], target=light.target||[0,0,0], directionWeight=Math.max(0.001,Number(light.intensity||0));
        for (let axis=0;axis<3;axis++) sumDirection[axis] += (Number(pos[axis]||0)-Number(target[axis]||0))*directionWeight;
      }
      diffuse = lights.length ? sumColor.map(value => value / lights.length * scale) : [0,0,0];
      const length=Math.hypot(sumDirection[0],sumDirection[1],sumDirection[2]);
      direction = length < 0.0001 ? [1/Math.sqrt(3),1/Math.sqrt(3),1/Math.sqrt(3)] : sumDirection.map(value => value / length);
    }
    u.uSceneAmbientColor.value.fromArray(ambient);
    u.uSceneDiffuseColor.value.fromArray(diffuse);
    u.uSceneLightDirection.value.fromArray(direction);
  }
}

function addLight(l){
 if(l.enabled===false)return;
 const c=col(l.color),I=l.intensity;let o;
 if(l.type==='ambient')o=new THREE.AmbientLight(c,I);
 else if(l.type==='point')o=new THREE.PointLight(c,I,l.range,l.decay);
 else if(l.type==='spot')o=new THREE.SpotLight(c,I,l.range,l.spotAngle*Math.PI/180,l.penumbra,l.decay);
 else o=new THREE.DirectionalLight(c,I);
 if(l.position)o.position.fromArray(l.position);
 if(l.target&&o.target){o.target.position.fromArray(l.target);room.add(o.target)}
 if(l.dynamic)pulses.push([o,l]);if(l.type==='directional'||l.type==='spot'){o.castShadow=true;o.shadow.mapSize.set(2048,2048);o.shadow.bias=-.0001;o.shadow.normalBias=.02;if(o.isDirectionalLight){const sc=o.shadow.camera;sc.left=-1800;sc.right=1800;sc.top=1800;sc.bottom=-1800;sc.near=.5;sc.far=6000;sc.updateProjectionMatrix()}}
 room.add(o);
}
// névoa azul nos cantos (aproximação do customCornerFog do editor)
function fog(m,e){
 if(!e.customCornerFogEnabled)return;
 const c=e.customCornerFogColor,n=v=>v.toFixed(3);
 const previousCompile=m.onBeforeCompile,previousKey=m.customProgramCacheKey?m.customProgramCacheKey():'';
 m.onBeforeCompile=(sh,renderer)=>{
  if(previousCompile)previousCompile(sh,renderer);
  sh.uniforms.vt=time;
  sh.vertexShader='varying vec3 vW;\n'+sh.vertexShader.replace('#include <project_vertex>','#include <project_vertex>\nvW=(modelMatrix*vec4(transformed,1.)).xyz;');
  sh.fragmentShader='varying vec3 vW;uniform float vt;\n'+sh.fragmentShader.replace('#include <dithering_fragment>',
  `float t=vt*${n(e.customCornerFogMotionEnabled?e.customCornerFogMotionSpeed:0)};
   float w=sin(vW.x*.011+t*5.)*sin(vW.z*.014-t*4.)*${n(e.customCornerFogSpread*.5)};
   float d=length(vW.xz-vec2(${n(e.customCornerFogCenter[0])},${n(e.customCornerFogCenter[2])}))+w;
   float f=smoothstep(${n(e.customCornerFogRadius*.35)},${n(e.customCornerFogRadius)},d)*(1.-smoothstep(0.,${n(e.customCornerFogHeight*2)},vW.y));
   gl_FragColor.rgb=mix(gl_FragColor.rgb,vec3(${c.slice(0,3).map(n)}),clamp(f*${n(e.customCornerFogDensity*c[3])},0.,.85));`);
 };
 m.customProgramCacheKey=()=>previousKey+'|gfd-corner-fog-v1';
}
async function build(){
 msg.textContent='Entrando na Velvet Room…';
 await load('velvet/scene.js');
 const S=window.VELVET_SCENE,e=S.environment||{},C=S.camera;
 diagState.scene=S.name||'Velvet Room';diagState.objects=S.objects.length;diagState.assets=[];diagState.assetDefinitions=S.assets;diagState.camera=C;diagState.environment=e;diagState.lightDefinitions=S.lights;
 diagState.lights=S.lights.filter(l=>l.enabled!==false).map(l=>l.id+' '+l.type+' '+l.color+' intensidade='+l.intensity);
 if(e.hasCharacterLighting)diagState.lights.push('Igor ambient='+e.characterAmbient.join(',')+' diffuse='+e.characterDiffuse.join(','));
 R=new THREE.WebGLRenderer({canvas:cv,antialias:true,powerPreference:'high-performance'});
 R.outputEncoding=THREE.sRGBEncoding;R.toneMapping=THREE.NoToneMapping;R.toneMappingExposure=1;R.autoClear=false;R.shadowMap.enabled=false;R.shadowMap.type=THREE.PCFSoftShadowMap;
 R.debug.onShaderError=(gl,program,vs,fs)=>{const err=[gl.getShaderInfoLog(vs),gl.getShaderInfoLog(fs),gl.getProgramInfoLog(program)].filter(Boolean).join(' | ').slice(0,500);diagState.shaderErrors.push(err||'falha sem log');console.error('Velvet Room shader:',err);updateDiag()};
 R.setPixelRatio(Math.min(devicePixelRatio||1,2));const maxAnisotropy=R.capabilities.getMaxAnisotropy();const gl=R.getContext();
 diagState.rendererCapabilities={maxAnisotropy,maxTextureSize:R.capabilities.maxTextureSize,maxAttributes:R.capabilities.maxAttributes,webgl2:R.capabilities.isWebGL2,contextAttributes:gl.getContextAttributes()};
 R.setClearColor(S.background||'#000');room=new THREE.Scene();chars=new THREE.Scene();gfdMaterials=[];diagState.attributeStats={skinned:0,uv1:0,uv2:0,color1:0,color2:0,eyeShellsDoubleSided:0};
 cam=new THREE.PerspectiveCamera(C.fov,.8,Math.max(C.near,5),C.far);cam.position.fromArray(C.position);cam.lookAt(new THREE.Vector3().fromArray(C.target));
 S.lights.forEach(addLight);
 if(e.hasCharacterLighting){const ambient=S.lights.find(l=>l.type==='ambient');chars.add(new THREE.AmbientLight(col(e.characterAmbient),ambient?ambient.intensity:1));const d=new THREE.DirectionalLight(col(e.characterDiffuse),1);d.position.fromArray(e.characterLightDirection).multiplyScalar(1000);chars.add(d)}
 else room.children.filter(o=>o.isLight).forEach(o=>chars.add(o.clone()));
 const files={};
 for(const a of S.assets){
  await load('velvet/'+a.id+'.js');
  const buf=await (await fetch('data:application/octet-stream;base64,'+VELVET_DATA[a.id])).arrayBuffer();delete VELVET_DATA[a.id];
  files[a.id]=await new Promise((ok,no)=>new THREE.GLTFLoader().parse(buf,'',ok,no));diagState.assets.push(a.id);updateDiag();
 }
 for(const o of S.objects){
  const g=files[o.asset],m=g.scene;let skin=false;const meshStart=diagState.meshes;const profile=makeGfdLightingProfile(S,e,o.name);const materialCache=new Map();const jobs=[];
  m.position.fromArray(o.position);m.rotation.set(...o.rotation);m.scale.fromArray(o.scale);m.visible=o.visible!==false;
  m.traverse(x=>{
   if(!x.isMesh)return;
   diagState.meshes++;x.castShadow=true;x.receiveShadow=true;x.frustumCulled=false;
   if(x.isSkinnedMesh){skin=true;x.frustumCulled=false;diagState.attributeStats.skinned++}
   const attrs=x.geometry&&x.geometry.attributes||{};
   if(attrs.uv2)diagState.attributeStats.uv1++;
   if(attrs.uv3)diagState.attributeStats.uv2++;
   if(attrs.color1)diagState.attributeStats.color1++;
   if(attrs.color2)diagState.attributeStats.color2++;
   const eyeShell=/^eye [rl]_mesh0$/i.test(x.name||'');
   const original=Array.isArray(x.material)?x.material:[x.material];
   jobs.push(Promise.all(original.map(mat=>mat?applyGfdMaterial(mat,g.parser,profile,materialCache,gfdMaterials):mat)).then(materials=>{
    x.material=Array.isArray(x.material)?materials:materials[0];
    // One eye shell is under a negative-determinant mirrored parent in the
    // exported glTF. Keep both shells visible instead of letting mirrored
    // winding remove one eye's pupil in the WebGL fallback.
    if(eyeShell){
     const eyeMaterials=Array.isArray(x.material)?x.material:[x.material];
     const twoSided=eyeMaterials.map(mat=>{if(!mat)return mat;const copy=mat.clone();copy.side=THREE.DoubleSide;copy.needsUpdate=true;return copy});
     x.material=Array.isArray(x.material)?twoSided:twoSided[0];
     diagState.attributeStats.eyeShellsDoubleSided++;
    }
    for(let i=0;i<original.length;i++){
     const source=original[i],mat=materials[i];if(!source||!mat)continue;
     const gd=source.userData&&source.userData.gfd;
     diagState.materials++;
     const textured=gd?Object.values(gd.maps||{}).some(map=>Number.isInteger(Number(map.texture))&&Number(map.texture)>=0):!!(source.map||source.normalMap||source.emissiveMap);
     if(textured)diagState.texturedMaterials++;
     diagState.materialDetails.push({uuid:source.uuid,object:o.name,asset:o.asset,name:source.name,type:mat.type,shader:mat.isShaderMaterial?'GFD legacy GLSL':'Three fallback',opacity:mat.opacity===undefined?1:mat.opacity,transparent:mat.transparent,textureFlags:gd?Object.fromEntries(['diffuse','normal','specular','reflection','highlight','glow','night','detail','shadow'].map(k=>[k,!!(gd.maps&&gd.maps[k])])):{diffuse:!!source.map,normal:!!source.normalMap},gfd:gd||null});
    }
   }));
  });
  await Promise.all(jobs);
  diagState.objectDetails.push({name:o.name,asset:o.asset,visible:o.visible!==false,position:o.position,rotation:o.rotation,scale:o.scale,animation:o.animation||null,meshCount:diagState.meshes-meshStart,lightingProfile:profile.isCharacter?'GFD character':'GFD scene'});updateDiag();
  m.traverse(x=>{if(!x.isMesh)return;const mats=Array.isArray(x.material)?x.material:[x.material];for(const mat of mats)if(mat&&!mat.isShaderMaterial)fog(mat,e)});
  (profile.isCharacter?chars:room).add(m);
  const a=o.animation,clip=a&&THREE.AnimationClip.findByName(g.animations,a.clip);
  if(clip){const mx=new THREE.AnimationMixer(m),act=mx.clipAction(clip);act.setLoop(a.loop?THREE.LoopRepeat:THREE.LoopOnce);act.clampWhenFinished=true;act.timeScale=a.speed;act.play();mixers.push(mx)}
 }
 ready=true;msg.textContent='';updateDiag();
}
function size(){
 const w=cv.clientWidth,h=cv.clientHeight;R.setSize(w,h,false);cam.aspect=w/h;
 // mantém os três personagens no quadro em telas estreitas
 const C=VELVET_SCENE.camera,t=Math.tan(C.fov*Math.PI/360);
 cam.fov=2*Math.atan(Math.max(t,t*1.15/cam.aspect))*180/Math.PI;cam.updateProjectionMatrix();diagState.runtimeCamera={position:cam.position.toArray(),target:VELVET_SCENE.camera.target,fov:cam.fov,aspect:cam.aspect,near:cam.near,far:cam.far};updateDiag();
}
function frame(now){
 raf=requestAnimationFrame(frame);
 const dt=Math.min((now-last)/1000,.1);last=now;time.value=now/1000;
 mixers.forEach(m=>m.update(dt));
 pulses.forEach(([o,l])=>o.intensity=l.intensity*(1+Math.sin(now/1000*l.pulseSpeed*6.283)*l.pulseAmount));
 updateGfdSceneLighting(gfdMaterials,now/1000);
 R.clear();R.render(room,cam);R.render(chars,cam);
}
function run(on){cancelAnimationFrame(raf);if(on&&ready){size();last=performance.now();raf=requestAnimationFrame(frame)}}
async function open(){
 box.classList.add('open');
 if(!ready&&!busy){busy=true;try{await build()}catch(err){console.error(err);diagState.runtimeErrors.push(String(err.message||err).slice(0,300));msg.textContent='Não foi possível abrir a sala: '+err.message;updateDiag()}busy=false}
 run(box.classList.contains('open'));
}
diagButton.onclick=()=>{diag.hidden=!diag.hidden;diagButton.setAttribute('aria-expanded',String(!diag.hidden));updateDiag()};
diagCopy.onclick=async()=>{const report=JSON.stringify(diagnosticReport(),null,2);try{if(!navigator.clipboard||!navigator.clipboard.writeText)throw new Error('clipboard indisponível');await navigator.clipboard.writeText(report);msg.textContent='Relatório JSON copiado.'}catch(e){const area=document.createElement('textarea');area.value=report;area.style.position='fixed';area.style.opacity='0';box.appendChild(area);area.select();const copied=document.execCommand('copy');area.remove();msg.textContent=copied?'Relatório JSON copiado.':'Não foi possível copiar; o JSON está no painel.';if(!copied)diagText.textContent=report}};
box.querySelector('button[aria-label="Fechar"]').onclick=()=>{box.classList.remove('open');run(false)};
window.addEventListener('error',e=>{if(box.classList.contains('open')){diagState.runtimeErrors.push(String(e.message||e.error||'erro').slice(0,300));updateDiag()}});
window.addEventListener('unhandledrejection',e=>{if(box.classList.contains('open')){diagState.runtimeErrors.push(String(e.reason&&e.reason.message||e.reason||'rejeição').slice(0,300));updateDiag()}});
document.addEventListener('visibilitychange',()=>run(!document.hidden&&box.classList.contains('open')));
addEventListener('resize',()=>run(box.classList.contains('open')));
const tabs=document.querySelector('.pg-tabs');
if(tabs){tabs.insertAdjacentHTML('beforeend','<button type="button" class="pg-tab" id="pgt-vr"><span>Velvet Room</span></button>');tabs.lastChild.onclick=open}
})();
