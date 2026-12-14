# Velvet Room scene format

Version 2 of the scene interchange format for GFD Studio and Persona Navigator.
The scene document is stored in `velvet/scene.js` as the value assigned to
`window.VELVET_SCENE`. Asset payloads are stored in adjacent `asset-*.js` modules as
base64 values in `VELVET_DATA`; GLB and GMD editing sidecars are stored under `assets/`.
The document itself follows the JSON shape below. Paths use `/` and are relative to the
scene module. GFD Studio also accepts legacy `scene.json` documents.

## Coordinate and transform rules

- Positions, camera coordinates, and light coordinates use Three.js coordinates: `+Y` is up.
- Distances use the GLB's authored units. The scene loader must not recenter or rescale
  individual assets after applying these transforms.
- Rotations are Euler angles in radians, in `XYZ` order. Quaternions are not part of v2.
- Scale is a three-number vector; `1,1,1` preserves the GLB scale.
- A scene instance refers to a GLB asset and may select one of its animation clips.
  Clip names must match `animations[].name` in the GLB.

## JSON shape

```json
{
  "format": "gfd-velvet-scene",
  "version": 2,
  "name": "Velvet Room",
  "units": "gfd",
  "assets": [
    { "id": "main-room", "uri": "../assets/velvet_room.glb", "nativeUri": "../assets/velvet_room.GMD", "sha256": "<64 hex characters>" }
  ],
  "objects": [
    {
      "id": "room",
      "name": "Room",
      "asset": "main-room",
      "position": [0, 0, 0],
      "rotation": [0, 0, 0],
      "scale": [1, 1, 1],
      "visible": true,
      "animation": null
    }
  ],
  "camera": {
    "type": "perspective",
    "position": [0, 2, 8],
    "target": [0, 1, 0],
    "fov": 45,
    "near": 0.1,
    "far": 1000,
    "aspect": 1.7777778,
    "viewport": { "width": 1920, "height": 1080 }
  },
  "lights": [
    { "id": "ambient", "type": "ambient", "color": "#dbe6ff", "intensity": 0.8 },
    {
      "id": "key", "type": "directional", "color": "#ffffff", "intensity": 1,
      "position": [4, 8, 5], "target": [0, 0, 0]
    }
  ],
  "background": "#101020"
}
```

## Validation rules

- `format` must equal `gfd-velvet-scene`; unsupported `version` values must be rejected
  with a readable error. GFD Studio reads both v1 and v2; v2 records the camera aspect
  and viewport dimensions captured during export.
- `assets[].id`, `objects[].id`, and `lights[].id` must be unique in their own arrays.
- Every `objects[].asset` must reference an `assets[].id`.
- An asset has exactly one primary source: a relative `.glb` `uri`, an embedded GLB `dataUrl`, or
  the built-in asset name `builtin: "velvet-room"`. Relative URIs resolve from the scene file;
  embedded data URLs make an exported app scene portable as one JSON file.
- `uri` and `nativeUri` resolve from the scene file. Exports place the GLB and native sidecar
  together in the sibling `assets/` folder, so the JS scene uses `../assets/...` paths.
- `sha256` is an optional SHA-256 digest of the GLB. GFD Studio checks it before import so
  a scene cannot silently pair with a stale JavaScript asset module.
- `nativeUri` is an optional relative `.GMD` or `.GFS` sidecar for GFD Studio. When present,
  the editor loads it first to preserve native mesh hierarchy and animations; other scene
  consumers may continue using the GLB `uri`.
- `position`, `rotation`, and `scale` must each contain exactly three finite numbers.
- Camera `fov` is in degrees. `near` must be positive and less than `far`. In v2,
  `aspect` is the exported viewport width divided by its height; `viewport` stores the
  original pixel dimensions (zero means the viewport was unavailable during export).
- Supported light types in v1 are `ambient`, `hemisphere`, `directional`, `point`, and `spot`.
- Light color is a CSS hex color. Intensity is a finite non-negative number. Optional
  `name` and `enabled` identify or disable a light. `position` and `target` are used by
  directional and spot lights; point and spot lights may include `distance` or `range`,
  and `decay`. Spotlights accept `angle` in radians or GFD Studio's `spotAngle` in degrees,
  plus `penumbra` from 0 to 1. GFD Studio also exports `dynamic`, `pulseSpeed`, and
  `pulseAmount` for animated lights.
- `animation` is either `null` or an object
  `{ "clip": "clip name", "loop": true, "speed": 1 }`. `speed` is optional and non-negative.
  A missing animation means the asset loads in its default pose.
- The optional `environment` object stores imported ENV values and preview fog settings.
  GFD Studio's custom perimeter fog adds `customCornerFogVolume` (0–1),
  `customCornerFogMotionEnabled`, and `customCornerFogMotionSpeed` (0–1) to control
  procedural 3D density and slow drift independently of the game's ENV fog.

## Loader behavior

The app should parse and validate the JSON first, load each referenced GLB once, then
create scene instances from clones of the loaded scene graph. This matters for repeated
instances and skinned meshes: skinned instances need independent skeletons. Apply the
instance transform to the instance root, preserve GLB materials and animation clips, and
create one animation mixer per animated instance. The `velvet-room` built-in source refers
to the optimized room asset already packaged by Persona Navigator. The existing persona
viewer centers and normalizes its character for display; that behavior must be bypassed for
scene assets because it would overwrite authored scene coordinates.

The existing `manifest.json` remains the model/catalog manifest. The Velvet Room scene
module describes an authored composition, so current persona catalog loading remains valid.
The editor exports each GLB as a base64 JavaScript asset module alongside `scene.js`; copy
the `velvet/` directory from the same export as a unit for the Navigator loader. Mixing
modules from earlier exports can put the wrong models in the scene; new checksums report
that mismatch instead of loading it silently.
