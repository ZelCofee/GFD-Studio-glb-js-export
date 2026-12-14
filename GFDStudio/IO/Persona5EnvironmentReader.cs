using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Numerics;

namespace GFDStudio.IO
{
    /// <summary>Reads the big-endian Persona 5 ENV layout documented by p5_env.bt.</summary>
    public sealed class Persona5EnvironmentData
    {
        public uint Version { get; set; }
        public uint FileType { get; set; }
        public bool HasFieldModel { get; set; }
        public Vector4 FieldAmbient { get; set; }
        public Vector4 FieldDiffuse { get; set; }
        public Vector4 FieldSpecular { get; set; }
        public Vector4 FieldEmissive { get; set; }
        public Vector3 FieldLightDirection { get; set; }
        public bool HasCharacterModel { get; set; }
        public Vector4 CharacterAmbient { get; set; }
        public Vector4 CharacterDiffuse { get; set; }
        public Vector3 CharacterLightDirection { get; set; }
        public bool FogEnabled { get; set; }
        public bool AmbientFogEnabled { get; set; }
        public float FogStart { get; set; }
        public float FogEnd { get; set; }
        public Vector4 FogColor { get; set; }
        public bool FloorFogEnabled { get; set; }
        public float FloorFogStart { get; set; }
        public float FloorFogEnd { get; set; }
        public Vector4 FloorFogColor { get; set; }
        public bool HdrEnabled { get; set; }
        public bool BloomEnabled { get; set; }
        public bool GlareEnabled { get; set; }
        public float BloomAmount { get; set; }
        public float BloomDetail { get; set; }
        public float BloomWhiteLevel { get; set; }
        public float BloomDarkLevel { get; set; }
        public float GlareSensitivity { get; set; }
        public Vector3 ColorBoost { get; set; }
        public Vector3 ColorCorrection { get; set; }
        public Vector4 ShadowColor { get; set; }
        public Vector4 ClearColor { get; set; }
        public readonly List<string> Report = new List<string>();
    }

