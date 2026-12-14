using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Reflection;
using System.Numerics;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using GFDLibrary;
using GFDLibrary.Animations;
using GFDLibrary.Conversion;
using GFDLibrary.Conversion.AssimpNet;
using GFDLibrary.Common;
using GFDLibrary.Models;
using GFDStudio.FormatModules;
using GFDStudio.IO;

namespace GFDStudio.GUI.Controls
{
    /// <summary>Small scene composer for preparing Velvet Room scenes for Persona Navigator.</summary>
    public sealed class VelvetRoomEditorControl : UserControl
    {
        private sealed class CameraPreset
        {
            public string Name { get; set; }
            public Vector3 Position { get; set; }
            public Vector3 Target { get; set; }
            public float FieldOfView { get; set; }
            public override string ToString() => Name;
        }

        private sealed class Entry
        {
            public string Name;
            public ModelPack Pack;
            public string SourcePath;
            public Vector3 Position;
            public Vector3 RotationDegrees;
            public Vector3 Scale = Vector3.One;
            public bool Visible = true;
            public string AnimationName;
            public List<GlbAnimationSource> Animations = new List<GlbAnimationSource>();
            public override string ToString() => Name;
        }

        private readonly List<Entry> mEntries = new List<Entry>();
        private readonly ListBox mObjects = new ListBox();
        private readonly TextBox mSceneName = new TextBox();
        private readonly ComboBox mAnimations = new ComboBox();
        private readonly ComboBox mExpressions = new ComboBox();
        private readonly NumericUpDown[,] mTransform = new NumericUpDown[3, 3];
        private readonly NumericUpDown mCameraFov = new NumericUpDown();
        private readonly NumericUpDown mAmbient = new NumericUpDown();
        private readonly NumericUpDown mKey = new NumericUpDown();
        private readonly NumericUpDown[] mKeyPosition = new NumericUpDown[3];
        private readonly NumericUpDown[] mCameraPosition = new NumericUpDown[3];
        private readonly NumericUpDown[] mCameraTarget = new NumericUpDown[3];
        private readonly NumericUpDown mCameraSpeed = new NumericUpDown();
        private readonly NumericUpDown mCameraSensitivity = new NumericUpDown();
        private readonly CheckBox mCameraInvertY = new CheckBox();
        private readonly ComboBox mCameraWheelMode = new ComboBox();
        private readonly NumericUpDown mAnimationSpeed = new NumericUpDown();
        private readonly NumericUpDown mAnimationTime = new NumericUpDown();
        private readonly CheckBox mAnimationLoop = new CheckBox();
        private readonly SceneLightingSettings mLighting = new SceneLightingSettings();
        private readonly ListBox mLightList = new ListBox();
        private readonly NumericUpDown mAmbientIntensity = new NumericUpDown();
        private readonly Button mAmbientColor = new Button();
        private readonly ListBox mEnvColorCandidates = new ListBox();
        private readonly TextBox mEnvImportSummary = new TextBox();
        private readonly Label mEnvFogStatus = new Label();
        private readonly CheckBox mEnvDistanceFogEnabled = new CheckBox();
        private readonly CheckBox mEnvFloorFogEnabled = new CheckBox();
        private readonly NumericUpDown mEnvDistanceFogStrength = new NumericUpDown();
        private readonly NumericUpDown mEnvFloorFogStrength = new NumericUpDown();
        private readonly CheckBox mPerimeterFogEnabled = new CheckBox();
        private readonly Button mPerimeterFogColor = new Button();
        private readonly NumericUpDown[] mPerimeterFogCenter = new NumericUpDown[3];
        private readonly NumericUpDown mPerimeterFogRadius = new NumericUpDown();
        private readonly NumericUpDown mPerimeterFogSpread = new NumericUpDown();
        private readonly NumericUpDown mPerimeterFogHeight = new NumericUpDown();
        private readonly NumericUpDown mPerimeterFogDensity = new NumericUpDown();
        private readonly NumericUpDown mPerimeterFogVolume = new NumericUpDown();
        private readonly CheckBox mPerimeterFogMotion = new CheckBox();
        private readonly NumericUpDown mPerimeterFogMotionSpeed = new NumericUpDown();
        private readonly NumericUpDown mPerimeterFogOpacity = new NumericUpDown();
        private readonly List<(string Offset, Vector3 Color)> mEnvImportedColors = new List<(string, Vector3)>();
        private readonly NumericUpDown[] mLightPosition = new NumericUpDown[3];
        private readonly NumericUpDown[] mLightTarget = new NumericUpDown[3];
        private readonly NumericUpDown mLightIntensity = new NumericUpDown();
        private readonly NumericUpDown mLightRange = new NumericUpDown();
        private readonly NumericUpDown mLightDecay = new NumericUpDown();
        private readonly NumericUpDown mLightPulseSpeed = new NumericUpDown();
        private readonly NumericUpDown mLightPulseAmount = new NumericUpDown();
        private readonly Button mLightColor = new Button();
        private readonly CheckBox mLightEnabled = new CheckBox();
        private readonly CheckBox mLightDynamic = new CheckBox();
        private readonly ComboBox mLightType = new ComboBox();
        private readonly TextBox mLightName = new TextBox();
        private readonly CheckBox mVisible = new CheckBox();
        private readonly ComboBox mCameraPresets = new ComboBox();
        private readonly TextBox mCameraPresetName = new TextBox();
        private readonly List<CameraPreset> mSavedCameraPresets = new List<CameraPreset>();
        private bool mUpdating;

        public event EventHandler PreviewChanged;

        public VelvetRoomEditorControl()
        {
            Dock = DockStyle.Fill;
            BackColor = Color.FromArgb(30, 30, 30);
            ForeColor = Color.Gainsboro;
            BuildUi();
            ModelViewControl.Instance.AnimationTimeChanged += (_, time) =>
            {
                if (IsDisposed || !mAnimationTime.IsHandleCreated) return;
                if (InvokeRequired) { BeginInvoke(new Action(() => SetAnimationTime(time))); return; }
                SetAnimationTime(time);
            };
            ModelViewControl.Instance.SceneCameraChanged += (_, _) => SyncCameraControls();
            ModelViewControl.Instance.SceneObjectMoved += OnSceneObjectMoved;
        }

