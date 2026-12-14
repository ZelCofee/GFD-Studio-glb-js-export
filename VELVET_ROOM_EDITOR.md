# Velvet Room Editor

The GFD Studio **Velvet Room** tab composes multiple models into one scene and exports
the result for Persona Navigator.

## Current workflow

1. Open **Velvet Room** in the right-side editor tabs.
2. Use **Add Model** for `.gmd`, `.gfs`, `.fbx`, `.glb`, `.js`, `.dae`, or `.obj` assets.
   FBX and other Assimp formats go through the existing model conversion options dialog.
   A `.js` from GFD Studio is read as a `window.PERSONAS` entry containing base64 GLB data;
   the script is parsed as text and never executed.
3. Use **Add Animation** to import `.gap` packs, an `.gmd` containing an animation pack,
   or animation clips from `.glb`/supported `.js` files, then choose a clip in the Animation list.
4. Edit position, rotation, and scale in the scene panel. The center viewport previews
   all visible scene objects; its existing mouse controls orbit, pan, and zoom the view.
5. Set the scene camera field of view and the ambient/key light values. The camera view
   is captured from the viewport when the scene is exported.
6. Choose an output folder. The editor writes `velvet/scene.js` plus one base64 JavaScript
   module per asset under `velvet/`, and GLB/GMD sidecars under `assets/`. Keep the whole
   `velvet/` directory from one export together; the scene now records each GLB checksum
   and rejects stale modules from a different export.

The editor opens its own `velvet/scene.js` from the native GMD sidecars. It also accepts
the previous `scene.json` format and JavaScript bundles that contain `scene.js` and
`asset-*.js` base64 modules. When a native sidecar is unavailable, embedded GLB modules
are restored temporarily and imported. If a GLB converts without renderable meshes, the
editor asks for the original FBX/GMD/GFS instead of silently opening an empty object.

When the object is named `VelvetRoom_Dungeon`, the editor omits the distant outer
cylinders and straight stair meshes from its working copy to keep framing focused on the
central room. The imported FBX on disk is never changed; reimport it to restore those parts.
Viewport dimensions are refreshed on resize and DPI changes, including when a scene is
loaded before the first model is attached.

## Interchange format

`velvet/scene.js` assigns a `gfd-velvet-scene` version 2 document to
`window.VELVET_SCENE`; each adjacent `asset-*.js` module assigns its base64 GLB to
`VELVET_DATA`. The scene stores relative GLB asset paths, object transforms, a perspective
camera (including the captured viewport aspect and dimensions), and ambient plus
directional light settings. Velvet Room GLBs preserve native texture resolution and use
lossless PNG encoding. Rotations are exported in radians, with `+Y` up. The editor still
opens v1 scenes. See
[`VELVET_ROOM_SCENE_FORMAT.md`](VELVET_ROOM_SCENE_FORMAT.md) and
[`scene.schema.json`](scene.schema.json).

Copy the whole exported folder into Persona Navigator's asset area; the JS scene and its
asset modules are ready to load without a JSON-to-JS conversion step. The GLB/GMD files
remain alongside them for editing and round-tripping in GFD Studio.

## Input format limits

This editor currently accepts FBX and formats already supported by Assimp, plus the
GFD model formats. `.js` support is for the GFD Studio `window.PERSONAS` base64 GLB wrapper
and GLB data URLs. **XPS is not supported by this repository's import modules**, so an
XPS file must first be converted to FBX or another supported format.

The light controls are serialized to the JS scene document for the app renderer. GFD Studio's
existing game-material preview does not yet simulate this exported light rig in real time.
