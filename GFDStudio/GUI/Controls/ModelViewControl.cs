using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Windows.Forms;
using GFDLibrary;
using GFDLibrary.Common;
using GFDLibrary.Textures;
using OpenTK;
using OpenTK.Graphics.OpenGL;
using GFDLibrary.Animations;
using GFDLibrary.Models;
using GFDLibrary.Rendering.OpenGL;
using GFDStudio.DataManagement;
using GFDStudio.IO;
using Color = System.Drawing.Color;
using Quaternion = OpenTK.Quaternion;
using Vector3 = OpenTK.Vector3;
using Vector4 = OpenTK.Vector4;
using OpenTK.Graphics;
using OpenTK.Input;
using Key = OpenTK.Input.Key;
using GFDLibrary.Materials;
using GFDLibrary.Shaders;

namespace GFDStudio.GUI.Controls
{
    public partial class ModelViewControl : GLControl
    {
        private static ModelViewControl sInstance;

        public static ModelViewControl Instance => sInstance ?? ( sInstance = new ModelViewControl() );

        
        private ShaderRegistry mShaderRegistry;
        private GLPerspectiveCamera mCamera;
        private readonly bool mCanRender = true;
        private Point mLastMouseLocation;
        private Vector3 mRaypickStart;
        private Vector3 mRaypickEnd;

        // Grid
        private int mGridVertexArrayID;
        private GLBuffer<Vector3> mGridVertexBuffer;
        private int mGridSize = 96;
        private int mGridSpacing = 16;
        private float mGridMinZ;
        public Vector4 GridLineColor = new Vector4( 50.15f, 50.15f, 50.15f, 1f );
        public Color ClearColor = System.Drawing.Color.FromArgb( 60, 63, 65 );

        // Primitives
        private PrimitiveMesh mCameraPrimitive;
        private PrimitiveMesh mLightPrimitive;
        private PrimitiveMesh mEplPrimitive;

        // Model
        private GLModel mModel;
        private bool mIsModelLoaded;
        private bool mSceneMode;
        private readonly List<(GLModel Model, ScenePreviewItem Item)> mSceneModels = new List<(GLModel, ScenePreviewItem)>();
        private readonly HashSet<GLModel> mSceneRenderFailures = new HashSet<GLModel>();
        private bool mSceneFirstRenderPending;
        private float mSceneCameraMoveSpeed = 1f;
        private float mSceneCameraSensitivity = 1f;
        private bool mSceneCameraInvertY;
        private bool mSceneCameraWheelFov;
        private string mSceneCameraFocusTarget;
        private bool mSceneObjectMoveMode;
        private char? mSceneMoveAxis;
        private float mSceneAnimationSpeed = 1f;
        private bool mSceneAnimationLoop = true;
        private SceneLightingSettings mSceneLighting = new SceneLightingSettings();
        private bool mIsFieldModel;
        private Archive mFieldTextures;
        private Mesh mSelectedMesh;
        private Material mSelectedMaterial;

        // Animation
        private Stopwatch mTimeCounter;
        private double mLastTime;
        private Timer mUpdateTimer;
        private AnimationPlaybackState mAnimationPlayback = AnimationPlaybackState.Stopped;
        private double mAnimationTime;

        public Animation Animation { get; private set; }

        public bool IsAnimationLoaded => Animation != null;

        public AnimationPlaybackState AnimationPlayback
        {
            get => mAnimationPlayback;
            set
            {
                if ( mAnimationPlayback == value || !IsAnimationLoaded )
                    return;

                mAnimationPlayback = value;

                switch ( AnimationPlayback )
                {
                    case AnimationPlaybackState.Stopped:
                        AnimationTime = 0;
                        mModel?.UnloadAnimation();
                        break;
                    case AnimationPlaybackState.Paused:
                        break;
                    case AnimationPlaybackState.Playing:
                        if ( mModel?.Animation == null && IsAnimationLoaded )
                            mModel?.LoadAnimation( Animation );
                        break;
                }

                AnimationPlaybackStateChanged?.Invoke( this, mAnimationPlayback );
            }
        }


        public double AnimationTime
        {
            get => mAnimationTime;
            set
            {
                mAnimationTime = value;
                AnimationTimeChanged?.Invoke( this, mAnimationTime );
            }
        }

        // Events
        public event EventHandler<Animation> AnimationLoaded;
        public event EventHandler<AnimationPlaybackState> AnimationPlaybackStateChanged;
        public event EventHandler<double> AnimationTimeChanged;
        public event EventHandler SceneCameraChanged;
        public event Action<string, System.Numerics.Vector3> SceneObjectMoved;

        private ModelViewControl() : base(
            new GraphicsMode( 32, 24, 0, 4 ),
            3,
            3,
#if GL_DEBUG
            GraphicsContextFlags.Debug | GraphicsContextFlags.ForwardCompatible )
#else
            GraphicsContextFlags.ForwardCompatible )
#endif
        {
            TabStop = true;
            InitializeComponent();

            // make the control fill up the space of the parent cotnrol
            Dock = DockStyle.Fill;

            // required to use GL in the context of this control
            MakeCurrent();
            LogGLInfo();

            if ( !InitializeShaders() )
            {
                Visible = false;
                mCanRender = false;
            }
            else
            {
                InitializeGLRenderState();
            }

            CreateGrid();
            LoadPrimitives();
        }

        private void CreateGrid()
        {
            // thanks Skyth
            var vertices = new List<Vector3>();
            for ( int i = -mGridSize; i <= mGridSize; i += mGridSpacing )
            {
                vertices.Add( new Vector3( i, 0, -mGridSize ) );
                vertices.Add( new Vector3( i, 0, mGridSize ) );
                vertices.Add( new Vector3( -mGridSize, 0, i ) );
                vertices.Add( new Vector3( mGridSize, 0, i ) );
            }

            mGridMinZ = (int)vertices.Min( x => x.Z );
            mGridVertexArrayID = GL.GenVertexArray();
            GL.BindVertexArray( mGridVertexArrayID );

            mGridVertexBuffer = new GLBuffer<Vector3>( BufferTarget.ArrayBuffer, vertices.ToArray() );

            GL.VertexAttribPointer( 0, 3, VertexAttribPointerType.Float, false, mGridVertexBuffer.Stride, 0 );
            GL.EnableVertexAttribArray( 0 );
        }

        private void LoadPrimitives()
        {
            mCameraPrimitive = new PrimitiveMesh( "primitives/camera.obj" );
            mLightPrimitive = new PrimitiveMesh( "primitives/light.obj" );
            mEplPrimitive = new PrimitiveMesh( "primitives/epl.obj" );
        }

        private void DrawLine( Vector3 start, Vector3 end, Vector4 color )
        {
            var lineShaderProgram = mShaderRegistry.mLineShader.Id;

            // Line vertices
            float[] vertices = {
                start.X, start.Y, start.Z,
                end.X, end.Y, end.Z
            };

            // Create and bind VAO
            int vao = GL.GenVertexArray();
            GL.BindVertexArray( vao );

            // Create, bind, and fill VBO with vertices
            int vbo = GL.GenBuffer();
            GL.BindBuffer( BufferTarget.ArrayBuffer, vbo );
            GL.BufferData( BufferTarget.ArrayBuffer, vertices.Length * sizeof( float ), vertices, BufferUsageHint.StaticDraw );

            // Enable the shader program and set uniforms
            GL.UseProgram( lineShaderProgram );

            // Set line color uniform
            int lineColorLocation = GL.GetUniformLocation( lineShaderProgram, "uColor" );
            GL.Uniform4( lineColorLocation, color );

            var view = mCamera.View;
            int viewLoc = GL.GetUniformLocation( lineShaderProgram, "uView" );
            GL.UniformMatrix4( viewLoc, false, ref view );

            var projection = mCamera.Projection;
            int projLoc = GL.GetUniformLocation( lineShaderProgram, "uProjection" );
            GL.UniformMatrix4( projLoc, false, ref projection );

            // Define vertex layout
            GL.EnableVertexAttribArray( 0 );
            GL.VertexAttribPointer( 0, 3, VertexAttribPointerType.Float, false, 3 * sizeof( float ), 0 );

            // Draw the line
            GL.DrawArrays( PrimitiveType.Lines, 0, 2 );

            // Clean up
            GL.DisableVertexAttribArray( 0 );
            GL.BindBuffer( BufferTarget.ArrayBuffer, 0 );
            GL.DeleteBuffer( vbo );
            GL.BindVertexArray( 0 );
            GL.DeleteVertexArray( vao );
            GL.UseProgram( 0 );
        }