        private void BuildUi()
        {
            var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, Padding = new Padding(5) };
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 100));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            Controls.Add(root);

            mSceneName.Text = "Velvet Room";
            mSceneName.Dock = DockStyle.Fill;
            root.Controls.Add(mSceneName, 0, 0);

            var actions = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = true, FlowDirection = FlowDirection.LeftToRight };
            actions.Controls.Add(Button("New", (_, _) => NewScene()));
            actions.Controls.Add(Button("Open", (_, _) => OpenScene()));
            actions.Controls.Add(Button("Add Model", (_, _) => AddModel()));
            actions.Controls.Add(Button("Add Animation", (_, _) => AddAnimationPack()));
            actions.Controls.Add(Button("Remove", (_, _) => RemoveSelected()));
            actions.Controls.Add(Button("Export", (_, _) => ExportScene()));
            root.Controls.Add(actions, 0, 1);

            mObjects.Dock = DockStyle.Fill;
            mObjects.IntegralHeight = false;
            mObjects.SelectedIndexChanged += (_, _) => SelectEntry();
            root.Controls.Add(mObjects, 0, 2);

            var tabs = new TabControl { Dock = DockStyle.Fill };
            root.Controls.Add(tabs, 0, 3);
            var cameraTab = new TabPage("Câmera"); var poseTab = new TabPage("Pose"); var animationTab = new TabPage("Animação"); var lightingTab = new TabPage("Iluminação");
            tabs.TabPages.AddRange(new[] { cameraTab, poseTab, animationTab, lightingTab });
            var objectList = new Panel { Dock = DockStyle.Fill };
            root.Controls.Add(objectList, 0, 2);
            objectList.Controls.Add(mObjects);
            mObjects.Dock = DockStyle.Fill;

            var transformPanel = new TableLayoutPanel { Dock = DockStyle.Top, Height = 135, ColumnCount = 4, RowCount = 4, Padding = new Padding(4) };
            transformPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 48));
            for (int i = 0; i < 3; i++) transformPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33f));
            transformPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 23));
            transformPanel.Controls.Add(new Label { Text = "Move", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft }, 0, 1);
            transformPanel.Controls.Add(new Label { Text = "Rotate deg", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft }, 0, 2);
            transformPanel.Controls.Add(new Label { Text = "Scale", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft }, 0, 3);
            for (int c = 0; c < 3; c++) transformPanel.Controls.Add(new Label { Text = new[] { "X", "Y", "Z" }[c], Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter }, c + 1, 0);
            for (int r = 0; r < 3; r++)
            for (int c = 0; c < 3; c++)
            {
                var input = new NumericUpDown { Dock = DockStyle.Fill, DecimalPlaces = r == 2 ? 3 : 2, Minimum = -1000000, Maximum = 1000000, Increment = r == 2 ? 0.1m : (r == 0 ? 10m : 5m) };
                mTransform[r, c] = input;
                input.ValueChanged += (_, _) => ApplyTransform();
                transformPanel.Controls.Add(input, c + 1, r + 1);
            }
            mVisible.Text = "Visible"; mVisible.Checked = true; mVisible.Dock = DockStyle.Top;
            mVisible.CheckedChanged += (_, _) => { if (!mUpdating && mObjects.SelectedItem is Entry item) { item.Visible = mVisible.Checked; RefreshPreview(); } };
            poseTab.Controls.Add(mVisible); poseTab.Controls.Add(transformPanel);

            var animationPage = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true, Padding = new Padding(8) };
            animationTab.Controls.Add(animationPage);
            animationPage.Controls.Add(new Label { Text = "Clipe do modelo selecionado", AutoSize = true });
            mAnimations.Dock = DockStyle.Fill; mAnimations.DropDownStyle = ComboBoxStyle.DropDownList;
            mAnimations.SelectedIndexChanged += (_, _) => ApplyAnimation();
            mAnimations.Width = 280; animationPage.Controls.Add(mAnimations);
            animationPage.Controls.Add(new Label { Text = "Expressão facial (clipes Morph)", AutoSize = true, Padding = new Padding(0, 8, 0, 0) });
            mExpressions.Width = 280; mExpressions.DropDownStyle = ComboBoxStyle.DropDownList;
            mExpressions.SelectedIndexChanged += (_, _) => ApplyExpression(); animationPage.Controls.Add(mExpressions);
            var animOptions = new FlowLayoutPanel { AutoSize = true, WrapContents = false };
            mAnimationLoop.Text = "Repetir"; mAnimationLoop.Checked = true; mAnimationLoop.AutoSize = true; mAnimationLoop.CheckedChanged += (_, _) => ModelViewControl.Instance.SetSceneAnimationLoop(mAnimationLoop.Checked);
            ConfigureNumber(mAnimationSpeed, 1, 0.05m, 8, 0.05m); mAnimationSpeed.Width = 80; mAnimationSpeed.ValueChanged += (_, _) => ModelViewControl.Instance.SetSceneAnimationSpeed((float)mAnimationSpeed.Value);
            ConfigureNumber(mAnimationTime, 0, 0, 1000000, 0.05m); mAnimationTime.Width = 100; mAnimationTime.ValueChanged += (_, _) => { if (!mUpdating) ModelViewControl.Instance.AnimationTime = (double)mAnimationTime.Value; };
            animOptions.Controls.Add(mAnimationLoop); animOptions.Controls.Add(new Label { Text = "Velocidade", AutoSize = true, Padding = new Padding(5, 6, 0, 0) }); animOptions.Controls.Add(mAnimationSpeed); animOptions.Controls.Add(new Label { Text = "Tempo", AutoSize = true, Padding = new Padding(5, 6, 0, 0) }); animOptions.Controls.Add(mAnimationTime); animationPage.Controls.Add(animOptions);
            var transport = new FlowLayoutPanel { AutoSize = true, WrapContents = false };
            transport.Controls.Add(Button("Reproduzir", (_, _) => ModelViewControl.Instance.AnimationPlayback = AnimationPlaybackState.Playing));
            transport.Controls.Add(Button("Pausar", (_, _) => ModelViewControl.Instance.AnimationPlayback = AnimationPlaybackState.Paused));
            transport.Controls.Add(Button("Parar", (_, _) => ModelViewControl.Instance.AnimationPlayback = AnimationPlaybackState.Stopped)); animationPage.Controls.Add(transport);
            animationPage.Controls.Add(new Label { Text = "Clipes Morph são preservados na exportação. A prévia atual ainda não deforma os vértices da face.", AutoSize = true });

            var cameraPanel = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 4, Padding = new Padding(8) };
            cameraTab.Controls.Add(cameraPanel);
            cameraPanel.Controls.Add(new Label { Text = "Posição da câmera", AutoSize = true }, 0, 0); cameraPanel.Controls.Add(new Label { Text = "Alvo", AutoSize = true }, 0, 1);
            for (int i = 0; i < 3; i++)
            {
                mCameraPosition[i] = MakeNumber(0, -1000000, 1000000, 1); mCameraTarget[i] = MakeNumber(0, -1000000, 1000000, 1);
                mCameraPosition[i].ValueChanged += (_, _) => ApplyCamera(); mCameraTarget[i].ValueChanged += (_, _) => ApplyCamera();
                cameraPanel.Controls.Add(mCameraPosition[i], i + 1, 0); cameraPanel.Controls.Add(mCameraTarget[i], i + 1, 1);
            }
            cameraPanel.Controls.Add(new Label { Text = "Campo de visão", AutoSize = true }, 0, 2); ConfigureNumber(mCameraFov, 45, 5, 120, 1); mCameraFov.ValueChanged += (_, _) => ApplyCamera(); cameraPanel.Controls.Add(mCameraFov, 1, 2);
            cameraPanel.Controls.Add(new Label { Text = "Velocidade teclado", AutoSize = true }, 0, 3); ConfigureNumber(mCameraSpeed, 4, 0.1m, 100, 0.5m); mCameraSpeed.ValueChanged += (_, _) => ModelViewControl.Instance.SetSceneCameraMoveSpeed((float)mCameraSpeed.Value); cameraPanel.Controls.Add(mCameraSpeed, 1, 3);
            cameraPanel.Controls.Add(new Label { Text = "Sensibilidade do mouse", AutoSize = true }, 0, 4); ConfigureNumber(mCameraSensitivity, 1, 0.1m, 5, 0.1m); mCameraSensitivity.ValueChanged += (_, _) => ModelViewControl.Instance.SetSceneCameraSensitivity((float)mCameraSensitivity.Value); cameraPanel.Controls.Add(mCameraSensitivity, 1, 4);
            mCameraInvertY.Text = "Inverter eixo Y"; mCameraInvertY.AutoSize = true; mCameraInvertY.CheckedChanged += (_, _) => ModelViewControl.Instance.SetSceneCameraInvertY(mCameraInvertY.Checked); cameraPanel.Controls.Add(mCameraInvertY, 2, 4);
            cameraPanel.Controls.Add(new Label { Text = "Roda do mouse", AutoSize = true }, 0, 5);
            mCameraWheelMode.DropDownStyle = ComboBoxStyle.DropDownList; mCameraWheelMode.Items.AddRange(new object[] { "Distância", "Campo de visão" }); mCameraWheelMode.SelectedIndex = 0; mCameraWheelMode.SelectedIndexChanged += (_, _) => ModelViewControl.Instance.SetSceneCameraWheelFov(mCameraWheelMode.SelectedIndex == 1); cameraPanel.Controls.Add(mCameraWheelMode, 1, 5);
            cameraPanel.Controls.Add(Button("Enquadrar cena (Space)", (_, _) => ModelViewControl.Instance.FrameScene()), 0, 6);
            cameraPanel.Controls.Add(Button("Enquadrar objeto (F)", (_, _) => FrameSelectedObject()), 1, 6);
            cameraPanel.Controls.Add(new Label { Text = "Predefinições reutilizáveis", AutoSize = true }, 0, 7);
            mCameraPresets.DropDownStyle = ComboBoxStyle.DropDownList; mCameraPresets.Width = 170; cameraPanel.Controls.Add(mCameraPresets, 1, 7);
            mCameraPresetName.Width = 130; mCameraPresetName.PlaceholderText = "Nome do ângulo"; cameraPanel.Controls.Add(mCameraPresetName, 2, 7);
            cameraPanel.Controls.Add(Button("Salvar ângulo", (_, _) => SaveCameraPreset()), 3, 7);
            cameraPanel.Controls.Add(Button("Carregar", (_, _) => LoadCameraPreset()), 1, 8);
            cameraPanel.Controls.Add(Button("Excluir", (_, _) => DeleteCameraPreset()), 2, 8);
            cameraPanel.Controls.Add(new Label { Text = "Câmera: WASD/setas, Q/E sobe e desce • objeto: G ativa mover, arraste com botão esquerdo, X/Y/Z restringe eixo, setas movem 25 unidades, Shift ×5, Enter/Esc conclui", AutoSize = true }, 0, 9); cameraPanel.SetColumnSpan(cameraPanel.GetControlFromPosition(0, 9), 4);
            LoadCameraPresets();
            BuildLightingTab(lightingTab);
        }

        private static Button Button(string text, EventHandler click)
        {
            var button = new Button { Text = text, AutoSize = true, Height = 26, Margin = new Padding(2), FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(55, 50, 67), ForeColor = Color.White };
            button.Click += click;
            return button;
        }

        private static void ConfigureNumber(NumericUpDown input, decimal value, decimal min, decimal max, decimal increment)
        {
            input.Dock = DockStyle.Fill; input.Minimum = min; input.Maximum = max; input.Value = value; input.Increment = increment; input.DecimalPlaces = 2;
        }

        private static NumericUpDown MakeNumber(decimal value, decimal min, decimal max, decimal increment)
        {
            var input = new NumericUpDown { Width = 82, Minimum = min, Maximum = max, Value = value, Increment = increment, DecimalPlaces = 2 };
            return input;
        }

        private void ApplyCamera()
        {
            if (mUpdating || mCameraPosition[0] == null) return;
            var position = ReadVector(mCameraPosition); var target = ReadVector(mCameraTarget);
            ModelViewControl.Instance.SetSceneCamera(new OpenTK.Vector3(position.X, position.Y, position.Z), new OpenTK.Vector3(target.X, target.Y, target.Z), (float)mCameraFov.Value);
        }

        private void FrameSelectedObject()
        {
            if (mObjects.SelectedItem is not Entry entry || !ModelViewControl.Instance.FrameSceneObject(entry.Name))
                MessageBox.Show(this, "Selecione um objeto carregado na cena para enquadrá-lo.", "Câmera", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private static string CameraPresetPath => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GFDStudio", "VelvetRoomCameraPresets.json");

        private void LoadCameraPresets()
        {
            try
            {
                mSavedCameraPresets.Clear();
                if (File.Exists(CameraPresetPath))
                {
                    using var document = JsonDocument.Parse(File.ReadAllText(CameraPresetPath));
                    foreach (var item in document.RootElement.EnumerateArray())
                        mSavedCameraPresets.Add(new CameraPreset
                        {
                            Name = item.GetProperty("name").GetString(),
                            Position = ReadVector3(item.GetProperty("position")),
                            Target = ReadVector3(item.GetProperty("target")),
                            FieldOfView = item.GetProperty("fieldOfView").GetSingle()
                        });
                }
                mCameraPresets.Items.Clear(); foreach (var preset in mSavedCameraPresets) mCameraPresets.Items.Add(preset);
            }
            catch (Exception ex) { MessageBox.Show(this, "Não foi possível carregar as predefinições de câmera: " + ex.Message, "Velvet Room"); }
        }

        private void SaveCameraPresets()
        {
            var data = mSavedCameraPresets.Select(p => new { name = p.Name,
                position = new[] { p.Position.X, p.Position.Y, p.Position.Z },
                target = new[] { p.Target.X, p.Target.Y, p.Target.Z }, fieldOfView = p.FieldOfView });
            Directory.CreateDirectory(Path.GetDirectoryName(CameraPresetPath));
            File.WriteAllText(CameraPresetPath, JsonSerializer.Serialize(data, new JsonSerializerOptions { WriteIndented = true }));
        }

        private void SaveCameraPreset()
        {
            string name = mCameraPresetName.Text.Trim();
            if (name.Length == 0) { MessageBox.Show(this, "Digite um nome para este ângulo.", "Câmera"); return; }
            var camera = ModelViewControl.Instance.GetSceneCamera();
            var preset = mSavedCameraPresets.FirstOrDefault(p => string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase));
            if (preset == null) { preset = new CameraPreset { Name = name }; mSavedCameraPresets.Add(preset); }
            preset.Position = camera.Position; preset.Target = camera.Target; preset.FieldOfView = camera.FieldOfView;
            mCameraPresets.Items.Clear(); foreach (var item in mSavedCameraPresets) mCameraPresets.Items.Add(item);
            mCameraPresets.SelectedItem = preset;
            try { SaveCameraPresets(); }
            catch (Exception ex) { MessageBox.Show(this, "Não foi possível salvar as predefinições: " + ex.Message, "Câmera"); }
        }

        private void LoadCameraPreset()
        {
            if (mCameraPresets.SelectedItem is not CameraPreset preset) return;
            mCameraFov.Value = ClampToControl(mCameraFov, (decimal)preset.FieldOfView);
            ModelViewControl.Instance.SetSceneCamera(new OpenTK.Vector3(preset.Position.X, preset.Position.Y, preset.Position.Z),
                new OpenTK.Vector3(preset.Target.X, preset.Target.Y, preset.Target.Z), preset.FieldOfView);
        }

        private void DeleteCameraPreset()
        {
            if (mCameraPresets.SelectedItem is not CameraPreset preset) return;
            mSavedCameraPresets.Remove(preset); mCameraPresets.Items.Remove(preset);
            try { SaveCameraPresets(); }
            catch (Exception ex) { MessageBox.Show(this, "Não foi possível atualizar as predefinições: " + ex.Message, "Câmera"); }
        }

        private Vector3 ReadVector(NumericUpDown[] inputs) => new Vector3((float)inputs[0].Value, (float)inputs[1].Value, (float)inputs[2].Value);

        private void BuildLightingTab(TabPage page)
        {
            var outer = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Padding = new Padding(6) };
            outer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 35)); outer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 65)); page.Controls.Add(outer);
            var left = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true };
            var right = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true };
            outer.Controls.Add(left, 0, 0); outer.Controls.Add(right, 1, 0);
            left.Controls.Add(new Label { Text = "Ambiente", AutoSize = true });
            ConfigureNumber(mAmbientIntensity, 0.8m, 0, 10, 0.1m); mAmbientIntensity.Width = 120;
            mAmbientColor.Text = "Cor ambiente"; mAmbientColor.BackColor = Color.FromArgb(219, 230, 255); mAmbientColor.Click += (_, _) => PickColor(mAmbientColor, color => { mLighting.AmbientColor = ToVector(color); ApplyLighting(); });
            mAmbientIntensity.ValueChanged += (_, _) => { if (!mUpdating) { mLighting.AmbientIntensity = (float)mAmbientIntensity.Value; ApplyLighting(); } };
            left.Controls.Add(mAmbientColor); left.Controls.Add(mAmbientIntensity);
            left.Controls.Add(Button("Importar ENV original (.env)", (_, _) => ImportEnvironmentBinary()));
            left.Controls.Add(Button("Importar leitura ENV (.json)", (_, _) => ImportEnvironmentJson()));
            left.Controls.Add(new Label { Text = "Névoas do ENV", AutoSize = true });
            mEnvDistanceFogEnabled.Text = "Névoa por distância"; mEnvDistanceFogEnabled.AutoSize = true;
            mEnvDistanceFogEnabled.CheckedChanged += (_, _) => { mLighting.EnvironmentFogEnabled = mEnvDistanceFogEnabled.Checked; RefreshEnvironmentFogStatus(); ApplyLighting(); };
            left.Controls.Add(mEnvDistanceFogEnabled);
            ConfigureNumber(mEnvDistanceFogStrength, 1, 0, 4, 0.1m); mEnvDistanceFogStrength.Width = 100;
            mEnvDistanceFogStrength.ValueChanged += (_, _) => { mLighting.EnvironmentFogStrength = (float)mEnvDistanceFogStrength.Value; RefreshEnvironmentFogStatus(); ApplyLighting(); };
            left.Controls.Add(new Label { Text = "Força da névoa distante", AutoSize = true }); left.Controls.Add(mEnvDistanceFogStrength);
            mEnvFloorFogEnabled.Text = "Névoa de piso"; mEnvFloorFogEnabled.AutoSize = true;
            mEnvFloorFogEnabled.CheckedChanged += (_, _) => { mLighting.EnvironmentFloorFogEnabled = mEnvFloorFogEnabled.Checked; RefreshEnvironmentFogStatus(); ApplyLighting(); };
            left.Controls.Add(mEnvFloorFogEnabled);
            ConfigureNumber(mEnvFloorFogStrength, 1, 0, 4, 0.1m); mEnvFloorFogStrength.Width = 100;
            mEnvFloorFogStrength.ValueChanged += (_, _) => { mLighting.EnvironmentFloorFogStrength = (float)mEnvFloorFogStrength.Value; RefreshEnvironmentFogStatus(); ApplyLighting(); };
            left.Controls.Add(new Label { Text = "Força da névoa de piso", AutoSize = true }); left.Controls.Add(mEnvFloorFogStrength);
            mEnvFogStatus.AutoSize = true; mEnvFogStatus.MaximumSize = new Size(240, 0); left.Controls.Add(mEnvFogStatus);
            RefreshEnvironmentFogStatus();
            left.Controls.Add(new Label { Text = "Névoa azul artística (perímetro)", AutoSize = true });
            mPerimeterFogEnabled.Text = "Ativar névoa própria"; mPerimeterFogEnabled.AutoSize = true;
            mPerimeterFogEnabled.CheckedChanged += (_, _) => { mLighting.CustomCornerFogEnabled = mPerimeterFogEnabled.Checked; ApplyLighting(); };
            left.Controls.Add(mPerimeterFogEnabled);
            mPerimeterFogColor.Text = "Cor da névoa"; mPerimeterFogColor.BackColor = Color.FromArgb(10, 110, 210);
            mPerimeterFogColor.Click += (_, _) => PickColor(mPerimeterFogColor, color => { mLighting.CustomCornerFogColor = new Vector4(color.R / 255f, color.G / 255f, color.B / 255f, mLighting.CustomCornerFogColor.W); ApplyLighting(); });
            left.Controls.Add(mPerimeterFogColor);
            ConfigureNumber(mPerimeterFogOpacity, 0.72m, 0, 1, 0.05m); mPerimeterFogOpacity.Width = 100;
            mPerimeterFogOpacity.ValueChanged += (_, _) => { mLighting.CustomCornerFogColor = new Vector4(mLighting.CustomCornerFogColor.X, mLighting.CustomCornerFogColor.Y, mLighting.CustomCornerFogColor.Z, (float)mPerimeterFogOpacity.Value); ApplyLighting(); };
            left.Controls.Add(new Label { Text = "Opacidade", AutoSize = true }); left.Controls.Add(mPerimeterFogOpacity);
            for (int i = 0; i < 3; i++)
            {
                mPerimeterFogCenter[i] = MakeNumber(0, -100000, 100000, 50); mPerimeterFogCenter[i].Width = 90;
                mPerimeterFogCenter[i].ValueChanged += (_, _) => { mLighting.CustomCornerFogCenter = ReadVector(mPerimeterFogCenter); ApplyLighting(); };
            }
            left.Controls.Add(new Label { Text = "Centro XYZ", AutoSize = true });
            var fogCenterRow = new FlowLayoutPanel { AutoSize = true, WrapContents = false };
            foreach (var input in mPerimeterFogCenter) fogCenterRow.Controls.Add(input);
            left.Controls.Add(fogCenterRow);
            ConfigureNumber(mPerimeterFogRadius, 1300, 0, 100000, 50); mPerimeterFogRadius.Width = 100;
            mPerimeterFogRadius.ValueChanged += (_, _) => { mLighting.CustomCornerFogRadius = (float)mPerimeterFogRadius.Value; ApplyLighting(); };
            ConfigureNumber(mPerimeterFogSpread, 500, 10, 100000, 25); mPerimeterFogSpread.Width = 100;
            mPerimeterFogSpread.ValueChanged += (_, _) => { mLighting.CustomCornerFogSpread = (float)mPerimeterFogSpread.Value; ApplyLighting(); };
            ConfigureNumber(mPerimeterFogHeight, 280, 10, 100000, 25); mPerimeterFogHeight.Width = 100;
            mPerimeterFogHeight.ValueChanged += (_, _) => { mLighting.CustomCornerFogHeight = (float)mPerimeterFogHeight.Value; ApplyLighting(); };
            ConfigureNumber(mPerimeterFogDensity, 2, 0, 10, 0.1m); mPerimeterFogDensity.Width = 100;
            mPerimeterFogDensity.ValueChanged += (_, _) => { mLighting.CustomCornerFogDensity = (float)mPerimeterFogDensity.Value; ApplyLighting(); };
            ConfigureNumber(mPerimeterFogVolume, 0.7m, 0, 1, 0.05m); mPerimeterFogVolume.Width = 100;
            mPerimeterFogVolume.ValueChanged += (_, _) => { mLighting.CustomCornerFogVolume = (float)mPerimeterFogVolume.Value; ApplyLighting(); };
            mPerimeterFogMotion.Text = "Movimento suave"; mPerimeterFogMotion.AutoSize = true;
            mPerimeterFogMotion.Checked = true;
            mPerimeterFogMotion.CheckedChanged += (_, _) => { mLighting.CustomCornerFogMotionEnabled = mPerimeterFogMotion.Checked; ApplyLighting(); };
            ConfigureNumber(mPerimeterFogMotionSpeed, 0.12m, 0, 1, 0.01m); mPerimeterFogMotionSpeed.Width = 100;
            mPerimeterFogMotionSpeed.ValueChanged += (_, _) => { mLighting.CustomCornerFogMotionSpeed = (float)mPerimeterFogMotionSpeed.Value; ApplyLighting(); };
            left.Controls.Add(new Label { Text = "Raio do perímetro", AutoSize = true }); left.Controls.Add(mPerimeterFogRadius);
            left.Controls.Add(new Label { Text = "Espalhamento", AutoSize = true }); left.Controls.Add(mPerimeterFogSpread);
            left.Controls.Add(new Label { Text = "Altura", AutoSize = true }); left.Controls.Add(mPerimeterFogHeight);
            left.Controls.Add(new Label { Text = "Densidade", AutoSize = true }); left.Controls.Add(mPerimeterFogDensity);
            left.Controls.Add(new Label { Text = "Volumetria", AutoSize = true }); left.Controls.Add(mPerimeterFogVolume);
            left.Controls.Add(mPerimeterFogMotion);
            left.Controls.Add(new Label { Text = "Velocidade do movimento", AutoSize = true }); left.Controls.Add(mPerimeterFogMotionSpeed);
            left.Controls.Add(new Label { Text = "Cores candidatas (bytes ainda sem semântica confirmada)", AutoSize = true, MaximumSize = new Size(240, 0) });
            mEnvColorCandidates.Width = 235; mEnvColorCandidates.Height = 110;
            mEnvColorCandidates.SelectedIndexChanged += (_, _) =>
            {
                if (mEnvColorCandidates.SelectedIndex >= 0 && mEnvColorCandidates.SelectedIndex < mEnvImportedColors.Count)
                {
                    var c = mEnvImportedColors[mEnvColorCandidates.SelectedIndex].Color;
                    mAmbientColor.BackColor = Color.FromArgb((int)(Math.Clamp(c.X, 0, 1) * 255), (int)(Math.Clamp(c.Y, 0, 1) * 255), (int)(Math.Clamp(c.Z, 0, 1) * 255));
                }
            };
            left.Controls.Add(mEnvColorCandidates);
            left.Controls.Add(Button("Usar candidata como ambiente", (_, _) => ApplySelectedEnvironmentColor()));
            mEnvImportSummary.Multiline = true; mEnvImportSummary.ReadOnly = true; mEnvImportSummary.ScrollBars = ScrollBars.Vertical;
            mEnvImportSummary.Width = 240; mEnvImportSummary.Height = 100; left.Controls.Add(mEnvImportSummary);
            left.Controls.Add(new Label { Text = "Luzes da cena", AutoSize = true });
            mLightList.Width = 220; mLightList.Height = 140; mLightList.SelectedIndexChanged += (_, _) => SelectLight(); left.Controls.Add(mLightList);
            var lightButtons = new FlowLayoutPanel { AutoSize = true, WrapContents = true };
            lightButtons.Controls.Add(Button("+ Direcional", (_, _) => AddLight("directional")));
            lightButtons.Controls.Add(Button("+ Ponto", (_, _) => AddLight("point")));
            lightButtons.Controls.Add(Button("+ Spot", (_, _) => AddLight("spot")));
            lightButtons.Controls.Add(Button("Remover", (_, _) => RemoveLight())); left.Controls.Add(lightButtons);
            right.Controls.Add(new Label { Text = "Luz selecionada", AutoSize = true });
            mLightName.Width = 220; mLightName.TextChanged += (_, _) => { if (SelectedLight() is SceneLightSettings l) { l.Name = mLightName.Text; RefreshLightList(l); ApplyLighting(); } }; right.Controls.Add(mLightName);
            mLightType.DropDownStyle = ComboBoxStyle.DropDownList; mLightType.Items.AddRange(new object[] { "directional", "point", "spot" }); mLightType.SelectedIndexChanged += (_, _) => { if (SelectedLight() is SceneLightSettings l && mLightType.SelectedItem != null) { l.Type = mLightType.SelectedItem.ToString(); ApplyLighting(); } }; right.Controls.Add(mLightType);
            mLightEnabled.Text = "Ativa"; mLightDynamic.Text = "Dinâmica (pulsar)"; mLightEnabled.AutoSize = mLightDynamic.AutoSize = true;
            mLightEnabled.CheckedChanged += (_, _) => UpdateSelectedLight(l => l.Enabled = mLightEnabled.Checked); mLightDynamic.CheckedChanged += (_, _) => UpdateSelectedLight(l => l.Dynamic = mLightDynamic.Checked);
            right.Controls.Add(mLightEnabled); right.Controls.Add(mLightDynamic);
            mLightColor.Text = "Cor da luz"; mLightColor.BackColor = Color.White; mLightColor.Click += (_, _) => PickColor(mLightColor, color => UpdateSelectedLight(l => l.Color = ToVector(color))); right.Controls.Add(mLightColor);
            ConfigureNumber(mLightIntensity, 1, 0, 100, 0.1m); ConfigureNumber(mLightRange, 1000, 0, 1000000, 10); ConfigureNumber(mLightDecay, 2, 0, 10, 0.1m);
            ConfigureNumber(mLightPulseSpeed, 1, 0, 100, 0.1m); ConfigureNumber(mLightPulseAmount, 0.25m, 0, 10, 0.05m);
            AddLightNumber(right, "Intensidade", mLightIntensity, l => l.Intensity = (float)mLightIntensity.Value);
            AddLightNumber(right, "Alcance", mLightRange, l => l.Range = (float)mLightRange.Value);
            AddLightNumber(right, "Decaimento", mLightDecay, l => l.Decay = (float)mLightDecay.Value);
            AddLightNumber(right, "Velocidade dinâmica", mLightPulseSpeed, l => l.PulseSpeed = (float)mLightPulseSpeed.Value);
            AddLightNumber(right, "Amplitude dinâmica", mLightPulseAmount, l => l.PulseAmount = (float)mLightPulseAmount.Value);
            AddLightVector(right, "Posição XYZ", mLightPosition, (l, v) => l.Position = v);
            AddLightVector(right, "Alvo XYZ", mLightTarget, (l, v) => l.Target = v);
            AddLight("directional"); AddLight("point");
        }

        private void ImportEnvironmentJson()
        {
            using var dialog = new OpenFileDialog
            {
                Title = "Importar JSON extraído de ENV",
                Filter = "ENV JSON (*.json)|*.json|Todos os arquivos (*.*)|*.*",
                CheckFileExists = true
            };
            if (dialog.ShowDialog(this) != DialogResult.OK) return;

            try
            {
                var info = new FileInfo(dialog.FileName);
                if (info.Length > 2 * 1024 * 1024) throw new InvalidDataException("O JSON excede o limite de 2 MB.");
                using var document = JsonDocument.Parse(File.ReadAllText(dialog.FileName));
                var root = document.RootElement;
                string sourceName = root.TryGetProperty("file_name", out var fileName) ? fileName.GetString() : null;
                string sceneId = root.TryGetProperty("scene_id", out var scene) ? scene.GetString() : null;
                var floats = new List<(string Offset, float Value)>();
                if (root.TryGetProperty("lighting_floats", out var floatArray) && floatArray.ValueKind == JsonValueKind.Array)
                {
                    foreach (var item in floatArray.EnumerateArray())
                    {
                        if (!item.TryGetProperty("offset", out var offset) || !item.TryGetProperty("value", out var value) || !value.TryGetSingle(out float number) || !float.IsFinite(number)) continue;
                        floats.Add((offset.GetString(), number));
                    }
                }

                var colors = new List<(string Offset, Vector3 Color)>();
                if (root.TryGetProperty("extracted_rgba_colors", out var colorArray) && colorArray.ValueKind == JsonValueKind.Array)
                {
                    foreach (var item in colorArray.EnumerateArray())
                    {
                        if (!item.TryGetProperty("offset", out var offset) || !item.TryGetProperty("rgba_normalized", out var rgba) || rgba.ValueKind != JsonValueKind.Array || rgba.GetArrayLength() < 3) continue;
                        float[] channels = rgba.EnumerateArray().Take(4).Select(x => x.TryGetSingle(out float value) ? value : float.NaN).ToArray();
                        if (channels.Length < 3 || channels.Take(3).Any(x => !float.IsFinite(x) || x < 0 || x > 1)) continue;
                        colors.Add((offset.GetString(), new Vector3(channels[0], channels[1], channels[2])));
                    }
                }

                mEnvImportedColors.Clear(); mEnvImportedColors.AddRange(colors);
                mEnvColorCandidates.Items.Clear();
                foreach (var candidate in colors)
                {
                    var c = candidate.Color;
                    mEnvColorCandidates.Items.Add($"{candidate.Offset}  #{(int)(c.X * 255):X2}{(int)(c.Y * 255):X2}{(int)(c.Z * 255):X2}");
                }
                mEnvImportSummary.Text = $"Origem: {sourceName ?? "não informada"}\r\nCena: {sceneId ?? "não informada"}\r\nAmostras: {colors.Count} cores, {floats.Count} floats\r\n\r\nOs offsets e significados ainda não foram confirmados. As cores são candidatas para inspeção; nada foi aplicado automaticamente.\r\n\r\nFloats:\r\n" + string.Join("\r\n", floats.Select(x => $"{x.Offset}: {x.Value:G7}"));
                if (!string.IsNullOrWhiteSpace(sourceName) && !Path.GetFileNameWithoutExtension(dialog.FileName).StartsWith(Path.GetFileNameWithoutExtension(sourceName), StringComparison.OrdinalIgnoreCase))
                    mEnvImportSummary.Text = "ATENÇÃO: nome do arquivo JSON e file_name interno divergem.\r\n\r\n" + mEnvImportSummary.Text;

                AppDiagnostics.Write("ENV JSON", $"Imported inspection data from '{dialog.FileName}': source={sourceName}, scene={sceneId}, {colors.Count} candidate colors, {floats.Count} finite floats.");
            }
            catch (Exception ex)
            {
                AppDiagnostics.Write("ENV JSON ERROR", $"Could not inspect '{dialog.FileName}'.", ex);
                MessageBox.Show(this, "Não foi possível ler o JSON ENV: " + ex.Message, "Importar ENV", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ImportEnvironmentBinary()
        {
            using var dialog = new OpenFileDialog
            {
                Title = "Importar ambiente original de Persona 5",
                Filter = "Persona 5 ENV (*.env)|*.env|Todos os arquivos (*.*)|*.*",
                CheckFileExists = true
            };
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            try
            {
                var env = Persona5EnvironmentReader.Read(dialog.FileName);
                if (!env.HasFieldModel) throw new InvalidDataException("Este ENV não possui o bloco de iluminação do cenário.");

                mLighting.EnvironmentSource = Path.GetFileName(dialog.FileName);

                // Apply the parsed ENV field lighting instead of leaving the default/editor
                // light rig in place. This was the reason different ENV files looked identical.
                mLighting.AmbientColor = new Vector3(env.FieldAmbient.X, env.FieldAmbient.Y, env.FieldAmbient.Z);
                mLighting.AmbientIntensity = 1f;
                mLighting.EnvironmentHasCharacterLighting = env.HasCharacterModel;
                mLighting.EnvironmentCharacterAmbient = new Vector3(env.CharacterAmbient.X, env.CharacterAmbient.Y, env.CharacterAmbient.Z);
                mLighting.EnvironmentCharacterDiffuse = new Vector3(env.CharacterDiffuse.X, env.CharacterDiffuse.Y, env.CharacterDiffuse.Z);
                mLighting.EnvironmentCharacterLightDirection = env.CharacterLightDirection;
                var fieldLight = new SceneLightSettings
                {
                    Name = "ENV Field Diffuse",
                    Type = "directional",
                    Enabled = true,
                    Color = new Vector3(env.FieldDiffuse.X, env.FieldDiffuse.Y, env.FieldDiffuse.Z),
                    Intensity = 1f,
                    Position = env.FieldLightDirection * 1000f,
                    Target = Vector3.Zero
                };
                mLighting.Lights.Clear();
                mLighting.Lights.Add(fieldLight);
                mLightList.Items.Clear();
                mLightList.Items.Add(fieldLight);
                mLightList.SelectedItem = fieldLight;
                mUpdating = true;
                mAmbientIntensity.Value = ClampToControl(mAmbientIntensity, 1m);
                var ambient = mLighting.AmbientColor;
                mAmbientColor.BackColor = Color.FromArgb(
                    (int)(Math.Clamp(ambient.X, 0, 1) * 255),
                    (int)(Math.Clamp(ambient.Y, 0, 1) * 255),
                    (int)(Math.Clamp(ambient.Z, 0, 1) * 255));
                mUpdating = false;

                // Keep the ENV's own distance fog data and expose it in the controls, but
                // start disabled because the Velvet Room file contains a saturated red fog.
                mLighting.EnvironmentFogEnabled = false;
                mEnvDistanceFogEnabled.Checked = false;
                mLighting.EnvironmentFogStrength = 1f;
                mEnvDistanceFogStrength.Value = 1;
                mLighting.EnvironmentAmbientFogEnabled = env.AmbientFogEnabled;
                mLighting.EnvironmentFogStart = env.FogStart;
                mLighting.EnvironmentFogEnd = env.FogEnd;
                mLighting.EnvironmentFogColor = env.FogColor;
                mLighting.EnvironmentFogOpacity = env.FogColor.W;
                mLighting.EnvironmentFloorFogEnabled = env.FloorFogEnabled;
                mEnvFloorFogEnabled.Checked = env.FloorFogEnabled;
                mLighting.EnvironmentFloorFogStrength = 1f;
                mEnvFloorFogStrength.Value = 1;
                mLighting.EnvironmentFloorFogStart = env.FloorFogStart;
                mLighting.EnvironmentFloorFogEnd = env.FloorFogEnd;
                mLighting.EnvironmentFloorFogColor = env.FloorFogColor;
                RefreshEnvironmentFogStatus();
                mLighting.EnvironmentBloomEnabled = env.BloomEnabled;
                mLighting.EnvironmentBloomAmount = env.BloomAmount;
                mLighting.EnvironmentColorCorrection = env.ColorCorrection;
                mLighting.CustomCornerFogEnabled = true;
                mPerimeterFogEnabled.Checked = true;
                mLighting.CustomCornerFogColor = new Vector4(0.035f, 0.28f, 0.82f, (float)mPerimeterFogOpacity.Value);
                mPerimeterFogColor.BackColor = Color.FromArgb(10, 115, 230);
                mPerimeterFogOpacity.Value = 0.72m;
                mEnvImportSummary.Text = $"Arquivo: {Path.GetFileName(dialog.FileName)}\r\nVersão: 0x{env.Version:X8}\r\n\r\n" + string.Join("\r\n", env.Report) + "\r\n\r\nIluminação de campo do ENV aplicada (ambiente, difusa e direção). Névoa de piso conforme o arquivo; névoa distante importada, mas desligada inicialmente. A névoa artística azul continua editável separadamente.";
                ApplyLighting();
                AppDiagnostics.Write("ENV IMPORT", $"Applied '{dialog.FileName}': version=0x{env.Version:X8}, fieldAmbient={env.FieldAmbient}, fieldDiffuse={env.FieldDiffuse}, fieldLightDirection={env.FieldLightDirection}, distanceFog={env.FogEnabled} (preview disabled by default), floorFog={env.FloorFogEnabled}, floorFogColor={env.FloorFogColor}.");
                RefreshEnvironmentFogStatus();
            }
            catch (Exception ex)
            {
                AppDiagnostics.Write("ENV IMPORT ERROR", $"Could not parse '{dialog.FileName}'.", ex);
                MessageBox.Show(this, "Não foi possível interpretar o ENV: " + ex.Message + "\r\n\r\nConsulte o log do GFD Studio para o offset em que a leitura parou.", "Importar ENV", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ApplySelectedEnvironmentColor()
        {
            if (mEnvColorCandidates.SelectedIndex < 0 || mEnvColorCandidates.SelectedIndex >= mEnvImportedColors.Count) return;
            mLighting.AmbientColor = mEnvImportedColors[mEnvColorCandidates.SelectedIndex].Color;
            var c = mLighting.AmbientColor;
            mAmbientColor.BackColor = Color.FromArgb((int)(Math.Clamp(c.X, 0, 1) * 255), (int)(Math.Clamp(c.Y, 0, 1) * 255), (int)(Math.Clamp(c.Z, 0, 1) * 255));
            ApplyLighting();
        }

        private void AddLightNumber(Control parent, string title, NumericUpDown input, Action<SceneLightSettings> update)
        {
            var row = new FlowLayoutPanel { AutoSize = true, WrapContents = false }; row.Controls.Add(new Label { Text = title, Width = 140, AutoSize = false, Padding = new Padding(0, 5, 0, 0) }); row.Controls.Add(input); parent.Controls.Add(row);
            input.ValueChanged += (_, _) => { if (!mUpdating && SelectedLight() is SceneLightSettings light) { update(light); ApplyLighting(); } };
        }

        private void AddLightVector(Control parent, string title, NumericUpDown[] inputs, Action<SceneLightSettings, Vector3> update)
        {
            var row = new FlowLayoutPanel { AutoSize = true, WrapContents = false }; row.Controls.Add(new Label { Text = title, Width = 140, AutoSize = false, Padding = new Padding(0, 5, 0, 0) });
            for (int i = 0; i < 3; i++) { inputs[i] = MakeNumber(0, -1000000, 1000000, 10); row.Controls.Add(inputs[i]); inputs[i].ValueChanged += (_, _) => { if (!mUpdating && SelectedLight() is SceneLightSettings light) { update(light, ReadVector(inputs)); ApplyLighting(); } }; }
            parent.Controls.Add(row);
        }

        private void AddLight(string type)
        {
            var light = new SceneLightSettings { Name = type + " " + (mLighting.Lights.Count + 1), Type = type, Position = new Vector3(400, 800, 500), Intensity = 1 };
            mLighting.Lights.Add(light); mLightList.Items.Add(light); mLightList.SelectedItem = light; ApplyLighting();
        }
        private void RemoveLight() { if (SelectedLight() is SceneLightSettings light) { mLighting.Lights.Remove(light); mLightList.Items.Remove(light); ApplyLighting(); } }
        private SceneLightSettings SelectedLight() => mLightList.SelectedItem as SceneLightSettings;
        private void RefreshLightList(SceneLightSettings selected) { int index = mLightList.SelectedIndex; mLightList.Items[index] = selected; mLightList.SelectedIndex = index; }
        private void UpdateSelectedLight(Action<SceneLightSettings> update) { if (!mUpdating && SelectedLight() is SceneLightSettings light) { update(light); ApplyLighting(); } }
        private void ApplyLighting() { ModelViewControl.Instance.SetSceneLighting(mLighting); }

        private void RefreshEnvironmentFogStatus()
        {
            string distance = mEnvDistanceFogEnabled.Checked ? $"ON ({mEnvDistanceFogStrength.Value:0.0}x)" : "OFF";
            string floor = mEnvFloorFogEnabled.Checked ? $"ON ({mEnvFloorFogStrength.Value:0.0}x)" : "OFF";
            string perimeter = mPerimeterFogEnabled.Checked ? "ON" : "OFF";
            mEnvFogStatus.Text = $"Prévia ENV: distância {distance}; piso {floor}\r\nNévoa azul de perímetro: {perimeter}";
            if (!string.IsNullOrWhiteSpace(mLighting.EnvironmentSource))
                AppDiagnostics.Write("ENV FOG", $"Preview controls changed: distance={mLighting.EnvironmentFogEnabled}, distanceStrength={mLighting.EnvironmentFogStrength:G4}, floor={mLighting.EnvironmentFloorFogEnabled}, floorStrength={mLighting.EnvironmentFloorFogStrength:G4}, customPerimeter={mLighting.CustomCornerFogEnabled}, radius={mLighting.CustomCornerFogRadius:G4}, spread={mLighting.CustomCornerFogSpread:G4}, height={mLighting.CustomCornerFogHeight:G4}, density={mLighting.CustomCornerFogDensity:G4}, source={mLighting.EnvironmentSource}.");
        }
        private static Vector3 ToVector(Color color) => new Vector3(color.R / 255f, color.G / 255f, color.B / 255f);
        private static void PickColor(Button button, Action<Color> selected)
        {
            using var dialog = new ColorDialog { Color = button.BackColor, FullOpen = true };
            if (dialog.ShowDialog() == DialogResult.OK) { button.BackColor = dialog.Color; selected(dialog.Color); }
        }

        private void SelectLight()
        {
            if (SelectedLight() is not SceneLightSettings light) return;
            mUpdating = true; mLightName.Text = light.Name; mLightType.SelectedItem = light.Type; mLightEnabled.Checked = light.Enabled; mLightDynamic.Checked = light.Dynamic;
            mLightColor.BackColor = Color.FromArgb((int)(Math.Clamp(light.Color.X, 0, 1) * 255), (int)(Math.Clamp(light.Color.Y, 0, 1) * 255), (int)(Math.Clamp(light.Color.Z, 0, 1) * 255));
            mLightIntensity.Value = ClampToControl(mLightIntensity, (decimal)light.Intensity); mLightRange.Value = ClampToControl(mLightRange, (decimal)light.Range); mLightDecay.Value = ClampToControl(mLightDecay, (decimal)light.Decay); mLightPulseSpeed.Value = ClampToControl(mLightPulseSpeed, (decimal)light.PulseSpeed); mLightPulseAmount.Value = ClampToControl(mLightPulseAmount, (decimal)light.PulseAmount);
            SetVectorControls(mLightPosition, light.Position); SetVectorControls(mLightTarget, light.Target); mUpdating = false;
        }

        private static void SetVectorControls(NumericUpDown[] controls, Vector3 vector)
        {
            var values = new[] { vector.X, vector.Y, vector.Z }; for (int i = 0; i < 3; i++) if (controls[i] != null) controls[i].Value = Math.Min(controls[i].Maximum, Math.Max(controls[i].Minimum, (decimal)values[i]));
        }

        private void NewScene()
        {
            mEntries.Clear(); mObjects.Items.Clear(); mSceneName.Text = "Velvet Room"; mAnimations.Items.Clear();
            PreviewChanged?.Invoke(this, EventArgs.Empty);
        }

        private void OpenScene()
        {
            using var dialog = new OpenFileDialog { Title = "Open a Velvet Room scene", Filter = "Velvet Room scene (*.js;*.json)|*.js;*.json|JavaScript scene (*.js)|*.js|Legacy JSON scene (*.json)|*.json", CheckFileExists = true };
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            AppDiagnostics.SetStage($"Opening Velvet Room scene: {dialog.FileName}");
            try
            {
                AppDiagnostics.SetStage("Parsing scene module");
                string sceneText = File.ReadAllText(dialog.FileName);
                bool isJavaScriptScene = Path.GetExtension(dialog.FileName).Equals(".js", StringComparison.OrdinalIgnoreCase);
                using var json = JsonDocument.Parse(isJavaScriptScene ? ExtractVelvetSceneJson(sceneText) : sceneText);
                var root = json.RootElement;
                int sceneVersion = root.GetProperty("version").GetInt32();
                if (root.GetProperty("format").GetString() != "gfd-velvet-scene" || (sceneVersion != 1 && sceneVersion != 2))
                    throw new InvalidDataException("Unsupported scene format or version.");
                var baseDirectory = Path.GetDirectoryName(Path.GetFullPath(dialog.FileName));
                var assets = root.GetProperty("assets").EnumerateArray().ToDictionary(
                    x => x.GetProperty("id").GetString(), x => x.Clone());
                var loaded = new List<Entry>();
                AppDiagnostics.Write("SCENE", $"Scene '{dialog.FileName}' declares {assets.Count} assets and {root.GetProperty("objects").GetArrayLength()} objects.");
                foreach (var item in root.GetProperty("objects").EnumerateArray())
                {
                    string objectName = item.TryGetProperty("name", out var objectNameValue) ? objectNameValue.GetString() : "unnamed";
                    string assetId = item.GetProperty("asset").GetString();
                    if (!assets.TryGetValue(assetId, out var assetDefinition)) throw new InvalidDataException($"Scene asset '{assetId}' is missing.");
                    if (!assetDefinition.TryGetProperty("uri", out var assetUri)) throw new InvalidDataException($"Scene asset '{assetId}' has no GLB URI.");
                    string uri = assetUri.GetString();
                    string assetPath = ResolveSceneAssetPath(baseDirectory, uri);
                    string expectedHash = assetDefinition.TryGetProperty("sha256", out var hashValue) && hashValue.ValueKind == JsonValueKind.String
                        ? hashValue.GetString()
                        : null;
                    string embeddedAssetPath = null;
                    if (!File.Exists(assetPath) && isJavaScriptScene)
                    {
                        string modulePath = Path.Combine(baseDirectory, assetId + ".js");
                        if (File.Exists(modulePath))
                        {
                            string moduleText = File.ReadAllText(modulePath);
                            var match = Regex.Match(moduleText, "(?:window\\.)?VELVET_DATA\\s*\\[\\s*[\\\"']" + Regex.Escape(assetId) + "[\\\"']\\s*\\]\\s*=\\s*[\\\"']([A-Za-z0-9+/=]+)[\\\"']\\s*;?", RegexOptions.CultureInvariant);
                            if (match.Success)
                            {
                                byte[] embeddedBytes = Convert.FromBase64String(match.Groups[1].Value);
                                ValidateSceneAssetHash(assetId, expectedHash, embeddedBytes);
                                string stagingDirectory = Path.Combine(Path.GetTempPath(), "GFDStudioSceneImport", "embedded-" + Guid.NewGuid().ToString("N"));
                                Directory.CreateDirectory(stagingDirectory);
                                embeddedAssetPath = Path.Combine(stagingDirectory, Path.GetFileName(uri));
                                File.WriteAllBytes(embeddedAssetPath, embeddedBytes);
                                assetPath = embeddedAssetPath;
                                AppDiagnostics.Write("SCENE", $"Restored embedded asset '{assetId}' from '{modulePath}'.");
                            }
                        }
                    }
                    if (!File.Exists(assetPath)) throw new FileNotFoundException("Scene asset was not found and no matching embedded JS asset module exists.", assetPath);
                    if (embeddedAssetPath == null && expectedHash != null)
                        ValidateSceneAssetHash(assetId, expectedHash, File.ReadAllBytes(assetPath));
                    AppDiagnostics.SetStage($"Converting scene object '{objectName}' from '{assetPath}'");
                    ModelPack pack = null;
                    List<GlbAnimationSource> sceneAnimations = new List<GlbAnimationSource>();
                    string sourceModelPath = assetPath;
                    if (assetDefinition.TryGetProperty("nativeUri", out var nativeUri) && nativeUri.ValueKind == JsonValueKind.String)
                    {
                        string nativePath = ResolveSceneAssetPath(baseDirectory, nativeUri.GetString());
                        // Early JS exports rewrote the GLB URI to ../assets but left
                        // nativeUri as assets/..., even though both sidecars live beside
                        // the GLB. Prefer the correctly paired sidecar when that legacy
                        // relative path does not resolve.
                        if (!File.Exists(nativePath))
                        {
                            string pairedNativePath = Path.ChangeExtension(assetPath, Path.GetExtension(nativeUri.GetString()));
                            if (File.Exists(pairedNativePath)) nativePath = pairedNativePath;
                        }
                        if (File.Exists(nativePath))
                        {
                            pack = ModuleImportUtilities.ImportFile<ModelPack>(nativePath);
                            if (CountRenderableMeshes(pack) > 0)
                            {
                                sourceModelPath = nativePath;
                                sceneAnimations = PairNativeAnimationsWithGlb(pack, assetPath);
                                AppDiagnostics.Write("SCENE", $"Loaded native model sidecar '{nativePath}' with {CountRenderableMeshes(pack)} meshes.");
                            }
                            else
                            {
                                AppDiagnostics.Write("SCENE", $"Native sidecar '{nativePath}' contains no renderable meshes; trying the GLB asset.");
                                pack = null;
                            }
                        }
                    }
                    try
                    {
                        if (pack == null)
                        {
                            var imported = ImportSceneAssetIsolated(assetPath);
                            pack = imported.Pack;
                            sceneAnimations = imported.Animations;
                        }
                    }
                    catch (Exception glbImportException)
                    {
                        string originalModelPath = FindOriginalModelPack(baseDirectory, objectName) ?? PromptForOriginalSceneAsset(objectName);
                        if (originalModelPath == null) throw;

                        AppDiagnostics.Write("SCENE FALLBACK", $"Could not import '{assetPath}'. Loading source model '{originalModelPath}' instead.", glbImportException);
                        (pack, sceneAnimations) = ImportSceneSource(originalModelPath, assetPath, baseDirectory, objectName);
                    }
                    if (pack?.Model == null) throw new InvalidDataException($"Could not convert scene asset '{uri}'.");
                    if (CountRenderableMeshes(pack) == 0)
                    {
                        AppDiagnostics.Write("SCENE EMPTY MODEL", $"The scene asset '{uri}' produced a model with no renderable meshes. Looking for an original model source.");
                        string originalModelPath = FindOriginalModelPack(baseDirectory, objectName) ?? PromptForOriginalSceneAsset(objectName);
                        if (originalModelPath == null)
                            throw new InvalidDataException($"The asset '{uri}' imported without any renderable meshes. Locate the original FBX/GMD/GFS model to restore '{objectName}'.");
                        (pack, sceneAnimations) = ImportSceneSource(originalModelPath, assetPath, baseDirectory, objectName);
                        sourceModelPath = originalModelPath;
                        if (CountRenderableMeshes(pack) == 0)
                            throw new InvalidDataException($"The source '{originalModelPath}' also imported without renderable meshes.");
                    }
                    if (embeddedAssetPath != null)
                    {
                        try { Directory.Delete(Path.GetDirectoryName(embeddedAssetPath), true); } catch { }
                        sourceModelPath = dialog.FileName;
                    }
                    AppDiagnostics.Write("SCENE", $"Converted '{objectName}' successfully; model version 0x{pack.Version:X8}.");
                    AppDiagnostics.Write("SCENE", $"Read {sceneAnimations.Count} animation clips and {CountRenderableMeshes(pack)} meshes for '{objectName}'.");
                    TrimUnusedVelvetRoomGeometry(pack, objectName);
                    var entry = new Entry
                    {
                        Name = item.GetProperty("name").GetString(), Pack = pack, SourcePath = sourceModelPath,
                        Position = ReadVector3(item.GetProperty("position")),
                        RotationDegrees = ReadVector3(item.GetProperty("rotation")) * (180f / MathF.PI),
                        Scale = ReadVector3(item.GetProperty("scale")),
                        Visible = !item.TryGetProperty("visible", out var visible) || visible.GetBoolean()
                    };
                    entry.Animations.AddRange(sceneAnimations);
                    if (item.TryGetProperty("animation", out var selectedAnimation) && selectedAnimation.ValueKind == JsonValueKind.Object &&
                        selectedAnimation.TryGetProperty("clip", out var clip))
                        entry.AnimationName = clip.GetString();
                    loaded.Add(entry);
                }

                AppDiagnostics.SetStage("Committing imported objects and refreshing the viewport");
                mEntries.Clear(); mEntries.AddRange(loaded);
                mObjects.Items.Clear(); foreach (var entry in mEntries) mObjects.Items.Add(entry);
                mSceneName.Text = root.TryGetProperty("name", out var name) ? name.GetString() : "Velvet Room";
                if (root.TryGetProperty("camera", out var camera) && camera.TryGetProperty("fov", out var fov)) mCameraFov.Value = ClampToControl(mCameraFov, fov.GetDecimal());
                if (root.TryGetProperty("lights", out var lights))
                {
                    mLighting.Lights.Clear();
                    foreach (var light in lights.EnumerateArray())
                    {
                        if (!light.TryGetProperty("id", out var id)) continue;
                        if (id.GetString() == "ambient")
                        {
                            if (light.TryGetProperty("intensity", out var ambient)) mLighting.AmbientIntensity = ambient.GetSingle();
                            if (light.TryGetProperty("color", out var ambientColor)) mLighting.AmbientColor = ReadHexColor(ambientColor.GetString());
                            continue;
                        }
                        var loadedLight = new SceneLightSettings
                        {
                            Name = light.TryGetProperty("name", out var lightName) ? lightName.GetString() : id.GetString(),
                            Type = light.TryGetProperty("type", out var lightType) ? lightType.GetString() : "directional",
                            Enabled = !light.TryGetProperty("enabled", out var enabled) || enabled.GetBoolean(),
                            Intensity = light.TryGetProperty("intensity", out var intensity) ? intensity.GetSingle() : 1f,
                            Color = light.TryGetProperty("color", out var lightColor) ? ReadHexColor(lightColor.GetString()) : Vector3.One,
                            Position = light.TryGetProperty("position", out var position) ? ReadVector3(position) : new Vector3(400, 800, 500),
                            Target = light.TryGetProperty("target", out var target) ? ReadVector3(target) : Vector3.Zero,
                            Range = light.TryGetProperty("range", out var range) ? range.GetSingle() : 1000f,
                            Decay = light.TryGetProperty("decay", out var decay) ? decay.GetSingle() : 2f,
                            Dynamic = light.TryGetProperty("dynamic", out var dynamic) && dynamic.GetBoolean(),
                            PulseSpeed = light.TryGetProperty("pulseSpeed", out var pulseSpeed) ? pulseSpeed.GetSingle() : 1f,
                            PulseAmount = light.TryGetProperty("pulseAmount", out var pulseAmount) ? pulseAmount.GetSingle() : 0.25f
                        };
                        mLighting.Lights.Add(loadedLight);
                    }
                    mLightList.Items.Clear(); foreach (var light in mLighting.Lights) mLightList.Items.Add(light);
                    mAmbientIntensity.Value = ClampToControl(mAmbientIntensity, (decimal)mLighting.AmbientIntensity);
                    mAmbientColor.BackColor = Color.FromArgb((int)(Math.Clamp(mLighting.AmbientColor.X,0,1)*255), (int)(Math.Clamp(mLighting.AmbientColor.Y,0,1)*255), (int)(Math.Clamp(mLighting.AmbientColor.Z,0,1)*255));
                }
                if (root.TryGetProperty("environment", out var environment) && environment.ValueKind == JsonValueKind.Object)
                {
                    mLighting.EnvironmentSource = environment.TryGetProperty("source", out var source) ? source.GetString() : null;
                    mLighting.EnvironmentHasCharacterLighting = environment.TryGetProperty("hasCharacterLighting", out var hasCharacterLighting) && hasCharacterLighting.GetBoolean();
                    mLighting.EnvironmentCharacterAmbient = environment.TryGetProperty("characterAmbient", out var characterAmbient) ? ReadVector3(characterAmbient) : Vector3.Zero;
                    mLighting.EnvironmentCharacterDiffuse = environment.TryGetProperty("characterDiffuse", out var characterDiffuse) ? ReadVector3(characterDiffuse) : Vector3.Zero;
                    mLighting.EnvironmentCharacterLightDirection = environment.TryGetProperty("characterLightDirection", out var characterDirection) ? ReadVector3(characterDirection) : Vector3.Zero;
                    mLighting.EnvironmentFogEnabled = environment.TryGetProperty("fogEnabled", out var fogEnabled) && fogEnabled.GetBoolean();
                    mEnvDistanceFogEnabled.Checked = mLighting.EnvironmentFogEnabled;
                    mLighting.EnvironmentFogStrength = environment.TryGetProperty("fogStrength", out var fogStrength) ? fogStrength.GetSingle() : 1f;
                    mEnvDistanceFogStrength.Value = ClampToControl(mEnvDistanceFogStrength, (decimal)mLighting.EnvironmentFogStrength);
                    mLighting.EnvironmentAmbientFogEnabled = environment.TryGetProperty("ambientFogEnabled", out var ambientFog) && ambientFog.GetBoolean();
                    mLighting.EnvironmentFogStart = environment.TryGetProperty("fogStart", out var fogStart) ? fogStart.GetSingle() : 0;
                    mLighting.EnvironmentFogEnd = environment.TryGetProperty("fogEnd", out var fogEnd) ? fogEnd.GetSingle() : 0;
                    mLighting.EnvironmentFogColor = environment.TryGetProperty("fogColor", out var fogColor) ? ReadVector4(fogColor) : Vector4.Zero;
                    mLighting.EnvironmentFogOpacity = environment.TryGetProperty("fogOpacity", out var fogOpacity) ? fogOpacity.GetSingle() : 0;
                    mLighting.EnvironmentFloorFogEnabled = environment.TryGetProperty("floorFogEnabled", out var floorFogEnabled) && floorFogEnabled.GetBoolean();
                    mEnvFloorFogEnabled.Checked = mLighting.EnvironmentFloorFogEnabled;
                    mLighting.EnvironmentFloorFogStrength = environment.TryGetProperty("floorFogStrength", out var floorFogStrength) ? floorFogStrength.GetSingle() : 1f;
                    mEnvFloorFogStrength.Value = ClampToControl(mEnvFloorFogStrength, (decimal)mLighting.EnvironmentFloorFogStrength);
                    mLighting.EnvironmentFloorFogStart = environment.TryGetProperty("floorFogStart", out var floorFogStart) ? floorFogStart.GetSingle() : 0;
                    mLighting.EnvironmentFloorFogEnd = environment.TryGetProperty("floorFogEnd", out var floorFogEnd) ? floorFogEnd.GetSingle() : 0;
                    mLighting.EnvironmentFloorFogColor = environment.TryGetProperty("floorFogColor", out var floorFogColor) ? ReadVector4(floorFogColor) : Vector4.Zero;
                    RefreshEnvironmentFogStatus();
                    mLighting.EnvironmentBloomEnabled = environment.TryGetProperty("bloomEnabled", out var bloomEnabled) && bloomEnabled.GetBoolean();
                    mLighting.EnvironmentBloomAmount = environment.TryGetProperty("bloomAmount", out var bloomAmount) ? bloomAmount.GetSingle() : 0;
                    mLighting.EnvironmentColorCorrection = environment.TryGetProperty("colorCorrection", out var colorCorrection) ? ReadVector3(colorCorrection) : Vector3.Zero;
                    mLighting.EnvironmentClearColor = environment.TryGetProperty("clearColor", out var clearColor) ? ReadVector4(clearColor) : Vector4.Zero;
                    mLighting.ApplyEnvironmentClearColor = environment.TryGetProperty("applyEnvironmentClearColor", out var applyClear) && applyClear.GetBoolean();
                    mLighting.CustomCornerFogEnabled = environment.TryGetProperty("customCornerFogEnabled", out var customFogEnabled) && customFogEnabled.GetBoolean();
                    mPerimeterFogEnabled.Checked = mLighting.CustomCornerFogEnabled;
                    mLighting.CustomCornerFogCenter = environment.TryGetProperty("customCornerFogCenter", out var customCenter) ? ReadVector3(customCenter) : Vector3.Zero;
                    for (int i = 0; i < 3; i++) mPerimeterFogCenter[i].Value = ClampToControl(mPerimeterFogCenter[i], (decimal)(i == 0 ? mLighting.CustomCornerFogCenter.X : i == 1 ? mLighting.CustomCornerFogCenter.Y : mLighting.CustomCornerFogCenter.Z));
                    mLighting.CustomCornerFogRadius = environment.TryGetProperty("customCornerFogRadius", out var customRadius) ? customRadius.GetSingle() : 1300f;
                    mPerimeterFogRadius.Value = ClampToControl(mPerimeterFogRadius, (decimal)mLighting.CustomCornerFogRadius);
                    mLighting.CustomCornerFogSpread = environment.TryGetProperty("customCornerFogSpread", out var customSpread) ? customSpread.GetSingle() : 500f;
                    mPerimeterFogSpread.Value = ClampToControl(mPerimeterFogSpread, (decimal)mLighting.CustomCornerFogSpread);
                    mLighting.CustomCornerFogHeight = environment.TryGetProperty("customCornerFogHeight", out var customHeight) ? customHeight.GetSingle() : 400f;
                    mPerimeterFogHeight.Value = ClampToControl(mPerimeterFogHeight, (decimal)mLighting.CustomCornerFogHeight);
                    mLighting.CustomCornerFogDensity = environment.TryGetProperty("customCornerFogDensity", out var customDensity) ? customDensity.GetSingle() : 2f;
                    mPerimeterFogDensity.Value = ClampToControl(mPerimeterFogDensity, (decimal)mLighting.CustomCornerFogDensity);
                    mLighting.CustomCornerFogVolume = environment.TryGetProperty("customCornerFogVolume", out var customVolume) ? customVolume.GetSingle() : 0.7f;
                    mPerimeterFogVolume.Value = ClampToControl(mPerimeterFogVolume, (decimal)mLighting.CustomCornerFogVolume);
                    mLighting.CustomCornerFogMotionEnabled = !environment.TryGetProperty("customCornerFogMotionEnabled", out var customMotionEnabled) || customMotionEnabled.GetBoolean();
                    mPerimeterFogMotion.Checked = mLighting.CustomCornerFogMotionEnabled;
                    mLighting.CustomCornerFogMotionSpeed = environment.TryGetProperty("customCornerFogMotionSpeed", out var customMotionSpeed) ? customMotionSpeed.GetSingle() : 0.12f;
                    mPerimeterFogMotionSpeed.Value = ClampToControl(mPerimeterFogMotionSpeed, (decimal)mLighting.CustomCornerFogMotionSpeed);
                    mLighting.CustomCornerFogColor = environment.TryGetProperty("customCornerFogColor", out var customColor) ? ReadVector4(customColor) : new Vector4(0.04f, 0.55f, 0.95f, 0.72f);
                    mPerimeterFogOpacity.Value = ClampToControl(mPerimeterFogOpacity, (decimal)mLighting.CustomCornerFogColor.W);
                    mPerimeterFogColor.BackColor = Color.FromArgb((int)(Math.Clamp(mLighting.CustomCornerFogColor.X, 0, 1) * 255), (int)(Math.Clamp(mLighting.CustomCornerFogColor.Y, 0, 1) * 255), (int)(Math.Clamp(mLighting.CustomCornerFogColor.Z, 0, 1) * 255));
                    RefreshEnvironmentFogStatus();
                }
                if (mObjects.Items.Count > 0) mObjects.SelectedIndex = 0;
                AppDiagnostics.SetStage("Loading imported objects into the Velvet Room viewport");
                RefreshPreview();
                if (root.TryGetProperty("camera", out var savedCamera) && savedCamera.TryGetProperty("position", out var savedPosition) && savedCamera.TryGetProperty("target", out var savedTarget))
                {
                    var position = ReadVector3(savedPosition); var target = ReadVector3(savedTarget);
                    if (OpenTK.Vector3.Distance(new OpenTK.Vector3(position.X, position.Y, position.Z), new OpenTK.Vector3(target.X, target.Y, target.Z)) < 1f)
                    {
                        AppDiagnostics.Write("SCENE CAMERA", "Saved camera position was too close to its target; framing the imported scene instead.");
                        ModelViewControl.Instance.FrameScene();
                    }
                    else
                        ModelViewControl.Instance.SetSceneCamera(new OpenTK.Vector3(position.X, position.Y, position.Z), new OpenTK.Vector3(target.X, target.Y, target.Z), (float)mCameraFov.Value);
                    SyncCameraControls();
                }
                ApplyLighting();
                AppDiagnostics.SetStage($"Scene opened successfully: {dialog.FileName}");
            }
            catch (Exception ex)
            {
                AppDiagnostics.Write("SCENE ERROR", $"Failed while opening '{dialog.FileName}'. Last stage: scene import", ex);
                MessageBox.Show(this, $"Scene could not be opened: {ex.Message}\n\nDiagnostic log:\n{AppDiagnostics.LogPath}", "Velvet Room", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private static (ModelPack Pack, List<GlbAnimationSource> Animations) ImportSceneAssetIsolated(string modelPath)
        {
            string tempDirectory = Path.Combine(Path.GetTempPath(), "GFDStudioSceneImport", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempDirectory);
            string packPath = Path.Combine(tempDirectory, "converted.gmd");
            string animationMapPath = Path.Combine(tempDirectory, "animations.json");
            try
            {
                var processPath = Environment.ProcessPath;
                if (string.IsNullOrWhiteSpace(processPath)) throw new InvalidOperationException("Could not determine the GFD Studio executable path.");
                var start = new ProcessStartInfo(processPath) { UseShellExecute = false, CreateNoWindow = true, WindowStyle = ProcessWindowStyle.Hidden };
                if (Path.GetFileNameWithoutExtension(processPath).Equals("dotnet", StringComparison.OrdinalIgnoreCase))
                    start.ArgumentList.Add(Assembly.GetEntryAssembly().Location);
                start.ArgumentList.Add("--velvet-room-import-worker");
                start.ArgumentList.Add(modelPath);
                start.ArgumentList.Add(packPath);
                start.ArgumentList.Add(animationMapPath);
                AppDiagnostics.SetStage($"Starting isolated importer for '{modelPath}'");
                using var process = Process.Start(start) ?? throw new InvalidOperationException("Could not start the isolated scene importer.");
                if (!process.WaitForExit(180000))
                {
                    try { process.Kill(true); } catch { }
                    AppDiagnostics.Write("SCENE WORKER", $"Timed out importing '{modelPath}' after 180 seconds; helper process was terminated.");
                    throw new TimeoutException("The isolated importer exceeded 180 seconds. Check the GFD Studio log for its last recorded stage.");
                }
                AppDiagnostics.Write("SCENE WORKER", $"Importer process for '{modelPath}' exited with code {process.ExitCode} (0x{process.ExitCode:X8}).");
                if (process.ExitCode != 0)
                    throw new InvalidDataException($"The isolated importer failed with exit code {process.ExitCode} (0x{process.ExitCode:X8}). Details: {AppDiagnostics.LogPath}");
                var pack = ModuleImportUtilities.ImportFile<ModelPack>(packPath);
                if (pack?.Model == null) throw new InvalidDataException("The isolated importer completed but produced an unreadable model pack.");
                var names = ReadAnimationNames(animationMapPath);
                var animations = new List<GlbAnimationSource>();
                var clips = pack.AnimationPack?.Animations;
                if (clips != null)
                    for (int i = 0; i < Math.Min(names.Length, clips.Count); i++)
                        animations.Add(new GlbAnimationSource { Name = names[i], Animation = clips[i] });
                AppDiagnostics.SetStage($"Imported isolated scene asset '{modelPath}' successfully");
                return (pack, animations);
            }
            finally
            {
                try { if (Directory.Exists(tempDirectory)) Directory.Delete(tempDirectory, true); }
                catch (Exception ex) { AppDiagnostics.Write("SCENE WORKER", $"Could not remove temporary import folder '{tempDirectory}'.", ex); }
            }
        }

        private static string[] ReadAnimationNames(string animationMapPath)
        {
            using var json = JsonDocument.Parse(File.ReadAllText(animationMapPath));
            var root = json.RootElement;
            if (root.ValueKind == JsonValueKind.Array)
                return root.EnumerateArray().Where(x => x.ValueKind == JsonValueKind.String).Select(x => x.GetString()).ToArray();
            // Accept the original worker's object wrapper for compatibility with builds already in use.
            if (root.ValueKind == JsonValueKind.Object && root.TryGetProperty("Names", out var names) && names.ValueKind == JsonValueKind.Array)
                return names.EnumerateArray().Where(x => x.ValueKind == JsonValueKind.String).Select(x => x.GetString()).ToArray();
            throw new InvalidDataException("The isolated importer returned an invalid animation name map.");
        }

        private static string FindOriginalModelPack(string sceneDirectory, string objectName)
        {
            string fileName = Path.GetFileNameWithoutExtension(objectName ?? string.Empty);
            if (string.IsNullOrWhiteSpace(fileName)) return null;
            for (var directory = new DirectoryInfo(sceneDirectory); directory != null; directory = directory.Parent)
            {
                foreach (string extension in new[] { ".GMD", ".GFS" })
                {
                    string candidate = Path.Combine(directory.FullName, fileName + extension);
                    if (File.Exists(candidate)) return candidate;
                }
            }
            return null;
        }

        private string PromptForOriginalSceneAsset(string objectName)
        {
            using var dialog = new OpenFileDialog
            {
                Title = $"Localizar modelo original de '{objectName}'",
                Filter = "Modelos 3D e GFD (*.fbx;*.glb;*.gltf;*.obj;*.dae;*.gmd;*.gfs)|*.fbx;*.glb;*.gltf;*.obj;*.dae;*.gmd;*.gfs|Todos os arquivos (*.*)|*.*",
                CheckFileExists = true,
                FileName = Path.GetFileNameWithoutExtension(objectName) + ".fbx"
            };
            return dialog.ShowDialog(this) == DialogResult.OK ? dialog.FileName : null;
        }

        private static string ExtractVelvetSceneJson(string moduleText)
        {
            var match = Regex.Match(moduleText,
                @"window\s*\.\s*VELVET_SCENE\s*=\s*(.*?)\s*;\s*(?:window\s*\.\s*)?VELVET_DATA\s*=\s*\{\s*\}\s*;?",
                RegexOptions.Singleline | RegexOptions.CultureInvariant);
            if (!match.Success)
                throw new InvalidDataException("The JS file does not contain a supported window.VELVET_SCENE module.");
            return match.Groups[1].Value;
        }

        private static string ResolveSceneAssetPath(string sceneDirectory, string uri)
        {
            if (string.IsNullOrWhiteSpace(uri) || Path.IsPathRooted(uri))
                throw new InvalidDataException("Scene asset URIs must be relative to the scene folder.");
            string fullPath = Path.GetFullPath(Path.Combine(sceneDirectory, uri.Replace('/', Path.DirectorySeparatorChar)));
            string relativePath = Path.GetRelativePath(sceneDirectory, fullPath);
            int parentSegments = relativePath.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar).TakeWhile(part => part == "..").Count();
            if (relativePath.Equals("..", StringComparison.Ordinal) || parentSegments > 1 || Path.IsPathRooted(relativePath))
                throw new InvalidDataException("An asset path points outside the scene export folder.");
            return fullPath;
        }

        private static void ValidateSceneAssetHash(string assetId, string expectedHash, byte[] bytes)
        {
            if (string.IsNullOrWhiteSpace(expectedHash)) return;
            string actualHash = Convert.ToHexString(SHA256.HashData(bytes));
            if (!actualHash.Equals(expectedHash, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException($"The bundled data for '{assetId}' does not match scene.js. Re-export the scene and copy scene.js with all matching asset-*.js files together.");
        }

        private static int CountRenderableMeshes(ModelPack pack)
        {
            return pack?.Model?.Nodes?.Sum(node => node.Attachments?.Count(attachment => attachment.Type == NodeAttachmentType.Mesh) ?? 0) ?? 0;
        }

        private static void TrimUnusedVelvetRoomGeometry(ModelPack pack, string objectName)
        {
            if (pack?.Model?.Nodes == null || !objectName.Contains("VelvetRoom", StringComparison.OrdinalIgnoreCase)) return;

            // The extracted FBX contains distant outer structure and a stair section that
            // dominate framing. Keep the original source intact and omit these pieces only
            // from the scene's working model; exported scene sidecars retain this trimmed copy.
            string[] excludedPrefixes = { "Cylinder01", "Cylinder05", "StraightStair01" };
            int removed = 0;
            foreach (var node in pack.Model.Nodes)
            {
                if (node.Attachments == null) continue;
                removed += node.Attachments.RemoveAll(attachment =>
                {
                    if (attachment.Type != NodeAttachmentType.Mesh) return false;
                    string name = node.Name ?? string.Empty;
                    return excludedPrefixes.Any(prefix => name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase));
                });
            }

            if (removed == 0) return;
            var vertices = pack.Model.Nodes
                .Where(node => node.Attachments != null)
                .SelectMany(node => node.Attachments
                    .Where(attachment => attachment.Type == NodeAttachmentType.Mesh)
                    .SelectMany(attachment => attachment.GetValue<Mesh>()?.Vertices ?? Array.Empty<Vector3>())
                    .Select(vertex => Vector3.Transform(vertex, node.WorldTransform)))
                .ToArray();
            if (vertices.Length > 0)
            {
                pack.Model.BoundingBox = BoundingBox.Calculate(vertices);
                pack.Model.BoundingSphere = BoundingSphere.Calculate(pack.Model.BoundingBox.Value, vertices);
            }
            AppDiagnostics.Write("SCENE TRIM", $"Removed {removed} outer/stair mesh attachments from '{objectName}' working copy; retained {CountRenderableMeshes(pack)} meshes. Original source was not modified.");
        }

        private static List<GlbAnimationSource> PairNativeAnimationsWithGlb(ModelPack pack, string glbPath)
        {
            var clips = pack?.AnimationPack?.Animations;
            if (clips == null || clips.Count == 0) return new List<GlbAnimationSource>();
            string[] names = ReadGlbAnimationNames(glbPath);
            return clips.Select((animation, index) => new GlbAnimationSource
            {
                Name = index < names.Length ? names[index] : $"Animation {index + 1}",
                Animation = animation
            }).ToList();
        }

        private static (ModelPack Pack, List<GlbAnimationSource> Animations) ImportSceneSource(string sourcePath, string glbPath, string sceneDirectory, string objectName)
        {
            string extension = Path.GetExtension(sourcePath);
            if (extension.Equals(".GMD", StringComparison.OrdinalIgnoreCase) || extension.Equals(".GFS", StringComparison.OrdinalIgnoreCase))
            {
                var nativePack = ModuleImportUtilities.ImportFile<ModelPack>(sourcePath);
                if (nativePack?.Model == null) throw new InvalidDataException($"The source model '{sourcePath}' could not be loaded.");
                return (nativePack, LoadMatchingGapAnimations(glbPath, sceneDirectory, nativePack));
            }

            var imported = ImportSceneAssetIsolated(sourcePath);
            if (CountRenderableMeshes(imported.Pack) == 0)
                throw new InvalidDataException($"The source model '{sourcePath}' contains no renderable meshes for '{objectName}'.");
            return imported;
        }

        private static List<GlbAnimationSource> LoadMatchingGapAnimations(string glbPath, string sceneDirectory, ModelPack pack)
        {
            var result = new List<GlbAnimationSource>();
            string[] clipNames = ReadGlbAnimationNames(glbPath);
            var gapNames = clipNames
                .Select(name => name?.Split('|')[0])
                .Where(name => !string.IsNullOrWhiteSpace(name))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();

            foreach (string gapName in gapNames)
            {
                string gapPath = null;
                for (var directory = new DirectoryInfo(sceneDirectory); directory != null && gapPath == null; directory = directory.Parent)
                {
                    try
                    {
                        gapPath = Directory.GetFiles(directory.FullName, gapName + ".gap", SearchOption.AllDirectories).FirstOrDefault();
                    }
                    catch (Exception ex)
                    {
                        AppDiagnostics.Write("SCENE FALLBACK", $"Could not search for '{gapName}.GAP' under '{directory.FullName}'.", ex);
                    }
                }
                if (gapPath == null)
                {
                    AppDiagnostics.Write("SCENE FALLBACK", $"No matching GAP was found for GLB clip group '{gapName}'.");
                    continue;
                }

                var animationPack = ModuleImportUtilities.ImportFile<AnimationPack>(gapPath);
                if (animationPack == null) throw new InvalidDataException($"The matching animation pack '{gapPath}' could not be loaded.");
                animationPack.FixTargetIds(pack.Model);
                var temporaryEntry = new Entry();
                AddPackAnimations(temporaryEntry, animationPack, Path.GetFileNameWithoutExtension(gapPath));
                result.AddRange(temporaryEntry.Animations);
                AppDiagnostics.Write("SCENE FALLBACK", $"Loaded {temporaryEntry.Animations.Count} animation clips from '{gapPath}'.");
            }

            return result;
        }

        private static string[] ReadGlbAnimationNames(string glbPath)
        {
            using var stream = File.OpenRead(glbPath);
            using var reader = new BinaryReader(stream);
            if (reader.ReadUInt32() != 0x46546C67 || reader.ReadUInt32() != 2)
                throw new InvalidDataException($"'{glbPath}' is not a GLB 2.0 file.");
            uint totalLength = reader.ReadUInt32();
            uint jsonLength = reader.ReadUInt32();
            uint jsonType = reader.ReadUInt32();
            if (jsonType != 0x4E4F534A || jsonLength > stream.Length - stream.Position || totalLength > stream.Length)
                throw new InvalidDataException($"'{glbPath}' has an invalid GLB JSON chunk.");
            using var json = JsonDocument.Parse(reader.ReadBytes(checked((int)jsonLength)));
            if (!json.RootElement.TryGetProperty("animations", out var animations) || animations.ValueKind != JsonValueKind.Array)
                return Array.Empty<string>();
            return animations.EnumerateArray()
                .Where(animation => animation.TryGetProperty("name", out var name) && name.ValueKind == JsonValueKind.String)
                .Select(animation => animation.GetProperty("name").GetString())
                .ToArray();
        }

        private static Vector3 ReadVector3(JsonElement value)
        {
            var items = value.EnumerateArray().Select(x => x.GetSingle()).ToArray();
            if (items.Length != 3) throw new InvalidDataException("A scene vector must contain three numbers.");
            return new Vector3(items[0], items[1], items[2]);
        }

        private static Vector4 ReadVector4(JsonElement value)
        {
            var items = value.EnumerateArray().Select(x => x.GetSingle()).ToArray();
            if (items.Length != 4) throw new InvalidDataException("An environment color must contain four numbers.");
            return new Vector4(items[0], items[1], items[2], items[3]);
        }

        private static Vector3 ReadHexColor(string value)
        {
            if (string.IsNullOrWhiteSpace(value) || value.Length != 7 || value[0] != '#') throw new InvalidDataException("A scene color must use #RRGGBB format.");
            return new Vector3(Convert.ToInt32(value.Substring(1, 2), 16) / 255f, Convert.ToInt32(value.Substring(3, 2), 16) / 255f, Convert.ToInt32(value.Substring(5, 2), 16) / 255f);
        }

        private static decimal ClampToControl(NumericUpDown control, decimal value) => Math.Min(control.Maximum, Math.Max(control.Minimum, value));

        private void AddModel()
        {
            using var dialog = new OpenFileDialog
            {
                Title = "Add a GFD, GLB or JavaScript scene model",
                Filter = "Models (*.gmd;*.gfs;*.fbx;*.glb;*.dae;*.obj;*.js)|*.gmd;*.gfs;*.fbx;*.glb;*.dae;*.obj;*.js|GFD models (*.gmd;*.gfs)|*.gmd;*.gfs|Assimp models (*.fbx;*.glb;*.dae;*.obj;*.js)|*.fbx;*.glb;*.dae;*.obj;*.js",
                CheckFileExists = true
            };
            if (dialog.ShowDialog(this) != DialogResult.OK) return;

            try
            {
                ModelPack pack;
                string extension = Path.GetExtension(dialog.FileName);
                string importPath = dialog.FileName;
                string temporaryGlb = null;
                if (extension.Equals(".js", StringComparison.OrdinalIgnoreCase))
                {
                    temporaryGlb = ExtractEmbeddedGlb(dialog.FileName);
                    importPath = temporaryGlb;
                }

                try
                {
                    if (new[] { ".fbx", ".glb", ".dae", ".obj", ".js" }.Contains(extension, StringComparer.OrdinalIgnoreCase))
                        pack = ModelConverterUtility.ConvertAssimpModel(importPath, null);
                    else
                        pack = ModuleImportUtilities.ImportFile<ModelPack>(dialog.FileName);

                    if (pack?.Model == null) throw new InvalidDataException("The selected file did not produce a model.");
                    string name = Path.GetFileNameWithoutExtension(dialog.FileName);
                    TrimUnusedVelvetRoomGeometry(pack, name);
                    var entry = new Entry { Name = name, SourcePath = dialog.FileName, Pack = pack };
                    AddPackAnimations(entry, pack.AnimationPack, name);
                    if (new[] { ".glb", ".js" }.Contains(extension, StringComparer.OrdinalIgnoreCase))
                        AddAssimpAnimations(entry, importPath, pack.Version, requireAnimations: false);
                    mEntries.Add(entry); mObjects.Items.Add(entry); mObjects.SelectedItem = entry;
                    RefreshPreview();
                }
                finally
                {
                    if (temporaryGlb != null && File.Exists(temporaryGlb)) File.Delete(temporaryGlb);
                }
            }
            catch (Exception ex) { MessageBox.Show(this, "Could not add model: " + ex.Message, "Velvet Room", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }

        private void AddAnimationPack()
        {
            if (mObjects.SelectedItem is not Entry entry) { MessageBox.Show(this, "Select a model first."); return; }
            using var dialog = new OpenFileDialog
            {
                Title = "Add animations to the selected model",
                Filter = "Animation sources (*.gap;*.gmd;*.glb;*.js)|*.gap;*.gmd;*.glb;*.js|GFD animations (*.gap;*.gmd)|*.gap;*.gmd|GLB or JS scenes (*.glb;*.js)|*.glb;*.js",
                CheckFileExists = true
            };
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            try
            {
                string prefix = Path.GetFileNameWithoutExtension(dialog.FileName);
                string extension = Path.GetExtension(dialog.FileName);
                if (extension.Equals(".gap", StringComparison.OrdinalIgnoreCase))
                {
                    var animationPack = ModuleImportUtilities.ImportFile<AnimationPack>(dialog.FileName);
                    if (animationPack == null) throw new InvalidDataException("The GAP file could not be read as an animation pack.");
                    animationPack.FixTargetIds(entry.Pack.Model);
                    AddPackAnimations(entry, animationPack, prefix);
                }
                else if (extension.Equals(".gmd", StringComparison.OrdinalIgnoreCase))
                {
                    var modelPack = ModuleImportUtilities.ImportFile<ModelPack>(dialog.FileName);
                    if (modelPack?.AnimationPack == null) throw new InvalidDataException("This GMD does not contain an animation pack.");
                    modelPack.AnimationPack.FixTargetIds(entry.Pack.Model);
                    AddPackAnimations(entry, modelPack.AnimationPack, prefix);
                }
                else
                {
                    string importPath = dialog.FileName;
                    string temporaryGlb = null;
                    if (extension.Equals(".js", StringComparison.OrdinalIgnoreCase))
                    {
                        temporaryGlb = ExtractEmbeddedGlb(dialog.FileName);
                        importPath = temporaryGlb;
                    }
                    try { AddAssimpAnimations(entry, importPath, entry.Pack.Version, prefix, requireAnimations: true); }
                    finally { if (temporaryGlb != null && File.Exists(temporaryGlb)) File.Delete(temporaryGlb); }
                }
                RefreshAnimationList(entry);
            }
            catch (Exception ex) { MessageBox.Show(this, "Could not add animation pack: " + ex.Message, "Velvet Room", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }

        private static void AddPackAnimations(Entry entry, AnimationPack pack, string prefix)
        {
            if (pack?.Animations != null)
                for (int i = 0; i < pack.Animations.Count; i++)
                    entry.Animations.Add(new GlbAnimationSource { Name = $"{prefix}|{i}", Animation = pack.Animations[i] });
            if (pack?.BlendAnimations != null)
                for (int i = 0; i < pack.BlendAnimations.Count; i++)
                    entry.Animations.Add(new GlbAnimationSource { Name = $"{prefix}|blend{i}", Animation = pack.BlendAnimations[i] });
        }

        private static void AddAssimpAnimations(Entry entry, string path, uint version, string namePrefix = null, bool requireAnimations = false)
        {
            var animations = AssimpNetAnimationConverter.ConvertAllFromAssimpScene(path,
                new AnimationConverterOptions { Version = version });
            if (requireAnimations && animations.Count == 0)
                throw new InvalidDataException("No animation clips were found in the selected GLB/JS scene.");
            foreach (var animation in animations)
            {
                string name = string.IsNullOrWhiteSpace(namePrefix) ? animation.Name : $"{namePrefix}|{animation.Name}";
                entry.Animations.Add(new GlbAnimationSource { Name = name, Animation = animation.Animation });
            }
        }

        private static string ExtractEmbeddedGlb(string javaScriptPath)
        {
            string script = File.ReadAllText(javaScriptPath);
            var match = System.Text.RegularExpressions.Regex.Match(script,
                @"data:model/gltf-binary;base64,([A-Za-z0-9+/=\r\n]+)",
                System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            if (!match.Success)
            {
                // GFD Studio's JavaScript exporter wraps the GLB bytes as
                // window.PERSONAS["model-name"] = "<base64 GLB>".
                match = System.Text.RegularExpressions.Regex.Match(script,
                    @"window\.PERSONAS\s*\[\s*['\x22][^'\x22]+['\x22]\s*\]\s*=\s*['\x22]([A-Za-z0-9+/=\r\n]+)['\x22]",
                    System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            }
            if (!match.Success)
                throw new InvalidDataException("This .js file does not contain a supported embedded GLB. Expected a GLB data URL or a GFD Studio window.PERSONAS entry.");
            byte[] glb;
            try { glb = Convert.FromBase64String(match.Groups[1].Value); }
            catch (FormatException ex) { throw new InvalidDataException("The embedded GLB data in the .js file is invalid.", ex); }
            if (glb.Length < 12 || System.Text.Encoding.ASCII.GetString(glb, 0, 4) != "glTF")
                throw new InvalidDataException("The embedded data in the .js file is not a binary GLB.");
            string path = Path.Combine(Path.GetTempPath(), $"gfd-velvet-{Guid.NewGuid():N}.glb");
            File.WriteAllBytes(path, glb);
            return path;
        }

        private void RemoveSelected()
        {
            if (mObjects.SelectedItem is not Entry entry) return;
            int index = mObjects.SelectedIndex;
            mEntries.Remove(entry); mObjects.Items.Remove(entry);
            if (mObjects.Items.Count > 0) mObjects.SelectedIndex = Math.Min(index, mObjects.Items.Count - 1);
            RefreshPreview();
        }

        private void SelectEntry()
        {
            if (mObjects.SelectedItem is not Entry entry) { mAnimations.Items.Clear(); ModelViewControl.Instance.SetSceneCameraFocusTarget(null); return; }
            ModelViewControl.Instance.SetSceneCameraFocusTarget(entry.Name);
            mUpdating = true;
            var values = new[] { entry.Position, entry.RotationDegrees, entry.Scale };
            for (int row = 0; row < 3; row++)
            {
                var components = new[] { values[row].X, values[row].Y, values[row].Z };
                for (int col = 0; col < 3; col++) mTransform[row, col].Value = (decimal)components[col];
            }
            mVisible.Checked = entry.Visible;
            mUpdating = false;
            RefreshAnimationList(entry);
        }

        private void RefreshAnimationList(Entry entry)
        {
            mUpdating = true; mAnimations.Items.Clear(); mAnimations.Items.Add("(Default pose)");
            foreach (var animation in entry.Animations) mAnimations.Items.Add(animation.Name);
            mExpressions.Items.Clear(); mExpressions.Items.Add("(Sem expressão)");
            foreach (var animation in entry.Animations.Where(x => x.Animation?.Controllers?.Any(c => c.TargetKind == TargetKind.Morph) == true)) mExpressions.Items.Add(animation.Name);
            int selected = string.IsNullOrEmpty(entry.AnimationName) ? 0 : Math.Max(0, entry.Animations.FindIndex(x => x.Name == entry.AnimationName) + 1);
            mAnimations.SelectedIndex = selected;
            int expression = string.IsNullOrEmpty(entry.AnimationName) ? 0 : Math.Max(0, mExpressions.Items.IndexOf(entry.AnimationName));
            mExpressions.SelectedIndex = expression;
            if (selected > 0)
            {
                var clip = entry.Animations[selected - 1].Animation;
                decimal duration = clip == null ? 0 : (decimal)Math.Max(0, clip.Duration);
                mAnimationTime.Maximum = Math.Max(1, duration);
                mAnimationTime.Value = Math.Min(mAnimationTime.Maximum, mAnimationTime.Value);
            }
            mUpdating = false;
        }

        private void ApplyTransform()
        {
            if (mUpdating || mObjects.SelectedItem is not Entry entry) return;
            entry.Position = ReadVector(0); entry.RotationDegrees = ReadVector(1); entry.Scale = ReadVector(2);
            RefreshPreview();
        }

        private void OnSceneObjectMoved(string name, Vector3 position)
        {
            if (IsDisposed) return;
            void update()
            {
                var entry = mEntries.FirstOrDefault(x => string.Equals(x.Name, name, StringComparison.OrdinalIgnoreCase));
                if (entry == null) return;
                entry.Position = position;
                if (mObjects.SelectedItem != entry) return;
                mUpdating = true;
                mTransform[0, 0].Value = ClampToControl(mTransform[0, 0], (decimal)position.X);
                mTransform[0, 1].Value = ClampToControl(mTransform[0, 1], (decimal)position.Y);
                mTransform[0, 2].Value = ClampToControl(mTransform[0, 2], (decimal)position.Z);
                mUpdating = false;
            }
            if (InvokeRequired) BeginInvoke((Action)update); else update();
        }

        private Vector3 ReadVector(int row) => new Vector3((float)mTransform[row, 0].Value, (float)mTransform[row, 1].Value, (float)mTransform[row, 2].Value);

        private void ApplyAnimation()
        {
            if (mUpdating || mObjects.SelectedItem is not Entry entry || mAnimations.SelectedIndex < 0) return;
            entry.AnimationName = mAnimations.SelectedIndex == 0 ? null : entry.Animations[mAnimations.SelectedIndex - 1].Name;
            RefreshPreview();
            if (entry.AnimationName != null) ModelViewControl.Instance.AnimationPlayback = AnimationPlaybackState.Playing;
        }

        private void ApplyExpression()
        {
            if (mUpdating || mObjects.SelectedItem is not Entry entry || mExpressions.SelectedIndex < 0) return;
            entry.AnimationName = mExpressions.SelectedIndex == 0 ? null : mExpressions.SelectedItem?.ToString();
            mUpdating = true;
            int animationIndex = string.IsNullOrEmpty(entry.AnimationName) ? 0 : entry.Animations.FindIndex(x => x.Name == entry.AnimationName) + 1;
            mAnimations.SelectedIndex = animationIndex;
            mUpdating = false;
            RefreshPreview();
            if (entry.AnimationName != null) ModelViewControl.Instance.AnimationPlayback = AnimationPlaybackState.Playing;
        }

        private void RefreshPreview()
        {
            PreviewChanged?.Invoke(this, EventArgs.Empty);
            SyncCameraControls();
        }

        private void SyncCameraControls()
        {
            if (mCameraPosition[0] == null) return;
            var camera = ModelViewControl.Instance.GetSceneCamera(); mUpdating = true;
            SetVectorControls(mCameraPosition, camera.Position); SetVectorControls(mCameraTarget, camera.Target);
            mCameraFov.Value = ClampToControl(mCameraFov, (decimal)camera.FieldOfView); mUpdating = false;
        }

        private void SetAnimationTime(double time)
        {
            mUpdating = true;
            mAnimationTime.Value = ClampToControl(mAnimationTime, (decimal)Math.Max(0, time));
            mUpdating = false;
        }

        public void ActivatePreview() { RefreshPreview(); ApplyLighting(); }

        public IReadOnlyList<ScenePreviewItem> GetPreviewItems()
        {
            return mEntries.Select(entry => new ScenePreviewItem
            {
                Name = entry.Name, ModelPack = entry.Pack, Position = entry.Position,
                Rotation = entry.RotationDegrees * (MathF.PI / 180f), Scale = entry.Scale, Visible = entry.Visible,
                Animation = entry.AnimationName == null ? null : entry.Animations.FirstOrDefault(x => x.Name == entry.AnimationName)?.Animation
            }).ToList();
        }

        public SceneLightingSettings GetLightingSettings() => mLighting;

        private void ExportScene()
        {
            if (mEntries.Count == 0) { MessageBox.Show(this, "Add at least one model before exporting.", "Velvet Room"); return; }
            using var dialog = new FolderBrowserDialog { Description = "Choose an output folder for velvet/scene.js, asset modules, and GFD sidecars." };
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            try
            {
                var sources = mEntries.Select(entry =>
                {
                    var source = new VelvetRoomSceneSource
                    {
                        Name = entry.Name, ModelPack = entry.Pack, Position = entry.Position,
                        RotationDegrees = entry.RotationDegrees, Scale = entry.Scale,
                        Visible = entry.Visible, AnimationName = entry.AnimationName,
                        AnimationLoop = mAnimationLoop.Checked, AnimationSpeed = (float)mAnimationSpeed.Value
                    };
                    source.Animations.AddRange(entry.Animations);
                    return source;
                });
                var camera = ModelViewControl.Instance.GetSceneCamera();
                string scenePath = VelvetRoomSceneExporter.Export(mSceneName.Text, sources, dialog.SelectedPath,
                    mLighting, camera.FieldOfView, camera.Position, camera.Target,
                    ModelViewControl.Instance.ClientSize.Width, ModelViewControl.Instance.ClientSize.Height);
                MessageBox.Show(this, "Scene exported for Persona Navigator:\n" + scenePath +
                    "\nRender comparison report:\n" + Path.Combine(Path.GetDirectoryName(scenePath), "render_diagnostics.json"),
                    "Velvet Room", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex) { MessageBox.Show(this, "Scene export failed: " + ex.Message, "Velvet Room", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }
    }
}
