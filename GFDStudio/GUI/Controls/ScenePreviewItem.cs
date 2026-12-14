using System.Numerics;
using GFDLibrary.Animations;
using GFDLibrary;
using System.Collections.Generic;

namespace GFDStudio.GUI.Controls
{
    public sealed class ScenePreviewItem
    {
        public string Name { get; set; }
        public ModelPack ModelPack { get; set; }
        public Vector3 Position { get; set; }
        public Vector3 Rotation { get; set; }
        public Vector3 Scale { get; set; } = Vector3.One;
        public bool Visible { get; set; } = true;
        public Animation Animation { get; set; }
    }

    public sealed class SceneLightSettings
    {
        public string Name { get; set; } = "Light";
        public string Type { get; set; } = "point";
        public bool Enabled { get; set; } = true;
        public bool Dynamic { get; set; }
        public Vector3 Color { get; set; } = Vector3.One;
        public float Intensity { get; set; } = 1f;
        public Vector3 Position { get; set; } = new Vector3(400, 800, 500);
        public Vector3 Target { get; set; }
        public float Range { get; set; } = 1000f;
        public float Decay { get; set; } = 2f;
        public float SpotAngle { get; set; } = 45f;
        public float Penumbra { get; set; } = 0.2f;
        public float PulseSpeed { get; set; } = 1f;
        public float PulseAmount { get; set; } = 0.25f;
        public override string ToString() => Name;
    }

    public sealed class SceneLightingSettings
    {
        public Vector3 AmbientColor { get; set; } = new Vector3(0.86f, 0.90f, 1f);
        public float AmbientIntensity { get; set; } = 0.8f;
        public string EnvironmentSource { get; set; }
        public bool EnvironmentHasCharacterLighting { get; set; }
        public Vector3 EnvironmentCharacterAmbient { get; set; }
        public Vector3 EnvironmentCharacterDiffuse { get; set; }
        public Vector3 EnvironmentCharacterLightDirection { get; set; }
        public bool EnvironmentFogEnabled { get; set; }
        public bool EnvironmentAmbientFogEnabled { get; set; }
        public float EnvironmentFogStart { get; set; }
        public float EnvironmentFogEnd { get; set; }
        public Vector4 EnvironmentFogColor { get; set; }
        public float EnvironmentFogOpacity { get; set; }
        public float EnvironmentFogStrength { get; set; } = 1f;
        public bool EnvironmentFloorFogEnabled { get; set; }
        public float EnvironmentFloorFogStart { get; set; }
        public float EnvironmentFloorFogEnd { get; set; }
        public Vector4 EnvironmentFloorFogColor { get; set; }
        public float EnvironmentFloorFogStrength { get; set; } = 1f;
        public bool EnvironmentBloomEnabled { get; set; }
        public float EnvironmentBloomAmount { get; set; }
        public Vector3 EnvironmentColorCorrection { get; set; }
        public Vector4 EnvironmentClearColor { get; set; }
        public bool ApplyEnvironmentClearColor { get; set; }
        public bool CustomCornerFogEnabled { get; set; }
        public Vector3 CustomCornerFogCenter { get; set; } = Vector3.Zero;
        public float CustomCornerFogRadius { get; set; } = 1300f;
        public float CustomCornerFogSpread { get; set; } = 500f;
        public float CustomCornerFogHeight { get; set; } = 280f;
        public float CustomCornerFogDensity { get; set; } = 2f;
        public Vector4 CustomCornerFogColor { get; set; } = new Vector4(0.04f, 0.55f, 0.95f, 0.72f);
        public float CustomCornerFogVolume { get; set; } = 0.7f;
        public bool CustomCornerFogMotionEnabled { get; set; } = true;
        public float CustomCornerFogMotionSpeed { get; set; } = 0.12f;
        public List<SceneLightSettings> Lights { get; } = new List<SceneLightSettings>();
    }
}