        //public readonly struct GLVertexArrayHelper : IDisposable
        //{
        //    struct BindHelper : IDisposable
        //    {
        //        public readonly void Dispose()
        //        {
        //            GL.BindVertexArray( 0 );
        //        }
        //    }

        //    public readonly int Id;

        //    public GLVertexArrayHelper()
        //    {
        //        Id = GL.GenVertexArray();
        //    }

        //    public readonly IDisposable Bind()
        //    {
        //        GL.BindVertexArray( Id );
        //        return new BindHelper();
        //    }

        //    public readonly void Dispose()
        //    {
        //        GL.DeleteVertexArray( Id );
        //    }
        //}

        //public readonly struct GLBufferHelper : IDisposable
        //{
        //    readonly struct BindHelper : IDisposable
        //    {
        //        private readonly BufferTarget _target;

        //        public BindHelper(BufferTarget target)
        //        {
        //            _target = target;
        //        }

        //        public readonly void Dispose()
        //        {
        //            GL.BindBuffer( _target, 0 );
        //        }
        //    }

        //    public readonly int Id;

        //    public GLBufferHelper()
        //    {
        //        Id = GL.GenBuffer();
        //    }

        //    public readonly IDisposable BindBuffer(BufferTarget target)
        //    {
        //        GL.BindBuffer( target, Id );
        //        return new BindHelper();
        //    }

        //    public readonly void Dispose()
        //    {
        //        GL.DeleteVertexArray( Id );
        //    }
        //}

        private void DrawSphere( Vector3 center, float radius, int latitudeSegments = 20, int longitudeSegments = 20 )
        {
            List<float> vertices = new List<float>();
            List<int> indices = new List<int>();

            // Generate vertices
            for ( int lat = 0; lat <= latitudeSegments; lat++ )
            {
                float theta = lat * MathF.PI / latitudeSegments;
                float sinTheta = MathF.Sin( theta );
                float cosTheta = MathF.Cos( theta );

                for ( int lon = 0; lon <= longitudeSegments; lon++ )
                {
                    float phi = lon * 2 * MathF.PI / longitudeSegments;
                    float sinPhi = MathF.Sin( phi );
                    float cosPhi = MathF.Cos( phi );

                    Vector3 position = new Vector3(
                        center.X + radius * cosPhi * sinTheta,
                        center.Y + radius * cosTheta,
                        center.Z + radius * sinPhi * sinTheta
                    );

                    Vector3 normal = Vector3.Normalize( position - center );

                    // Add vertex position and normal
                    vertices.Add( position.X );
                    vertices.Add( position.Y );
                    vertices.Add( position.Z );
                    vertices.Add( normal.X );
                    vertices.Add( normal.Y );
                    vertices.Add( normal.Z );
                }
            }

            // Generate indices
            for ( int lat = 0; lat < latitudeSegments; lat++ )
            {
                for ( int lon = 0; lon < longitudeSegments; lon++ )
                {
                    int first = lat * ( longitudeSegments + 1 ) + lon;
                    int second = first + longitudeSegments + 1;

                    indices.Add( first );
                    indices.Add( second );
                    indices.Add( first + 1 );

                    indices.Add( second );
                    indices.Add( second + 1 );
                    indices.Add( first + 1 );
                }
            }

            // VAO
            var vao = GL.GenVertexArray();
            GL.BindVertexArray( vao );

            // VBO
            var vbo = GL.GenBuffer();
            GL.BindBuffer( BufferTarget.ArrayBuffer, vbo );
            GL.BufferData( BufferTarget.ArrayBuffer, vertices.Count * sizeof( float ), vertices.ToArray(), BufferUsageHint.StaticDraw );

            // EBO
            var ebo = GL.GenBuffer();
            GL.BindBuffer( BufferTarget.ElementArrayBuffer, ebo );
            GL.BufferData( BufferTarget.ElementArrayBuffer, indices.Count * sizeof( int ), indices.ToArray(), BufferUsageHint.StaticDraw );

            // Specify vertex attributes
            int stride = 6 * sizeof( float ); // 3 for position, 3 for normal
            GL.EnableVertexAttribArray( 0 );
            GL.VertexAttribPointer( 0, 3, VertexAttribPointerType.Float, false, stride, 0 );
            GL.EnableVertexAttribArray( 1 );
            GL.VertexAttribPointer( 1, 3, VertexAttribPointerType.Float, false, stride, 3 * sizeof( float ) );

            mShaderRegistry.mLineShader.Use();
            mShaderRegistry.mLineShader.SetUniform( "uView", mCamera.View );
            mShaderRegistry.mLineShader.SetUniform( "uProjection", mCamera.Projection );

            //GL.DrawArrays( PrimitiveType.Lines, 0, vertices.Count / 12 );
            GL.DrawElements( PrimitiveType.Triangles, indices.Count, DrawElementsType.UnsignedInt, 0 );

            // Clean up
            GL.UseProgram( 0 );
            GL.BindVertexArray( 0 );
            GL.DisableVertexAttribArray( 1 );
            GL.DisableVertexAttribArray( 0 );
            GL.BindBuffer( BufferTarget.ElementArrayBuffer, ebo );
            GL.BindBuffer( BufferTarget.ArrayBuffer, 0 );
            GL.BindVertexArray( 0 );
            GL.DeleteBuffer( ebo );
            GL.DeleteBuffer( vbo );
            GL.DeleteVertexArray( 0 );
        }

        /// <summary>
        /// Load a model for displaying in the control.
        /// </summary>
        /// <param name="modelPack"></param>
        public void LoadModel( ModelPack modelPack )
        {
            if ( !mCanRender || modelPack.Model == null )
                return;

            if ( mIsModelLoaded )
            {
                // Unload previously loaded model to free memory
                UnloadModel();
            }

            mSceneMode = false;
            mModel = CreateGLModel(modelPack);

            foreach ( var node in modelPack.Model.Nodes.Where( x => x.HasAttachments ) )
            {
                var glNode = mModel.Nodes.Find( x => x.Node == node );

                foreach ( var attachment in node.Attachments )
                {
                    switch ( attachment.Type )
                    {
                        case NodeAttachmentType.Camera:
                            glNode.Meshes.Add( mCameraPrimitive.Instantiate( true, false, PrimitiveMesh.DefaultColor ) );
                            break;

                        case NodeAttachmentType.Light:
                            glNode.Meshes.Add( mLightPrimitive.Instantiate( true, false, PrimitiveMesh.DefaultColor ) );
                            break;

                        case NodeAttachmentType.Epl:
                            glNode.Meshes.Add( mEplPrimitive.Instantiate( true, true, PrimitiveMesh.DefaultColor ) );
                            break;
                    }
                }
            }

            mIsModelLoaded = true;

            // Initialize camera
            InitializeCamera();

            if ( Animation != null )
            {
                // Apply previously loaded animation to new model
                LoadAnimation( Animation, AnimationPlayback != AnimationPlaybackState.Playing );
            }

            Invalidate();
        }

        public void LoadScene(IEnumerable<ScenePreviewItem> items)
        {
            if (!mCanRender) return;
            MakeCurrent();
            bool preserveCamera = mSceneMode && mCamera != null;
            var previousCameraPosition = mCamera?.Translation ?? Vector3.Zero;
            var previousCameraTarget = mCamera?.LookAtTarget;
            var previousCameraFov = mCamera?.FieldOfView ?? 45f;
            UnloadModel();
            mSceneRenderFailures.Clear();
            mSceneFirstRenderPending = true;
            mSceneMode = true;
            foreach (var item in items ?? Enumerable.Empty<ScenePreviewItem>())
            {
                if (item?.ModelPack?.Model == null) continue;
                var model = CreateGLModel(item.ModelPack);
                if (item.Animation != null) model.LoadAnimation(item.Animation);
                mSceneModels.Add((model, item));
                int meshCount = model.Nodes?.Sum(node => node.Meshes?.Count ?? 0) ?? 0;
                AppDiagnostics.Write("SCENE VIEWPORT", $"Created '{item.Name}': visible={item.Visible}, nodes={model.Nodes?.Count ?? 0}, meshes={meshCount}, position={item.Position}, scale={item.Scale}.");
            }
            mIsModelLoaded = mSceneModels.Count > 0;
            AnimationPlayback = AnimationPlaybackState.Stopped;
            Animation = mSceneModels.Select(x => x.Item.Animation).FirstOrDefault(x => x != null);
            AnimationTime = 0;
            if (Animation != null) AnimationLoaded?.Invoke(this, Animation);
            if (mIsModelLoaded)
            {
                InitializeCamera();
                if (preserveCamera && mCamera != null)
                {
                    mCamera.Translation = previousCameraPosition;
                    mCamera.LookAtTarget = previousCameraTarget;
                    mCamera.FieldOfView = previousCameraFov;
                }
            }
            Invalidate();
        }

