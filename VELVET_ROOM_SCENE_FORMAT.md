# Velvet Room scene format

Version 1 of the scene interchange format for GFD Studio and Persona Navigator.
The scene file is named `scene.json`; referenced GLB files are stored beside it
or under relative subdirectories. Paths use `/` and are relative to `scene.json`.

## Coordinate and transform rules

- Positions, camera coordinates, and light coordinates use Three.js coordinates: `+Y` is up.
- Distances use the GLB's authored units. The scene loader must not recenter or rescale
  individual assets after applying these transforms.
- Rotations are Euler angles in radians, in `XYZ` order. Quaternions are not part of v1.
- Scale is a three-number vector; `1,1,1` preserves the GLB scale.
- A scene instance refers to a GLB asset and may select one of its animation clips.
  Clip names must match `animations[].name` in the GLB.

## JSON shape

```json
{
  "format": "gfd-velvet-scene",
  "version": 1,
  "name": "Velvet Room",
  "units": "gfd",
  "assets": [
    { "id": "main-room", "uri": "assets/velvet_room.glb" }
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
    "far": 1000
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
  with a readable error.
- `assets[].id`, `objects[].id`, and `lights[].id` must be unique in their own arrays.
- Every `objects[].asset` must reference an `assets[].id`.
- An asset has exactly one source: a relative `.glb` `uri`, an embedded GLB `dataUrl`, or
  the built-in asset name `builtin: "velvet-room"`. Relative URIs resolve from the scene file;
  embedded data URLs make an exported app scene portable as one JSON file.
- `position`, `rotation`, and `scale` must each contain exactly three finite numbers.
- Camera `fov` is in degrees. `near` must be positive and less than `far`.
- Supported light types in v1 are `ambient`, `hemisphere`, `directional`, `point`, and `spot`.
- Light color is a CSS hex color. Intensity is a finite non-negative number. `position`
  and `target` are used by directional and spot lights; point and spot lights may include
  `distance` and `decay`.
- `animation` is either `null` or an object `{ "clip": "clip name", "loop": true }`.
  A missing animation means the asset loads in its default pose.

## Loader behavior

The app should parse and validate the JSON first, load each referenced GLB once, then
create scene instances from clones of the loaded scene graph. This matters for repeated
instances and skinned meshes: skinned instances need independent skeletons. Apply the
instance transform to the instance root, preserve GLB materials and animation clips, and
create one animation mixer per animated instance. The `velvet-room` built-in source refers
to the optimized room asset already packaged by Persona Navigator. The existing persona
viewer centers and normalizes its character for display; that behavior must be bypassed for
scene assets because it would overwrite authored scene coordinates.

The existing `manifest.json` remains the model/catalog manifest. `scene.json` is a separate
file describing an authored composition, so current persona catalog loading remains valid.
The in-app editor exports embedded GLBs and the built-in room reference so a scene can be
shared as a single `.scene.json` file without external asset paths.
