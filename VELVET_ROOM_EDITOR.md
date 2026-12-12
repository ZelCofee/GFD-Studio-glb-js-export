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
6. Choose an output folder. The editor writes `scene.json` and one GLB per scene object
   under `assets/`.

The editor can reopen its own `scene.json` and reload model and animation data from the
GLBs. Reopening an FBX in the editor still starts from the original source file, while a
reopened GLB is converted back through Assimp.

## Interchange format

`scene.json` uses the `gfd-velvet-scene` version 1 format. It stores relative GLB asset
paths, object transforms, a perspective camera, and ambient plus directional light
settings. Rotations are exported in radians, with `+Y` up. See
[`VELVET_ROOM_SCENE_FORMAT.md`](VELVET_ROOM_SCENE_FORMAT.md) and
[`scene.schema.json`](scene.schema.json).

Copy the whole exported folder into Persona Navigator's asset area to keep the relative
GLB paths valid. The app can then load the scene document and referenced assets.

## Input format limits

This editor currently accepts FBX and formats already supported by Assimp, plus the
GFD model formats. `.js` support is for the GFD Studio `window.PERSONAS` base64 GLB wrapper
and GLB data URLs. **XPS is not supported by this repository's import modules**, so an
XPS file must first be converted to FBX or another supported format.

The light controls are serialized to `scene.json` for the app renderer. GFD Studio's
existing game-material preview does not yet simulate this exported light rig in real time.