        public void ClearScene()
        {
            if (!mCanRender) return;
            MakeCurrent();
            UnloadModel();
            AnimationPlayback = AnimationPlaybackState.Stopped;
            Animation = null;
            Invalidate();
        }

        public void SetSceneCameraFov(float fieldOfView)
        {
            if (mCamera == null) return;
            mCamera.FieldOfView = Math.Clamp(fieldOfView, 5f, 120f);
            Invalidate();
        }

        public void SetSceneCameraMoveSpeed(float speed) => mSceneCameraMoveSpeed = Math.Clamp(speed, 0.01f, 10000f);

        public void SetSceneCameraSensitivity(float sensitivity) => mSceneCameraSensitivity = Math.Clamp(sensitivity, 0.1f, 5f);

        public void SetSceneCameraInvertY(bool invert) => mSceneCameraInvertY = invert;

        public void SetSceneCameraWheelFov(bool useFieldOfView) => mSceneCameraWheelFov = useFieldOfView;

        public void SetSceneCameraFocusTarget(string name) => mSceneCameraFocusTarget = name;

        private (GLModel Model, ScenePreviewItem Item) SelectedSceneObject => mSceneModels.FirstOrDefault(x =>
            string.Equals(x.Item?.Name, mSceneCameraFocusTarget, StringComparison.OrdinalIgnoreCase));

        private void MoveSelectedSceneObject(System.Numerics.Vector3 delta)
        {
            var selected = SelectedSceneObject;
            if (selected.Item == null) return;
            selected.Item.Position += delta;
            SceneObjectMoved?.Invoke(selected.Item.Name, selected.Item.Position);
            Invalidate();
        }

        public void SetSceneCamera(Vector3 position, Vector3 target, float fieldOfView)
        {
            if (mCamera == null) return;
            var offset = position - target;
            if (offset.Length < 0.0001f) { offset = OpenTK.Vector3.UnitZ * 0.25f; position = target + offset; }
            mCamera.Translation = position;
            mCamera.LookAtTarget = target;
            mCamera.FieldOfView = Math.Clamp(fieldOfView, 5f, 120f);
            UpdateSceneCameraNearPlane();
            Invalidate();
            SceneCameraChanged?.Invoke(this, EventArgs.Empty);
        }

        private void UpdateSceneCameraNearPlane()
        {
            if (mCamera?.LookAtTarget is OpenTK.Vector3 target)
                mCamera.ZNear = Math.Clamp((mCamera.Translation - target).Length * 0.001f, 0.0001f, 1f);
        }

        public void FrameScene()
        {
            if (!mIsModelLoaded) return;
            InitializeCamera();
            UpdateSceneCameraNearPlane();
            Invalidate();
            SceneCameraChanged?.Invoke(this, EventArgs.Empty);
        }

        public bool FrameSceneObject(string name)
        {
            if (!mSceneMode || mCamera == null || string.IsNullOrWhiteSpace(name)) return false;
            var entry = mSceneModels.FirstOrDefault(x => string.Equals(x.Item?.Name, name, StringComparison.OrdinalIgnoreCase));
            if (entry.Item == null || entry.Model?.ModelPack?.Model == null) return false;

            var model = entry.Model.ModelPack.Model;
            var sphere = model.BoundingSphere ?? (model.BoundingBox.HasValue
                ? BoundingSphere.Calculate(model.BoundingBox.Value)
                : new BoundingSphere(System.Numerics.Vector3.Zero, 1f));
            var transform = System.Numerics.Matrix4x4.CreateScale(entry.Item.Scale) *
                            System.Numerics.Matrix4x4.CreateFromYawPitchRoll(entry.Item.Rotation.Y, entry.Item.Rotation.X, entry.Item.Rotation.Z);
            transform.Translation = entry.Item.Position;
            var center = System.Numerics.Vector3.Transform(sphere.Center, transform);
            float maxScale = Math.Max(Math.Abs(entry.Item.Scale.X), Math.Max(Math.Abs(entry.Item.Scale.Y), Math.Abs(entry.Item.Scale.Z)));
            float radius = Math.Max(sphere.Radius * maxScale, 0.05f);
            float fov = Math.Clamp(mCamera.FieldOfView, 5f, 120f);
            float distance = Math.Clamp(radius / MathF.Sin(MathHelper.DegreesToRadians(fov * 0.5f)) * 1.15f, 0.5f, 10000000f);
            var target = new Vector3(center.X, center.Y, center.Z);
            mCamera.LookAtTarget = target;
            mCamera.Translation = target + new Vector3(0, radius * 0.18f, distance);
            UpdateSceneCameraNearPlane();
            Invalidate();
            SceneCameraChanged?.Invoke(this, EventArgs.Empty);
            return true;
        }

        public void SetSceneAnimationSpeed(float speed) => mSceneAnimationSpeed = Math.Clamp(speed, 0.01f, 8f);

        public void SetSceneAnimationLoop(bool loop) => mSceneAnimationLoop = loop;

        public void SetSceneLighting(SceneLightingSettings settings)
        {
            mSceneLighting = settings ?? new SceneLightingSettings();
            Invalidate();
        }

        public (System.Numerics.Vector3 Position, System.Numerics.Vector3 Target, float FieldOfView) GetSceneCamera()
        {
            if (mCamera == null) return (new System.Numerics.Vector3(0, 300, 1400), new System.Numerics.Vector3(0, 300, 0), 45f);
            if (mCamera.LookAtTarget.HasValue)
                return (mCamera.Translation.ToNumerics(), mCamera.LookAtTarget.Value.ToNumerics(), mCamera.FieldOfView);
            if (!System.Numerics.Matrix4x4.Invert(mCamera.View.ToNumerics(), out var inverse))
                return (new System.Numerics.Vector3(0, 300, 1400), new System.Numerics.Vector3(0, 300, 0), mCamera.FieldOfView);
            var position = System.Numerics.Vector3.Transform(System.Numerics.Vector3.Zero, inverse);
            var forward = System.Numerics.Vector3.Normalize(System.Numerics.Vector3.TransformNormal(-System.Numerics.Vector3.UnitZ, inverse));
            return (position, position + forward * 500f, mCamera.FieldOfView);
        }

        private GLModel CreateGLModel(ModelPack modelPack)
        {
            return new GLModel(modelPack, (material, textureName) =>
            {
                if (string.IsNullOrWhiteSpace(textureName)) return null;
                if (mIsFieldModel && mFieldTextures != null && mFieldTextures.TryOpenFile(textureName, out var textureStream))
                {
                    using (textureStream) return new GLTexture(new FieldTexturePS3(textureStream));
                }
                if (modelPack.Textures != null && modelPack.Textures.TryGetTexture(textureName, out var texture))
                    return new GLTexture(texture);
                Trace.TraceWarning($"Texture '{textureName}' used by material '{material.Name}' is missing");
                return null;
            });
        }

        public void LoadAnimation( Animation animation, bool reset = true )
        {
            Animation = animation;
            mModel?.LoadAnimation( Animation );

            AnimationLoaded?.Invoke( this, animation );

            if ( reset )
            {
                AnimationTime = 0;
                AnimationPlayback = AnimationPlaybackState.Playing;
            }
        }

        /// <summary> 
        /// Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose( bool disposing )
        {
            if ( disposing )
            {
                components?.Dispose();

                mShaderRegistry.mDefaultShader?.Dispose();

                if ( mIsModelLoaded )
                    UnloadModel();
            }

            base.Dispose( disposing );
        }

