async function build(){
 msg.textContent='Entrando na Velvet Room…';
 await load('velvet/scene.js');
 const S=window.VELVET_SCENE,e=S.environment||{},C=S.camera;
 diagState.scene=S.name||'Velvet Room';diagState.objects=S.objects.length;diagState.assets=[];diagState.assetDefinitions=S.assets;diagState.camera=C;diagState.environment=e;diagState.lightDefinitions=S.lights;diagState.eyeMeshes=[];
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
  m.position.fromArray(o.position);m.rotation.set(...o.rotation);m.scale.fromArray(o.scale);m.visible=o.visible!==false;m.updateMatrixWorld(true);
  m.traverse(x=>{
   if(!x.isMesh)return;
   diagState.meshes++;x.castShadow=true;x.receiveShadow=true;x.frustumCulled=false;
   if(x.isSkinnedMesh){skin=true;x.frustumCulled=false;diagState.attributeStats.skinned++}
   const attrs=x.geometry&&x.geometry.attributes||{};
   if(attrs.uv2)diagState.attributeStats.uv1++;
   if(attrs.uv3)diagState.attributeStats.uv2++;
   if(attrs.color1)diagState.attributeStats.color1++;
   if(attrs.color2)diagState.attributeStats.color2++;
   // GLB exporter names these skinned meshes "eye r_0" / "eye l_0";
   // older exports may use "eye r_mesh0" / "eye l_mesh0".
   const eyeShell=/^eye[ _]?[rl](?:_mesh)?_?0$/i.test(x.name||'');
   const eyeDiagnostic=/eye|iris|pupil|kasan/i.test(x.name||'');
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
    if(eyeDiagnostic){
     let determinant=null;try{x.updateWorldMatrix(true,false);determinant=x.matrixWorld.determinant()}catch{}
     const materials=Array.isArray(x.material)?x.material:[x.material];
     const sourceMaterials=Array.isArray(original)?original:[original];
     diagState.eyeMeshes.push({object:o.name,mesh:x.name,skinned:!!x.isSkinnedMesh,visible:x.visible,worldDeterminant:determinant,ancestors:(()=>{const a=[];for(let p=x.parent;p;p=p.parent)a.push({name:p.name,scale:p.scale?[p.scale.x,p.scale.y,p.scale.z]:null});return a})(),attributes:Object.keys(attrs),materials:materials.map((mat,index)=>{const src=sourceMaterials[index],gfd=src&&src.userData&&src.userData.gfd||{};return{name:src&&src.name||mat&&mat.name,type:mat&&mat.type,side:mat&&mat.side,opacity:mat&&mat.opacity,transparent:mat&&mat.transparent,blending:mat&&mat.blending,map:!!(mat&&mat.map),mapEncoding:mat&&mat.map&&(mat.map.colorSpace||mat.map.encoding),gfd:{drawMethod:gfd.drawMethod,diffuseColor:gfd.diffuseColor,alphaClip:gfd.alphaClip,flags:gfd.flags,maps:gfd.maps}}})});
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