    public static class Persona5EnvironmentReader
    {
        public static Persona5EnvironmentData Read(string path)
        {
            var bytes = File.ReadAllBytes(path);
            if (bytes.Length < 32 || bytes.Length > 4 * 1024 * 1024) throw new InvalidDataException("ENV size is outside the supported range.");
            var r = new Reader(bytes);
            if (r.U32() != 0x47465330) throw new InvalidDataException("The file does not begin with the GFS0 signature.");
            var data = new Persona5EnvironmentData { Version = r.U32(), FileType = r.U32() };
            r.U32();
            // The bundled community template describes the post-0x01105090 layout
            // as a forward-compatible branch. Persona 5 Royal's ENV2010 sample
            // uses 0x01105150, which follows that branch.
            if (data.Version < 0x01104200 || data.Version > 0x01105150) throw new InvalidDataException($"Unsupported ENV version 0x{data.Version:X8}.");
            data.Report.Add($"Header: GFS0, version 0x{data.Version:X8}, file type {data.FileType}, {bytes.Length} bytes.");

            r.Bool();
            data.HasFieldModel = r.Bool();
            if (data.HasFieldModel)
            {
                data.FieldAmbient = r.V4("Field model ambient", data.Report);
                data.FieldDiffuse = r.V4("Field model diffuse", data.Report);
                data.FieldSpecular = r.V4("Field model specular", data.Report);
                data.FieldEmissive = r.V4("Field model emissive", data.Report);
                for (int i = 0; i < 4; i++) r.F32();
                data.FieldLightDirection = r.V3("Field model light direction", data.Report);
                r.Skip(47 * 4);
            }

            if (data.Version != 0x01104200)
            {
                r.Bool();
                data.HasCharacterModel = r.Bool();
                if (data.HasCharacterModel)
                {
                    data.CharacterAmbient = r.V4("Character model ambient", data.Report);
                    data.CharacterDiffuse = r.V4("Character model diffuse", data.Report);
                    r.Skip(8 * 4);
                    for (int i = 0; i < 4; i++) r.F32();
                    data.CharacterLightDirection = r.V3("Character model light direction", data.Report);
                    r.F32();
                    r.F32(); r.F32();
                }
            }
            else { r.Skip(12); }

            data.FogEnabled = r.Bool();
            data.AmbientFogEnabled = r.Bool();
            r.Bool(); r.Bool();
            data.FogStart = r.F32(); data.FogEnd = r.F32();
            data.FogColor = new Vector4(r.F32(), r.F32(), r.F32(), r.F32());
            data.FloorFogEnabled = r.Bool();
            data.FloorFogStart = r.F32(); data.FloorFogEnd = r.F32();
            data.FloorFogColor = new Vector4(r.F32(), r.F32(), r.F32(), r.F32());
            data.Report.Add($"Fog: enabled={data.FogEnabled}, range={data.FogStart:G6}..{data.FogEnd:G6}, RGBA={data.FogColor}.");
            data.Report.Add($"Floor fog: enabled={data.FloorFogEnabled}, range={data.FloorFogStart:G6}..{data.FloorFogEnd:G6}, RGBA={data.FloorFogColor}.");

            data.HdrEnabled = r.Bool(); data.BloomEnabled = r.Bool(); data.GlareEnabled = r.Bool();
            if (data.Version >= 0x01105090)
            {
                if (data.Version == 0x01105090) { r.Bool(); r.U32(); r.U16(); }
                else { r.Bool(); r.Bool(); r.Bool(); r.Bool(); r.U32(); }
                data.BloomAmount = r.F32(); data.BloomDetail = r.F32(); data.BloomWhiteLevel = r.F32(); data.BloomDarkLevel = r.F32(); data.GlareSensitivity = r.F32();
                if (data.Version == 0x01105090)
                {
                    r.Skip(20 * 4 + 4 + 3 * 4 + 4);
                }
                else
                {
                    r.Skip(5 * 4 + 4 + 2 * 4 + 2 * 4 + 2 * 4);
                    data.ColorBoost = new Vector3(r.F32(), r.F32(), r.F32());
                    r.Skip(7 * 4 + 3 * 4 + 4);
                }
            }
            else
            {
                r.Bool();
                r.Skip(data.Version > 0x01104250 ? 13 * 4 + 4 : 5 * 4);
            }
            data.Report.Add($"HDR={data.HdrEnabled}, bloom={data.BloomEnabled} (amount {data.BloomAmount:G6}), glare={data.GlareEnabled}.");

            if (data.Version >= 0x01105090)
            {
                r.Bool(); r.U32(); r.Skip(3 * 4); r.Bool(); r.Skip(5 * 4); r.U32(); r.Bool(); r.Skip(6 * 4); r.Bool();
            }
            else
            {
                r.Bool(); r.F32();
                if (data.Version != 0x01104910 && data.Version != 0x01104600 && data.Version != 0x01104250) r.F32();
                else r.Skip(4);
                r.F32();
                if (data.Version > 0x01105040) { r.Bool(); r.Skip(3 * 4); }
                r.Skip(2 * 4);
                if (data.Version > 0x01105000) r.U32();
                r.Bool(); r.Skip(6 * 4); bool disableUnknown = r.Bool();
                if (!disableUnknown && data.Version != 0x01105040) r.Skip(6 * 4 + 1);
            }

            r.Skip(2 * 4);
            r.F32(); r.F32(); r.U32(); r.F32(); r.F32(); r.Skip(4);
            if (data.Version >= 0x01105090) data.ShadowColor = new Vector4(r.F32(), r.F32(), r.F32(), r.F32());
            r.Bool();
            data.ColorCorrection = new Vector3(r.F32(), r.F32(), r.F32());
            r.Skip(2 * 4);

            r.Skip(1 + 4 + 1 + 7 * 4);
            data.ClearColor = new Vector4(r.Byte() / 255f, r.Byte() / 255f, r.Byte() / 255f, r.Byte() / 255f);
            if (data.Version > 0x01104600) r.U32();
            if (r.Position > bytes.Length) throw new InvalidDataException("The ENV sections exceed the file length; the version layout may differ from this template revision.");
            data.Report.Add($"Parsed through offset 0x{r.Position:X}; file length 0x{bytes.Length:X}.");
            return data;
        }

        private sealed class Reader
        {
            private readonly byte[] mBytes;
            public int Position { get; private set; }
            public Reader(byte[] bytes) => mBytes = bytes;
            public byte Byte() { Need(1); return mBytes[Position++]; }
            public bool Bool() => Byte() != 0;
            public ushort U16() { Need(2); ushort v = (ushort)((mBytes[Position] << 8) | mBytes[Position + 1]); Position += 2; return v; }
            public uint U32() { Need(4); uint v = ((uint)mBytes[Position] << 24) | ((uint)mBytes[Position + 1] << 16) | ((uint)mBytes[Position + 2] << 8) | mBytes[Position + 3]; Position += 4; return v; }
            public float F32() { float v = BitConverter.Int32BitsToSingle(unchecked((int)U32())); if (!float.IsFinite(v)) throw new InvalidDataException($"Non-finite float at offset 0x{Position - 4:X}."); return v; }
            public Vector3 V3(string name, List<string> report) { int offset = Position; var v = new Vector3(F32(), F32(), F32()); report.Add($"{name} @0x{offset:X}: {v}."); return v; }
            public Vector4 V4(string name, List<string> report) { int offset = Position; var v = new Vector4(F32(), F32(), F32(), F32()); report.Add($"{name} @0x{offset:X}: {v}."); return v; }
            public void Skip(int count) { Need(count); Position += count; }
            private void Need(int count) { if (count < 0 || Position > mBytes.Length - count) throw new EndOfStreamException($"Unexpected end of ENV at offset 0x{Position:X}."); }
        }
    }
}