        /// <summary>
        /// Executed during the initial load of the control.
        /// </summary>
        /// <param name="e"></param>
        protected override void OnLoad( EventArgs e )
        {
            base.OnLoad(e);
            mTimeCounter = new Stopwatch();
            mTimeCounter.Start();

            mUpdateTimer = new Timer();
            mUpdateTimer.Interval = (int)( ( 1f / 60f ) * 1000 );
            mUpdateTimer.Tick += ( o, s ) =>
            {
                if ( !mCanRender )
                    return;

                ExecuteTimedCallback( () =>
                {
                    bool animateSceneFog = mSceneMode && mSceneLighting.CustomCornerFogEnabled &&
                        mSceneLighting.CustomCornerFogMotionEnabled && mSceneLighting.CustomCornerFogMotionSpeed > 0f;
                    if ( AnimationPlayback == AnimationPlaybackState.Playing || animateSceneFog )
                        Invalidate();
                } );
            };
            mUpdateTimer.Start();
        }

        private void ExecuteTimedCallback( Action action )
        {
            // Update timings
            var curTime = mTimeCounter.Elapsed.TotalSeconds;
            var deltaTime = curTime - mLastTime;

            if ( AnimationPlayback == AnimationPlaybackState.Playing )
            {
                var nextAnimationTime = AnimationTime + ( deltaTime * Animation.Speed.GetValueOrDefault( 1f ) * mSceneAnimationSpeed );
                if (nextAnimationTime >= Animation.Duration)
                {
                    if (mSceneAnimationLoop)
                        AnimationTime = Animation.Duration > 0 ? nextAnimationTime % Animation.Duration : 0;
                    else
                    {
                        AnimationTime = Animation.Duration;
                        AnimationPlayback = AnimationPlaybackState.Paused;
                    }
                }
                else AnimationTime = nextAnimationTime;
            }

            action();

            // Remember current time
            mLastTime = curTime;
        }

