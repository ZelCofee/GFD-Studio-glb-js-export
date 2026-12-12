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
        public List<SceneLightSettings> Lights { get; } = new List<SceneLightSettings>();
    }
}
