using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Text.Json;
using System.Windows.Forms;
using GFDLibrary;
using GFDLibrary.Animations;
using GFDLibrary.Conversion;
using GFDLibrary.Conversion.AssimpNet;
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
        private readonly NumericUpDown mAnimationSpeed = new NumericUpDown();
        private readonly NumericUpDown mAnimationTime = new NumericUpDown();
        private readonly CheckBox mAnimationLoop = new CheckBox();
        private readonly SceneLightingSettings mLighting = new SceneLightingSettings();
        private readonly ListBox mLightList = new ListBox();
        private readonly NumericUpDown mAmbientIntensity = new NumericUpDown();
        private readonly Button mAmbientColor = new Button();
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
                var input = new NumericUpDown { Dock = DockStyle.Fill, DecimalPlaces = r == 2 ? 3 : 2, Minimum = -1000000, Maximum = 1000000, Increment = r == 2 ? 0.1m : 1m };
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
            cameraPanel.Controls.Add(Button("Enquadrar cena (Space)", (_, _) => ModelViewControl.Instance.FrameScene()), 0, 4);
            cameraPanel.Controls.Add(new Label { Text = "Predefinições reutilizáveis", AutoSize = true }, 0, 5);
            mCameraPresets.DropDownStyle = ComboBoxStyle.DropDownList; mCameraPresets.Width = 170; cameraPanel.Controls.Add(mCameraPresets, 1, 5);
            mCameraPresetName.Width = 130; mCameraPresetName.PlaceholderText = "Nome do ângulo"; cameraPanel.Controls.Add(mCameraPresetName, 2, 5);
            cameraPanel.Controls.Add(Button("Salvar ângulo", (_, _) => SaveCameraPreset()), 3, 5);
            cameraPanel.Controls.Add(Button("Carregar", (_, _) => LoadCameraPreset()), 1, 6);
            cameraPanel.Controls.Add(Button("Excluir", (_, _) => DeleteCameraPreset()), 2, 6);
            cameraPanel.Controls.Add(new Label { Text = "WASD/setas avançam, Q/E sobe e desce • esquerdo orbita • direito desloca", AutoSize = true }, 0, 7); cameraPanel.SetColumnSpan(cameraPanel.GetControlFromPosition(0, 7), 4);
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
            mAmbientIntensity.ValueChanged += (_, _) => { mLighting.AmbientIntensity = (float)mAmbientIntensity.Value; ApplyLighting(); };
            left.Controls.Add(mAmbientColor); left.Controls.Add(mAmbientIntensity);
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
            using var dialog = new OpenFileDialog { Title = "Open a Velvet Room scene", Filter = "Scene files (*.json)|*.json", CheckFileExists = true };
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            AppDiagnostics.SetStage($"Opening Velvet Room scene: {dialog.FileName}");
            try
            {
                AppDiagnostics.SetStage("Parsing scene JSON");
                using var json = JsonDocument.Parse(File.ReadAllText(dialog.FileName));
                var root = json.RootElement;
                if (root.GetProperty("format").GetString() != "gfd-velvet-scene" || root.GetProperty("version").GetInt32() != 1)
                    throw new InvalidDataException("Unsupported scene format or version.");
                var baseDirectory = Path.GetDirectoryName(Path.GetFullPath(dialog.FileName));
                var assets = root.GetProperty("assets").EnumerateArray().ToDictionary(
                    x => x.GetProperty("id").GetString(), x => x.GetProperty("uri").GetString());
                var loaded = new List<Entry>();
                AppDiagnostics.Write("SCENE", $"Scene '{dialog.FileName}' declares {assets.Count} assets and {root.GetProperty("objects").GetArrayLength()} objects.");
                foreach (var item in root.GetProperty("objects").EnumerateArray())
                {
                    string objectName = item.TryGetProperty("name", out var objectNameValue) ? objectNameValue.GetString() : "unnamed";
                    string assetId = item.GetProperty("asset").GetString();
                    if (!assets.TryGetValue(assetId, out var uri)) throw new InvalidDataException($"Scene asset '{assetId}' is missing.");
                    string assetPath = Path.GetFullPath(Path.Combine(baseDirectory, uri.Replace('/', Path.DirectorySeparatorChar)));
                    if (!assetPath.StartsWith(baseDirectory + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                        throw new InvalidDataException("An asset path points outside the scene folder.");
                    if (!File.Exists(assetPath)) throw new FileNotFoundException("Scene asset was not found.", assetPath);
                    AppDiagnostics.SetStage($"Converting scene object '{objectName}' from '{assetPath}'");
                    var imported = ModelConverterUtility.ConvertAssimpModelForScene(assetPath);
                    var pack = imported.ModelPack;
                    if (pack?.Model == null) throw new InvalidDataException($"Could not convert scene asset '{uri}'.");
                    AppDiagnostics.Write("SCENE", $"Converted '{objectName}' successfully; model version 0x{pack.Version:X8}.");
                    AppDiagnostics.SetStage($"Reading embedded animations for '{objectName}' from the imported Assimp scene");
                    var sceneAnimations = AssimpNetAnimationConverter.ConvertAllFromAssimpScene(imported.AssimpScene,
                        new AnimationConverterOptions { Version = pack.Version });
                    AppDiagnostics.Write("SCENE", $"Read {sceneAnimations.Count} animation clips for '{objectName}'.");
                    var entry = new Entry
                    {
                        Name = item.GetProperty("name").GetString(), Pack = pack, SourcePath = assetPath,
                        Position = ReadVector3(item.GetProperty("position")),
                        RotationDegrees = ReadVector3(item.GetProperty("rotation")) * (180f / MathF.PI),
                        Scale = ReadVector3(item.GetProperty("scale")),
                        Visible = !item.TryGetProperty("visible", out var visible) || visible.GetBoolean()
                    };
                    foreach (var animation in sceneAnimations)
                        entry.Animations.Add(new GlbAnimationSource { Name = animation.Name, Animation = animation.Animation });
                    if (item.TryGetProperty("animation", out var selectedAnimation) && selectedAnimation.ValueKind == JsonValueKind.Object &&
                        selectedAnimation.TryGetProperty("clip", out var clip))
                        entry.AnimationName = clip.GetString();
                    AppDiagnostics.SetStage($"Releasing temporary Assimp data for '{objectName}' before the next asset");
                    long workingSetMb = Environment.WorkingSet / (1024 * 1024);
                    imported.AssimpScene = null;
                    GC.Collect();
                    GC.WaitForPendingFinalizers();
                    GC.Collect();
                    AppDiagnostics.Write("SCENE MEMORY", $"Released Assimp scene for '{objectName}'. Process working set after collection: {Environment.WorkingSet / (1024 * 1024)} MB (before: {workingSetMb} MB).");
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
                if (mObjects.Items.Count > 0) mObjects.SelectedIndex = 0;
                AppDiagnostics.SetStage("Loading imported objects into the Velvet Room viewport");
                RefreshPreview();
                if (root.TryGetProperty("camera", out var savedCamera) && savedCamera.TryGetProperty("position", out var savedPosition) && savedCamera.TryGetProperty("target", out var savedTarget))
                {
                    var position = ReadVector3(savedPosition); var target = ReadVector3(savedTarget);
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

        private static Vector3 ReadVector3(JsonElement value)
        {
            var items = value.EnumerateArray().Select(x => x.GetSingle()).ToArray();
            if (items.Length != 3) throw new InvalidDataException("A scene vector must contain three numbers.");
            return new Vector3(items[0], items[1], items[2]);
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
            if (mObjects.SelectedItem is not Entry entry) { mAnimations.Items.Clear(); return; }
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
            using var dialog = new FolderBrowserDialog { Description = "Choose an empty or existing folder for the scene.json and GLB assets." };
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
                    mLighting, camera.FieldOfView, camera.Position, camera.Target);
                MessageBox.Show(this, "Scene exported for Persona Navigator:\n" + scenePath, "Velvet Room", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex) { MessageBox.Show(this, "Scene export failed: " + ex.Message, "Velvet Room", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }
    }
}