        /// <summary>
        /// Executed when a frame is rendered.
        /// </summary>
        /// <param name="e"></param>
        protected override void OnPaint( PaintEventArgs e )
        {
            if ( !mCanRender || mCamera == null )
                return;

            ExecuteTimedCallback( () =>
            {
                bool isFirstSceneFrame = mSceneMode && mSceneFirstRenderPending;
                if (isFirstSceneFrame) AppDiagnostics.SetStage("Starting the first Velvet Room OpenGL frame");
                if (mSceneMode && mSceneLighting.ApplyEnvironmentClearColor && !string.IsNullOrWhiteSpace(mSceneLighting.EnvironmentSource))
                    GL.ClearColor(mSceneLighting.EnvironmentClearColor.X, mSceneLighting.EnvironmentClearColor.Y, mSceneLighting.EnvironmentClearColor.Z, mSceneLighting.EnvironmentClearColor.W);
                else
                    GL.ClearColor(ClearColor);
                // clear the buffers
                GL.Clear( ClearBufferMask.ColorBufferBit | ClearBufferMask.DepthBufferBit );

                DrawGrid( mCamera.View, mCamera.Projection );

                if (mSceneMode)
                {
                    var lights = mSceneLighting.Lights.Where(x => x.Enabled).ToList();
                    float lightTime = (float)(Environment.TickCount64 / 1000.0);
                    float pulse = lights.Where(x => x.Dynamic).Sum(x => MathF.Sin(lightTime * x.PulseSpeed * MathF.Tau) * x.PulseAmount);
                    float lightScale = lights.Count == 0 ? 0f : Math.Max(0f, lights.Average(x => x.Intensity + (x.Dynamic ? pulse : 0f)));
                    var diffuse = lights.Count == 0 ? System.Numerics.Vector3.Zero : lights.Aggregate(System.Numerics.Vector3.Zero, (sum, light) => sum + light.Color * Math.Max(0f, light.Intensity + (light.Dynamic ? pulse : 0f))) / lights.Count;
                    var directionVector = lights.Count == 0 ? System.Numerics.Vector3.Zero :
                        lights.Aggregate(System.Numerics.Vector3.Zero, (sum, light) => sum + (light.Position - light.Target) * Math.Max(0.001f, light.Intensity));
                    var direction = directionVector.LengthSquared() < 0.0001f ? System.Numerics.Vector3.Normalize(new System.Numerics.Vector3(1, 1, 1)) : System.Numerics.Vector3.Normalize(directionVector);
                    if (isFirstSceneFrame)
                    {
                        AppDiagnostics.Write("SCENE RENDER PROFILE", JsonSerializer.Serialize(new
                        {
                            renderer = "GFD Studio OpenGL",
                            viewport = new { width = ClientSize.Width, height = ClientSize.Height },
                            camera = new
                            {
                                position = new[] { mCamera.Translation.X, mCamera.Translation.Y, mCamera.Translation.Z },
                                target = mCamera.LookAtTarget.HasValue
                                    ? new[] { mCamera.LookAtTarget.Value.X, mCamera.LookAtTarget.Value.Y, mCamera.LookAtTarget.Value.Z }
                                    : null,
                                fov = mCamera.FieldOfView
                            },
                            sceneLighting = new
                            {
                                ambientColor = new[] { mSceneLighting.AmbientColor.X, mSceneLighting.AmbientColor.Y, mSceneLighting.AmbientColor.Z },
                                ambientIntensity = mSceneLighting.AmbientIntensity,
                                lights = lights.Select(light => new
                                {
                                    light.Name, light.Type, light.Enabled, light.Dynamic,
                                    color = new[] { light.Color.X, light.Color.Y, light.Color.Z },
                                    light.Intensity,
                                    position = new[] { light.Position.X, light.Position.Y, light.Position.Z },
                                    target = new[] { light.Target.X, light.Target.Y, light.Target.Z },
                                    light.Range, light.Decay, light.SpotAngle, light.Penumbra
                                }).ToArray(),
                                previewDiffuseScale = lightScale,
                                previewDiffuseColor = new[] { diffuse.X, diffuse.Y, diffuse.Z },
                                previewDiffuseDirection = new[] { direction.X, direction.Y, direction.Z },
                                environmentSource = mSceneLighting.EnvironmentSource,
                                hasCharacterLighting = mSceneLighting.EnvironmentHasCharacterLighting,
                                characterAmbient = new[] { mSceneLighting.EnvironmentCharacterAmbient.X, mSceneLighting.EnvironmentCharacterAmbient.Y, mSceneLighting.EnvironmentCharacterAmbient.Z },
                                characterDiffuse = new[] { mSceneLighting.EnvironmentCharacterDiffuse.X, mSceneLighting.EnvironmentCharacterDiffuse.Y, mSceneLighting.EnvironmentCharacterDiffuse.Z },
                                characterLightDirection = new[] { mSceneLighting.EnvironmentCharacterLightDirection.X, mSceneLighting.EnvironmentCharacterLightDirection.Y, mSceneLighting.EnvironmentCharacterLightDirection.Z }
                            }
                        }));
                    }
                    foreach (var entry in mSceneModels)
                    {
                        if (!entry.Item.Visible || mSceneRenderFailures.Contains(entry.Model)) continue;
                        bool useCharacterLighting = mSceneLighting.EnvironmentHasCharacterLighting &&
                            entry.Item.Name != null && entry.Item.Name.Length > 1 &&
                            char.ToUpperInvariant(entry.Item.Name[0]) == 'C' && char.IsDigit(entry.Item.Name[1]);
                        var transform = System.Numerics.Matrix4x4.CreateScale(entry.Item.Scale) *
                                        System.Numerics.Matrix4x4.CreateFromYawPitchRoll(entry.Item.Rotation.Y, entry.Item.Rotation.X, entry.Item.Rotation.Z);
                        transform.Translation = entry.Item.Position;
                        try
                        {
                            if (isFirstSceneFrame)
                            {
                                int meshCount = entry.Model.Nodes?.Sum(node => node.Meshes?.Count ?? 0) ?? 0;
                                AppDiagnostics.Write("SCENE OBJECT PROFILE", JsonSerializer.Serialize(new
                                {
                                    name = entry.Item.Name,
                                    visible = entry.Item.Visible,
                                    meshCount,
                                    lightingMode = useCharacterLighting ? "environment-character" : "scene",
                                    ambient = useCharacterLighting
                                        ? new[] { mSceneLighting.EnvironmentCharacterAmbient.X * mSceneLighting.AmbientIntensity, mSceneLighting.EnvironmentCharacterAmbient.Y * mSceneLighting.AmbientIntensity, mSceneLighting.EnvironmentCharacterAmbient.Z * mSceneLighting.AmbientIntensity }
                                        : new[] { mSceneLighting.AmbientColor.X * mSceneLighting.AmbientIntensity, mSceneLighting.AmbientColor.Y * mSceneLighting.AmbientIntensity, mSceneLighting.AmbientColor.Z * mSceneLighting.AmbientIntensity },
                                    diffuse = useCharacterLighting
                                        ? new[] { mSceneLighting.EnvironmentCharacterDiffuse.X, mSceneLighting.EnvironmentCharacterDiffuse.Y, mSceneLighting.EnvironmentCharacterDiffuse.Z }
                                        : new[] { diffuse.X * lightScale, diffuse.Y * lightScale, diffuse.Z * lightScale },
                                    direction = useCharacterLighting
                                        ? new[] { mSceneLighting.EnvironmentCharacterLightDirection.X, mSceneLighting.EnvironmentCharacterLightDirection.Y, mSceneLighting.EnvironmentCharacterLightDirection.Z }
                                        : new[] { direction.X, direction.Y, direction.Z },
                                    transform = new
                                    {
                                        position = new[] { entry.Item.Position.X, entry.Item.Position.Y, entry.Item.Position.Z },
                                        rotation = new[] { entry.Item.Rotation.X, entry.Item.Rotation.Y, entry.Item.Rotation.Z },
                                        scale = new[] { entry.Item.Scale.X, entry.Item.Scale.Y, entry.Item.Scale.Z }
                                    },
                                    animationTime = AnimationTime
                                }));
                            }
                            entry.Model.Draw(new DrawContext
                            {
                                ShaderRegistry = mShaderRegistry,
                                Camera = mCamera,
                                AnimationTime = AnimationTime,
                                ModelTransform = transform,
                                SceneAmbientColor = (useCharacterLighting ? mSceneLighting.EnvironmentCharacterAmbient : mSceneLighting.AmbientColor) * mSceneLighting.AmbientIntensity,
                                SceneDiffuseColor = useCharacterLighting ? mSceneLighting.EnvironmentCharacterDiffuse : diffuse * lightScale,
                                SceneLightDirection = useCharacterLighting ? mSceneLighting.EnvironmentCharacterLightDirection : direction,
                                EnvironmentFogEnabled = !string.IsNullOrWhiteSpace(mSceneLighting.EnvironmentSource) && mSceneLighting.EnvironmentFogEnabled,
                                EnvironmentFogStart = mSceneLighting.EnvironmentFogStart,
                                EnvironmentFogEnd = mSceneLighting.EnvironmentFogEnd,
                                EnvironmentFogColor = mSceneLighting.EnvironmentFogColor,
                                EnvironmentFogOpacity = mSceneLighting.EnvironmentFogOpacity * mSceneLighting.EnvironmentFogStrength,
                                EnvironmentFloorFogEnabled = !string.IsNullOrWhiteSpace(mSceneLighting.EnvironmentSource) && mSceneLighting.EnvironmentFloorFogEnabled,
                                EnvironmentFloorFogStart = mSceneLighting.EnvironmentFloorFogStart,
                                EnvironmentFloorFogEnd = mSceneLighting.EnvironmentFloorFogEnd,
                                EnvironmentFloorFogColor = mSceneLighting.EnvironmentFloorFogColor,
                                EnvironmentFloorFogStrength = mSceneLighting.EnvironmentFloorFogStrength,
                                CustomCornerFogEnabled = mSceneLighting.CustomCornerFogEnabled,
                                CustomCornerFogCenter = mSceneLighting.CustomCornerFogCenter,
                                CustomCornerFogRadius = mSceneLighting.CustomCornerFogRadius,
                                CustomCornerFogSpread = mSceneLighting.CustomCornerFogSpread,
                                CustomCornerFogHeight = mSceneLighting.CustomCornerFogHeight,
                                CustomCornerFogDensity = mSceneLighting.CustomCornerFogDensity,
                                CustomCornerFogColor = mSceneLighting.CustomCornerFogColor,
                                CustomCornerFogVolume = mSceneLighting.CustomCornerFogVolume,
                                CustomCornerFogMotionEnabled = mSceneLighting.CustomCornerFogMotionEnabled,
                                CustomCornerFogMotionSpeed = mSceneLighting.CustomCornerFogMotionSpeed,
                                CustomCornerFogTime = (float)(mTimeCounter?.Elapsed.TotalSeconds ?? 0)
                            });
                        }
                        catch (Exception ex)
                        {
                            mSceneRenderFailures.Add(entry.Model);
                            Trace.TraceError($"Velvet Room preview skipped '{entry.Item.Name}' after a render error: {ex}");
                            AppDiagnostics.Write("SCENE RENDER ERROR", $"Preview failed for scene object '{entry.Item.Name}'.", ex);
                        }
                    }
                }
                else if ( mIsModelLoaded )
                {
                    // Draw model
                    mModel.Draw( new DrawContext()
                    {
                        ShaderRegistry = mShaderRegistry,
                        Camera = mCamera,
                        AnimationTime = AnimationTime,
                        SelectedMaterial = mSelectedMaterial,
                        SelectedMesh = mSelectedMesh
                    } );
                }

                //foreach ( var node in mModel.Nodes )
                //{
                //    DrawSphere( node.WorldTransform.Translation.ToOpenTK(), 1, 8, 8 );
                //    foreach ( var mesh in node.Meshes )
                //    {
                //        if (mesh.Mesh.BoundingSphere.HasValue)
                //        {
                //            var worldCenter = System.Numerics.Vector3.Transform( mesh.Mesh.BoundingSphere.Value.Center, node.WorldTransform );
                //            DrawSphere( worldCenter.ToOpenTK(), mesh.Mesh.BoundingSphere.Value.Radius, 8, 8 );
                //        }
                //    }
                //}

                //DrawLine( mRaypickStart, mRaypickEnd, new Vector4( 1, 0, 0, 1 ) );

                SwapBuffers();
                if (isFirstSceneFrame)
                {
                    mSceneFirstRenderPending = false;
                    AppDiagnostics.Write("SCENE VIEWPORT", $"Frame summary: {mSceneModels.Count} models, {mSceneModels.Count(x => x.Item.Visible)} visible, {mSceneRenderFailures.Count} render failures.");
                    AppDiagnostics.SetStage("First Velvet Room OpenGL frame completed");
                }
            } );
        }

        private void DrawGrid( Matrix4 view, Matrix4 projection )
        {
            mShaderRegistry.mLineShader.Use();
            mShaderRegistry.mLineShader.SetUniform( "uView", view );
            mShaderRegistry.mLineShader.SetUniform( "uProjection", projection );
            mShaderRegistry.mLineShader.SetUniform( "uColor", GridLineColor );
            mShaderRegistry.mLineShader.SetUniform( "uMinZ", mGridMinZ );

            GL.BindVertexArray( mGridVertexArrayID );
            GL.DrawArrays( PrimitiveType.Lines, 0, mGridVertexBuffer.Count );
        }

        /// <summary>
        /// Executed when control is resized.
        /// </summary>
        /// <param name="e"></param>
        protected override void OnResize( EventArgs e )
        {
            base.OnResize(e);
            RefreshOpenGLViewport();
        }

        protected override void OnDpiChangedAfterParent(EventArgs e)
        {
            base.OnDpiChangedAfterParent(e);
            if (IsHandleCreated && !IsDisposed)
                BeginInvoke((Action)RefreshOpenGLViewport);
        }

        private void RefreshOpenGLViewport()
        {
            if (!mCanRender || IsDisposed || ClientSize.Width <= 0 || ClientSize.Height <= 0)
                return;

            try
            {
                MakeCurrent();
                GL.Viewport(0, 0, ClientSize.Width, ClientSize.Height);
                if (mCamera != null)
                {
                    mCamera.AspectRatio = (float)ClientSize.Width / ClientSize.Height;
                    UpdateSceneCameraNearPlane();
                }
                if (mIsModelLoaded) Invalidate();
            }
            catch (Exception ex)
            {
                AppDiagnostics.Write("VIEWPORT RESIZE", $"Could not refresh the OpenGL viewport at {ClientSize.Width}x{ClientSize.Height}, DPI {DeviceDpi}.", ex);
            }
        }

        /// <summary>
        /// Rebuild the OpenGL viewport after the Velvet Room control has been
        /// reparented into its tab and the imported scene/camera have settled.
        /// </summary>
        public void ScheduleSceneViewportRefresh()
        {
            if (!mCanRender || IsDisposed || !IsHandleCreated)
                return;

            BeginInvoke((Action)(() =>
            {
                if (IsDisposed || !IsHandleCreated || !Visible || !mSceneMode || !mIsModelLoaded)
                    return;

                RefreshOpenGLViewport();
                Refresh();
            }));
        }

        /// <summary>
        /// Log GL info for diagnostics.
        /// </summary>
        private void LogGLInfo()
        {
            // todo: log to file? would help with debugging crashes on clients
            Trace.TraceInformation( "GL Info:" );
            Trace.TraceInformation( $"     Vendor         {GL.GetString( StringName.Vendor )}" );
            Trace.TraceInformation( $"     Renderer       {GL.GetString( StringName.Renderer )}" );
            Trace.TraceInformation( $"     Version        {GL.GetString( StringName.Version )}" );
            Trace.TraceInformation( $"     Extensions     {GL.GetString( StringName.Extensions )}" );
            Trace.TraceInformation( $"     GLSL version   {GL.GetString( StringName.ShadingLanguageVersion )}" );
            Trace.TraceInformation( "" );
        }

        /// <summary>
        /// Initializes GL state before rendering starts.
        /// </summary>
        private void InitializeGLRenderState()
        {
            GL.ClearColor( ClearColor );
            GL.FrontFace( FrontFaceDirection.Ccw );
            GL.CullFace( CullFaceMode.Back );
            GL.Enable( EnableCap.CullFace );
            GL.Enable( EnableCap.DepthTest );

#if GL_DEBUG
            GL.Enable( EnableCap.DebugOutputSynchronous );
            GL.DebugMessageCallback( GLDebugMessageCallback, IntPtr.Zero );
#endif

            GL.Enable( EnableCap.Multisample );
        }

        [Conditional( "DEBUG" )]
        private void GLDebugMessageCallback( DebugSource source, DebugType type, int id, DebugSeverity severity, int length, IntPtr message, IntPtr userParam )
        {
            // notication for buffer using VIDEO memory
            if ( id == 0x00020071 )
                return;

            var msg = Marshal.PtrToStringAnsi( message, length );
            Trace.TraceInformation( $"GL Debug: {severity} {type} {msg}" );
        }

        /// <summary>
        /// Initializes shaders and links the shader program.
        /// </summary>
        private bool InitializeShaders()
        {
            mShaderRegistry = new ShaderRegistry();
            return mShaderRegistry.InitializeShaders(x => DataStore.GetPath(x));
        }

        private void UnloadModel()
        {
            foreach (var entry in mSceneModels) entry.Model.Dispose();
            mSceneModels.Clear();
            mSceneMode = false;
            mCamera = null;
            if (mModel != null)
            {
                mModel.Dispose();
                mModel = null;
            }
            mIsModelLoaded = false;
        }

        private void InitializeCamera()
        {
            var cameraFov = 45f;

            var cameraModelPack = mSceneMode ? mSceneModels.Select(x => x.Model.ModelPack).FirstOrDefault() : mModel?.ModelPack;
            if (cameraModelPack?.Model == null) return;

            BoundingSphere bSphere;
            if ( !cameraModelPack.Model.BoundingSphere.HasValue )
            {
                if ( cameraModelPack.Model.BoundingBox.HasValue )
                {
                    bSphere = BoundingSphere.Calculate( cameraModelPack.Model.BoundingBox.Value );
                }
                else
                {
                    bSphere = new BoundingSphere( new System.Numerics.Vector3(), 0 );
                }
            }
            else
            {
                bSphere = cameraModelPack.Model.BoundingSphere.Value;
            }

            float aspectRatio = Height > 0 ? (float)Width / Height : 1f;
            mCamera = new GLPerspectiveCamera( 1f, 100000f, cameraFov,
                                aspectRatio, bSphere, Vector3.Zero, Vector3.Zero );
            if (mSceneMode)
            {
                var boundsMin = new System.Numerics.Vector3(float.PositiveInfinity);
                var boundsMax = new System.Numerics.Vector3(float.NegativeInfinity);
                bool hasBounds = false;
                foreach (var entry in mSceneModels)
                {
                    if (!entry.Item.Visible) continue;
                    var model = entry.Model.ModelPack.Model;
                    var sphere = model.BoundingSphere ?? (model.BoundingBox.HasValue ? BoundingSphere.Calculate(model.BoundingBox.Value) : new BoundingSphere(System.Numerics.Vector3.Zero, 1f));
                    var center = sphere.Center * entry.Item.Scale + entry.Item.Position;
                    float radius = sphere.Radius * Math.Max(Math.Abs(entry.Item.Scale.X), Math.Max(Math.Abs(entry.Item.Scale.Y), Math.Abs(entry.Item.Scale.Z)));
                    var min = center - new System.Numerics.Vector3(radius);
                    var max = center + new System.Numerics.Vector3(radius);
                    boundsMin = System.Numerics.Vector3.Min(boundsMin, min);
                    boundsMax = System.Numerics.Vector3.Max(boundsMax, max);
                    hasBounds = true;
                }
                var target = hasBounds ? (boundsMin + boundsMax) * 0.5f : System.Numerics.Vector3.Zero;
                float sceneRadius = hasBounds ? Math.Max((boundsMax - boundsMin).Length() * 0.5f, 1f) : Math.Max(bSphere.Radius, 1f);
                float distance = sceneRadius / MathF.Sin(MathHelper.DegreesToRadians(cameraFov * 0.5f)) * 1.15f;
                var cameraPosition = target + new System.Numerics.Vector3(0, sceneRadius * 0.22f, distance);
                mCamera.LookAtTarget = new Vector3(target.X, target.Y, target.Z);
                mCamera.Translation = new Vector3(cameraPosition.X, cameraPosition.Y, cameraPosition.Z);
            }
        }

        //
        // Input events
        //

        private Point GetMouseLocationDelta( Point location )
        {
            location.X -= mLastMouseLocation.X;
            location.Y -= mLastMouseLocation.Y;

            return location;
        }

        protected internal float CalculateMultiplier( float baseValue = 0.5f )
        {
            float multiplier = baseValue;
            var keyboardState = Keyboard.GetState();

            if ( keyboardState.IsKeyDown( Key.ShiftLeft ) )
            {
                multiplier *= 10f;
            }
            else if ( keyboardState.IsKeyDown( Key.ControlLeft ) )
            {
                multiplier /= 2f;
            }
            return multiplier;
        }

        private bool RayIntersectsSphere( Vector3 rayOrigin, Vector3 rayDirection, Vector3 sphereCenter, float sphereRadius, out float distance )
        {
            // Vector from the ray's origin to the center of the sphere
            Vector3 m = rayOrigin - sphereCenter;

            float b = Vector3.Dot( m, rayDirection );
            float c = Vector3.Dot( m, m ) - sphereRadius * sphereRadius;

            // If ray starts outside sphere (c > 0) and points away from sphere (b > 0), no intersection
            if ( c > 0.0f && b > 0.0f )
            {
                distance = 0.0f;
                return false;
            }

            // Calculate discriminant
            float discriminant = b * b - c;

            // If discriminant is negative, no intersection
            if ( discriminant < 0.0f )
            {
                distance = 0.0f;
                return false;
            }

            // Calculate distance to the closest intersection point
            distance = -b - MathF.Sqrt( discriminant );

            // If distance is negative, the ray started inside the sphere so clamp to zero
            if ( distance < 0.0f )
                distance = 0.0f;

            return true;
        }

        public bool RayIntersectsBox( Vector3 rayOrigin, Vector3 rayDir, Vector3 boxMin, Vector3 boxMax, out float distance )
        {
            float tMin = ( boxMin.X - rayOrigin.X ) / rayDir.X;
            float tMax = ( boxMax.X - rayOrigin.X ) / rayDir.X;

            if ( tMin > tMax ) (tMin, tMax) = (tMax, tMin);

            float tyMin = ( boxMin.Y - rayOrigin.Y ) / rayDir.Y;
            float tyMax = ( boxMax.Y - rayOrigin.Y ) / rayDir.Y;

            if ( tyMin > tyMax ) (tyMin, tyMax) = (tyMax, tyMin);

            if ( ( tMin > tyMax ) || ( tyMin > tMax ) )
            {
                distance = 0;
                return false;
            }

            if ( tyMin > tMin ) tMin = tyMin;
            if ( tyMax < tMax ) tMax = tyMax;

            float tzMin = ( boxMin.Z - rayOrigin.Z ) / rayDir.Z;
            float tzMax = ( boxMax.Z - rayOrigin.Z ) / rayDir.Z;

            if ( tzMin > tzMax ) (tzMin, tzMax) = (tzMax, tzMin);

            if ( ( tMin > tzMax ) || ( tzMin > tMax ) )
            {
                distance = 0;
                return false;
            }

            if ( tzMin > tMin ) tMin = tzMin;
            if ( tzMax < tMax ) tMax = tzMax;

            distance = tMin;
            return tMin >= 0;
        }

        private bool Raypick(int mouseX, int mouseY)
        {
            // Scene previews use mSceneModels and leave mModel null. Ray picking
            // is currently only implemented for the single-model editor.
            if ( !mIsModelLoaded || mModel?.Nodes == null || mCamera == null ||
                 ClientRectangle.Width <= 0 || ClientRectangle.Height <= 0 )
                return false;

            // Step 1: Convert mouse position to NDC
            var x = ( 2.0f * mouseX ) / ClientRectangle.Width - 1.0f;
            var y = 1.0f - ( 2.0f * mouseY ) / ClientRectangle.Height;
            var rayNDC = new Vector4( x, y, -1.0f, 1.0f ); // near plane

            // Step 2: Convert NDC to world coordinates
            var invProjectionMatrix = Matrix4.Invert( mCamera.Projection );
            var invViewMatrix = Matrix4.Invert( mCamera.View );

            var rayCamera = invProjectionMatrix * rayNDC;
            rayCamera.Z = -1.0f;
            rayCamera.W = 0.0f;

            var rayWorld4 = invViewMatrix * rayCamera;
            var rayWorld = new Vector3( rayWorld4.X, rayWorld4.Y, rayWorld4.Z );
            rayWorld.Normalize();

            var rayOrigin = new Vector3( invViewMatrix.M41, invViewMatrix.M42, invViewMatrix.M43 );
            mRaypickStart = rayOrigin;
            mRaypickEnd = rayOrigin + rayWorld * 10000f;

            var anySelected = false;

            Debug.WriteLine( rayOrigin );

            // TODO sorting

            float closestDistance = float.MaxValue;
            GLNode closestNode = null;
            GLMesh closestMesh = null;

            foreach ( var glNode in mModel.Nodes )
            {
                foreach ( var glMesh in glNode.Meshes )
                {
                    if ( glMesh.IsVisible && (glMesh.Mesh?.BoundingSphere.HasValue ?? false) )
                    {
                        //var sphere = glMesh.Mesh.BoundingSphere.Value;
                        //// Transform the sphere center to world space
                        //var sphereCenterWorld = System.Numerics.Vector3.Transform( sphere.Center, glNode.WorldTransform ).ToOpenTK();

                        //// Check for intersection
                        //if ( RayIntersectsSphere( rayOrigin, rayWorld, sphereCenterWorld, sphere.Radius, out float distance ) )
                        //{
                        //    // Check if this sphere is the closest
                        //    if ( distance < closestDistance )
                        //    {
                        //        closestDistance = distance;
                        //        closestMesh = glMesh;
                        //        closestNode = glNode;
                        //    }
                        //}
                        var boundingBox = glMesh.Mesh.BoundingBox.Value;

                        // Transform the bounding box to world space
                        var boxMinWorld = System.Numerics.Vector3.Transform( boundingBox.Min, glNode.WorldTransform ).ToOpenTK();
                        var boxMaxWorld = System.Numerics.Vector3.Transform( boundingBox.Max, glNode.WorldTransform ).ToOpenTK();

                        // Check for intersection with the bounding box
                        if ( RayIntersectsBox( rayOrigin, rayWorld, boxMinWorld, boxMaxWorld, out float distance ) )
                        {
                            // Check if this bounding box is the closest intersection
                            if ( distance < closestDistance )
                            {
                                closestDistance = distance;
                                closestMesh = glMesh;
                                closestNode = glNode;
                            }
                        }
                    }
                }
            }

            // Select the closest mesh if found
            //if ( closestMesh != null )
            //{
            //    SetSelection( closestMesh.Mesh );
            //    Debug.WriteLine( $"Selected {closestNode.Node.Name} mesh" );
            //    return true;
            //}

            return false;
        }

        protected override void OnMouseUp( System.Windows.Forms.MouseEventArgs e )
        {
            if ( e.Button == MouseButtons.Left )
                Raypick( e.X, e.Y );
        }
        protected override void OnMouseDown(System.Windows.Forms.MouseEventArgs e)
        {
            Focus();
            base.OnMouseDown(e);
        }
        protected override void OnMouseMove( System.Windows.Forms.MouseEventArgs e )
        {
            if ( !mIsModelLoaded )
                return;
            bool left = e.Button.HasFlag( MouseButtons.Left );
            bool right = e.Button.HasFlag( MouseButtons.Right );
            if ( left || right )
            {
                if (mSceneMode && mCamera?.LookAtTarget is OpenTK.Vector3 lookAt)
                {
                    var delta = GetMouseLocationDelta(e.Location);
                    if (mSceneObjectMoveMode && left)
                    {
                        var forward = OpenTK.Vector3.Normalize(lookAt - mCamera.Translation);
                        var rightAxis = OpenTK.Vector3.Normalize(OpenTK.Vector3.Cross(forward, OpenTK.Vector3.UnitY));
                        var upAxis = OpenTK.Vector3.Normalize(OpenTK.Vector3.Cross(rightAxis, forward));
                        float unitsPerPixel = Math.Max((mCamera.Translation - lookAt).Length / Math.Max(300, ClientSize.Height), 0.01f);
                        var worldDelta = -rightAxis * (delta.X * unitsPerPixel) + upAxis * (delta.Y * unitsPerPixel);
                        var moveDelta = new System.Numerics.Vector3(worldDelta.X, worldDelta.Y, worldDelta.Z);
                        if (mSceneMoveAxis == 'X') moveDelta = new System.Numerics.Vector3(moveDelta.X, 0, 0);
                        else if (mSceneMoveAxis == 'Y') moveDelta = new System.Numerics.Vector3(0, moveDelta.Y, 0);
                        else if (mSceneMoveAxis == 'Z') moveDelta = new System.Numerics.Vector3(0, 0, moveDelta.Z);
                        MoveSelectedSceneObject(moveDelta);
                        mLastMouseLocation = e.Location;
                        return;
                    }
                    var offset = mCamera.Translation - lookAt;
                    float distance = Math.Max(offset.Length, 1f);
                    if (right)
                    {
                        var forward = OpenTK.Vector3.Normalize(lookAt - mCamera.Translation);
                        var rightVector = OpenTK.Vector3.Cross(forward, OpenTK.Vector3.UnitY);
                        if (rightVector.LengthSquared < 0.000001f) rightVector = OpenTK.Vector3.UnitX;
                        var rightAxis = OpenTK.Vector3.Normalize(rightVector);
                        var upAxis = OpenTK.Vector3.Normalize(OpenTK.Vector3.Cross(rightAxis, forward));
                        var pan = (-rightAxis * delta.X + upAxis * delta.Y) * (distance * 0.0015f * mSceneCameraMoveSpeed);
                        mCamera.Translation += pan;
                        mCamera.LookAtTarget = lookAt + pan;
                    }
                    else
                    {
                        float radiansPerPixel = MathHelper.DegreesToRadians(mCamera.FieldOfView) / Math.Max(300, ClientSize.Height) * 1.1f * mSceneCameraSensitivity;
                        var yaw = OpenTK.Quaternion.FromAxisAngle(OpenTK.Vector3.UnitY, -delta.X * radiansPerPixel);
                        offset = OpenTK.Vector3.Transform(offset, yaw);
                        var rightVector = OpenTK.Vector3.Cross(OpenTK.Vector3.Normalize(-offset), OpenTK.Vector3.UnitY);
                        if (rightVector.LengthSquared < 0.000001f) rightVector = OpenTK.Vector3.UnitX;
                        var rightAxis = OpenTK.Vector3.Normalize(rightVector);
                        var pitch = OpenTK.Quaternion.FromAxisAngle(rightAxis, -delta.Y * radiansPerPixel * (mSceneCameraInvertY ? -1f : 1f));
                        var pitched = OpenTK.Vector3.Transform(offset, pitch);
                        if (Math.Abs(OpenTK.Vector3.Normalize(-pitched).Y) < 0.995f) offset = pitched;
                        mCamera.Translation = lookAt + offset;
                    }
                    UpdateSceneCameraNearPlane();
                    Invalidate();
                    SceneCameraChanged?.Invoke(this, EventArgs.Empty);
                    mLastMouseLocation = e.Location;
                    return;
                }

                float multiplier = CalculateMultiplier();

                var locationDelta = GetMouseLocationDelta( e.Location );

                if ( right )
                {
                    mCamera.ModelTranslation = new Vector3(
                         mCamera.ModelTranslation.X + ( locationDelta.X / 3f ) * multiplier,
                         mCamera.ModelTranslation.Y - ( locationDelta.Y / 3f ) * multiplier,
                         mCamera.ModelTranslation.Z );
                }
                else if ( left )
                {
                    mCamera.ModelRotation = new Vector3(
                        mCamera.ModelRotation.X + locationDelta.Y * 0.01f * multiplier,
                        mCamera.ModelRotation.Y + locationDelta.X * 0.01f * multiplier,
                        mCamera.ModelRotation.Z );
                }
                Invalidate();
            }

            mLastMouseLocation = e.Location;
        }

        protected override void OnMouseWheel( System.Windows.Forms.MouseEventArgs e )
        {
            if ( !mIsModelLoaded )
                return;

            if (mSceneMode && mCamera?.LookAtTarget is OpenTK.Vector3 lookAt)
            {
                bool useFov = mSceneCameraWheelFov != (ModifierKeys.HasFlag(Keys.Control) || ModifierKeys.HasFlag(Keys.Alt));
                if (useFov)
                    mCamera.FieldOfView = Math.Clamp(mCamera.FieldOfView * MathF.Pow(0.93f, e.Delta / 120f), 5f, 120f);
                else
                {
                    var offset = mCamera.Translation - lookAt;
                    float factor = MathF.Pow(0.9f, e.Delta / 120f);
                    var direction = offset.Length < 0.0001f ? OpenTK.Vector3.UnitZ : OpenTK.Vector3.Normalize(offset);
                    float distance = Math.Clamp(offset.Length * factor, 0.0001f, 10000000f);
                    mCamera.Translation = lookAt + direction * distance;
                }
                UpdateSceneCameraNearPlane();
                Invalidate();
                SceneCameraChanged?.Invoke(this, EventArgs.Empty);
                return;
            }

            float multiplier = CalculateMultiplier( 0.25f );

            var translation = mCamera.ModelTranslation;
            translation.Z += (float)e.Delta * multiplier;
            mCamera.ModelTranslation = translation;

            Invalidate();
        }

        protected override void OnKeyDown( KeyEventArgs e )
        {
            if (mSceneMode && mCamera?.LookAtTarget is OpenTK.Vector3 lookAt)
            {
                if (e.KeyCode == Keys.G)
                {
                    mSceneObjectMoveMode = !mSceneObjectMoveMode;
                    mSceneMoveAxis = null;
                    e.Handled = true;
                    e.SuppressKeyPress = true;
                    Invalidate();
                    return;
                }
                if (mSceneObjectMoveMode)
                {
                    if (e.KeyCode == Keys.Escape || e.KeyCode == Keys.Enter) { mSceneObjectMoveMode = false; mSceneMoveAxis = null; }
                    else if (e.KeyCode is Keys.X or Keys.Y or Keys.Z) mSceneMoveAxis = char.ToUpperInvariant((char)e.KeyCode);
                    else
                    {
                        const float step = 25f;
                        float scale = e.Shift ? 5f : 1f;
                        var forward = OpenTK.Vector3.Normalize(lookAt - mCamera.Translation);
                        var right = OpenTK.Vector3.Normalize(OpenTK.Vector3.Cross(forward, OpenTK.Vector3.UnitY));
                        var up = OpenTK.Vector3.Normalize(OpenTK.Vector3.Cross(right, forward));
                        var axisDelta = e.KeyCode switch
                        {
                            Keys.Left or Keys.A => -right * step,
                            Keys.Right or Keys.D => right * step,
                            Keys.Up or Keys.W => forward * step,
                            Keys.Down or Keys.S => -forward * step,
                            Keys.Q => -OpenTK.Vector3.UnitY * step,
                            Keys.E => OpenTK.Vector3.UnitY * step,
                            _ => OpenTK.Vector3.Zero
                        } * scale;
                        if (mSceneMoveAxis == 'X') axisDelta = new OpenTK.Vector3(axisDelta.X, 0, 0);
                        else if (mSceneMoveAxis == 'Y') axisDelta = new OpenTK.Vector3(0, axisDelta.Y, 0);
                        else if (mSceneMoveAxis == 'Z') axisDelta = new OpenTK.Vector3(0, 0, axisDelta.Z);
                        MoveSelectedSceneObject(new System.Numerics.Vector3(axisDelta.X, axisDelta.Y, axisDelta.Z));
                    }
                    e.Handled = true;
                    e.SuppressKeyPress = true;
                    Invalidate();
                    return;
                }
                if (e.KeyCode == Keys.Space)
                    FrameScene();
                else if (e.KeyCode == Keys.F)
                    FrameSceneObject(mSceneCameraFocusTarget);
                else
                {
                    var forward = OpenTK.Vector3.Normalize(lookAt - mCamera.Translation);
                    var rightVector = OpenTK.Vector3.Cross(forward, OpenTK.Vector3.UnitY);
                    if (rightVector.LengthSquared < 0.000001f) rightVector = OpenTK.Vector3.UnitX;
                    var right = OpenTK.Vector3.Normalize(rightVector);
                    float distance = (mCamera.Translation - lookAt).Length;
                    float amount = Math.Max(0.1f, distance * 0.1f) * mSceneCameraMoveSpeed * (e.Shift ? 2.5f : 1f);
                    OpenTK.Vector3 move = e.KeyCode switch
                    {
                        Keys.W or Keys.Up => forward * amount,
                        Keys.S or Keys.Down => -forward * amount,
                        Keys.A or Keys.Left => -right * amount,
                        Keys.D or Keys.Right => right * amount,
                        Keys.Q => OpenTK.Vector3.UnitY * amount,
                        Keys.E => -OpenTK.Vector3.UnitY * amount,
                        _ => OpenTK.Vector3.Zero
                    };
                    if (move != OpenTK.Vector3.Zero)
                    {
                        if (e.KeyCode is Keys.W or Keys.Up or Keys.S or Keys.Down)
                        {
                            float newDistance = Math.Clamp(distance - (e.KeyCode is Keys.W or Keys.Up ? amount : -amount), 0.0001f, 10000000f);
                            mCamera.Translation = lookAt + forward * newDistance;
                        }
                        else { mCamera.Translation += move; mCamera.LookAtTarget = lookAt + move; }
                        UpdateSceneCameraNearPlane();
                        SceneCameraChanged?.Invoke(this, EventArgs.Empty);
                    }
                }
                e.Handled = true;
                e.SuppressKeyPress = true;
            }
            else if ( e.KeyCode == Keys.Space )
            {
                mCamera.ModelTranslation = Vector3.Zero;
                mCamera.ModelRotation = Vector3.Zero;
            }
            Invalidate();
        }

        public void ClearSelection()
        {
            mSelectedMesh = null;
            mSelectedMaterial = null;
            Invalidate();
        }

        public void SetSelection( Mesh data )
        {
            ClearSelection();
            mSelectedMesh = data;
        }

        public void SetSelection( Material data )
        {
            ClearSelection();
            mSelectedMaterial = data;
        }
    }
}
