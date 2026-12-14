using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Numerics;
using GFDLibrary.Animations;
using GFDLibrary.Materials;
using GFDLibrary.Models;
using OpenTK;
using OpenTK.Graphics.OpenGL;
using Quaternion = System.Numerics.Quaternion;
using Vector3 = System.Numerics.Vector3;

namespace GFDLibrary.Rendering.OpenGL
{
    public class GLModel : IDisposable
    {
        public ModelPack ModelPack { get; }

        public List<GLNode> Nodes { get; }

        public Dictionary<string, GLBaseMaterial> Materials { get; }

        public Animation Animation { get; private set; }

        public GLModel( ModelPack modelPack, MaterialTextureCreator textureCreator )
        {
            ModelPack = modelPack;

            var nodes = modelPack.Model.Nodes.ToList();
            Nodes = nodes.Select( x => new GLNode( x ) ).ToList();

            Materials = modelPack.Materials?.ToDictionary( x => x.Key, y => GLBaseMaterial.CreateGLMaterial( y.Value, textureCreator ) ) ??
                        new Dictionary<string, GLBaseMaterial>();

            foreach ( var glNode in Nodes )
            {
                glNode.Parent = Nodes.FirstOrDefault( x => x.Node == glNode.Node.Parent );
                if ( !glNode.Node.HasAttachments )
                    continue;

                foreach ( var attachment in glNode.Node.Attachments )
                {
                    if ( attachment.Type != NodeAttachmentType.Mesh )
                        continue;

                    var glMesh = new GLMesh( attachment.GetValue<Mesh>(), glNode.Node.WorldTransform, modelPack.Model.Bones, Nodes, Materials );
                    glNode.Meshes.Add( glMesh );
                }
            }
        }

        public void LoadAnimation( Animation animation )
        {
            Animation = animation;

            foreach ( var glNode in Nodes )
            {
                glNode.Controllers.Clear();
                glNode.Controllers.AddRange( animation.Controllers.Where( x => x.TargetKind == TargetKind.Node &&
                                                                               x.TargetName == glNode.Node.Name ) );
            }
        }

        public void UnloadAnimation()
        {
            Animation = null;

            foreach ( var glNode in Nodes )
            {
                // Calculate current transform
                var transform = Matrix4x4.CreateFromQuaternion( glNode.Node.Rotation ) * Matrix4x4.CreateScale( glNode.Node.Scale );
                transform.Translation   = glNode.Node.Translation;
                glNode.CurrentTransform = transform;

                // Calculate world transform
                glNode.WorldTransform =
                    glNode.Parent == null ? glNode.CurrentTransform : glNode.CurrentTransform * glNode.Parent.WorldTransform;
            }

            foreach ( var glNode in Nodes )
            {
                // Rebuild meshes
                for ( var i = 0; i < glNode.Meshes.Count; i++ )
                {
                    var oldGlMesh = glNode.Meshes[i];
                    if (oldGlMesh.Mesh != null)
                    {
                        glNode.Meshes[i] = new GLMesh( oldGlMesh.Mesh, glNode.WorldTransform, ModelPack.Model.Bones, Nodes, Materials );
                    }

                    oldGlMesh.Dispose();
                }
            }
        }

        private GLShaderProgram GetTargetShader(ShaderRegistry shaderRegistry, GLMesh glMesh, Matrix4 view, Matrix4 projection, HashSet<ResourceType> shaderPrograms )
        {
            if ( typeof( GLMetaphorMaterial ).IsInstanceOfType( glMesh.Material )
                && shaderRegistry.mMetaphorShaders.TryGetValue( ( (GLMetaphorMaterial)glMesh.Material ).ParameterSet.ResourceType, out var metaphorShader ) )
            {
                if ( !shaderPrograms.Contains( ((GLMetaphorMaterial)glMesh.Material).ParameterSet.ResourceType ) )
                {
                    metaphorShader.Use();
                    metaphorShader.SetUniform( "uView", view );
                    metaphorShader.SetUniform( "uProjection", projection );
                }
                return metaphorShader;
            }
            return shaderRegistry.mDefaultShader;
        }

        private bool ShouldMeshShowAsSelected( DrawContext context, GLMesh glMesh )
        {
            return context.SelectedMesh == glMesh.Mesh || context.SelectedMaterial?.Name == glMesh.Mesh.MaterialName;
        }

        public void Draw( DrawContext context )
        {
            var modelTransform = context.ModelTransform.ToOpenTK();
            if ( Animation != null )
                AnimateNodes( context.AnimationTime );
            context.ShaderRegistry.mDefaultShader.Use();
            context.ShaderRegistry.mDefaultShader.SetUniform( "uView", context.Camera.View );
            context.ShaderRegistry.mDefaultShader.SetUniform( "uProjection", context.Camera.Projection );
            context.ShaderRegistry.mDefaultShader.SetUniform("uSceneAmbientColor", context.SceneAmbientColor.ToOpenTK());
            context.ShaderRegistry.mDefaultShader.SetUniform("uSceneDiffuseColor", context.SceneDiffuseColor.ToOpenTK());
            context.ShaderRegistry.mDefaultShader.SetUniform("uSceneLightDirection", context.SceneLightDirection.ToOpenTK());
            context.ShaderRegistry.mDefaultShader.SetUniform("uEnvFogEnabled", context.EnvironmentFogEnabled);
            context.ShaderRegistry.mDefaultShader.SetUniform("uEnvFogStart", context.EnvironmentFogStart);
            context.ShaderRegistry.mDefaultShader.SetUniform("uEnvFogEnd", context.EnvironmentFogEnd);
            context.ShaderRegistry.mDefaultShader.SetUniform("uEnvFogColor", context.EnvironmentFogColor.ToOpenTK());
            context.ShaderRegistry.mDefaultShader.SetUniform("uEnvFogOpacity", context.EnvironmentFogOpacity);
            context.ShaderRegistry.mDefaultShader.SetUniform("uEnvFloorFogEnabled", context.EnvironmentFloorFogEnabled);
            context.ShaderRegistry.mDefaultShader.SetUniform("uEnvFloorFogStart", context.EnvironmentFloorFogStart);
            context.ShaderRegistry.mDefaultShader.SetUniform("uEnvFloorFogEnd", context.EnvironmentFloorFogEnd);
            context.ShaderRegistry.mDefaultShader.SetUniform("uEnvFloorFogColor", context.EnvironmentFloorFogColor.ToOpenTK());
            context.ShaderRegistry.mDefaultShader.SetUniform("uEnvFloorFogStrength", context.EnvironmentFloorFogStrength);
            context.ShaderRegistry.mDefaultShader.SetUniform("uCustomCornerFogEnabled", context.CustomCornerFogEnabled);
            context.ShaderRegistry.mDefaultShader.SetUniform("uCustomCornerFogCenter", context.CustomCornerFogCenter.ToOpenTK());
            context.ShaderRegistry.mDefaultShader.SetUniform("uCustomCornerFogRadius", context.CustomCornerFogRadius);
            context.ShaderRegistry.mDefaultShader.SetUniform("uCustomCornerFogSpread", context.CustomCornerFogSpread);
            context.ShaderRegistry.mDefaultShader.SetUniform("uCustomCornerFogHeight", context.CustomCornerFogHeight);
            context.ShaderRegistry.mDefaultShader.SetUniform("uCustomCornerFogDensity", context.CustomCornerFogDensity);
            context.ShaderRegistry.mDefaultShader.SetUniform("uCustomCornerFogColor", context.CustomCornerFogColor.ToOpenTK());
            context.ShaderRegistry.mDefaultShader.SetUniform("uCustomCornerFogVolume", context.CustomCornerFogVolume);
            context.ShaderRegistry.mDefaultShader.SetUniform("uCustomCornerFogMotionEnabled", context.CustomCornerFogMotionEnabled);
            context.ShaderRegistry.mDefaultShader.SetUniform("uCustomCornerFogMotionSpeed", context.CustomCornerFogMotionSpeed);
            context.ShaderRegistry.mDefaultShader.SetUniform("uCustomCornerFogTime", context.CustomCornerFogTime);

            HashSet<ResourceType> shaderProgramsInUse = new();

            // List to hold transparent meshes and their world transforms
            List<Tuple<GLMesh, Matrix4, GLShaderProgram>> transparentMeshes = new();

            // Draw opaque objects first
            foreach ( var glNode in Nodes )
            {
                if ( !glNode.IsVisible )
                    continue;

                for ( var i = 0; i < glNode.Meshes.Count; i++ )
                {
                    var glMesh = glNode.Meshes[i];

                    if ( Animation != null && glMesh.Mesh != null )
                    {
                        var oldGlMesh = glMesh;
                        glMesh = glNode.Meshes[i] = new GLMesh( oldGlMesh.Mesh, glNode.WorldTransform, ModelPack.Model.Bones, Nodes, Materials );
                        oldGlMesh.Dispose();
                    }
                    GLShaderProgram targetShader = GetTargetShader( context.ShaderRegistry, glMesh, context.Camera.View, context.Camera.Projection, shaderProgramsInUse );
                    if ( !glMesh.Material.IsMaterialTransparent() ) // If opaque
                    {
                        if ( glMesh.Mesh != null )
                            targetShader.SetUniform( "uIsSelected", ShouldMeshShowAsSelected(context, glMesh ) );
                        glMesh.Draw( glNode.WorldTransform.ToOpenTK() * modelTransform, targetShader );
                    }
                    else // If transparent
                    {
                        transparentMeshes.Add( Tuple.Create( glMesh, glNode.WorldTransform.ToOpenTK() * modelTransform, targetShader ) );
                    }
                }
            }

            // Enable blending for transparent objects
            GL.Enable( EnableCap.Blend );

            // Sort transparent objects based on their distance from the camera
            transparentMeshes.Sort( ( a, b ) => OpenTK.Vector3.Distance( context.Camera.Translation, b.Item2.ExtractTranslation() ).CompareTo( OpenTK.Vector3.Distance( context.Camera.Translation, a.Item2.ExtractTranslation() ) ) );

            // Disable depth mask
            GL.DepthMask( false );

            // Then draw transparent objects
            foreach ( (var glMesh, var worldTransform, var shaderProgram) in transparentMeshes )
            {
                switch ( glMesh.Material.DrawMethod )
                {
                    case 1:
                        GL.BlendFunc( BlendingFactor.SrcAlpha, BlendingFactor.OneMinusSrcAlpha );
                        break;
                    case 2:
                        GL.BlendFuncSeparate( BlendingFactorSrc.SrcAlpha, BlendingFactorDest.One, // RGB blending
                                              BlendingFactorSrc.Zero, BlendingFactorDest.One ); // Alpha blending
                        break;
                    case 4:
                        GL.BlendFunc( BlendingFactor.DstColor, BlendingFactor.Zero );
                        break;
                }

                if ( glMesh.Mesh != null )
                    shaderProgram.SetUniform( "uIsSelected", ShouldMeshShowAsSelected( context, glMesh ) );
                glMesh.Draw( worldTransform, shaderProgram );
            }

            // Re-enable depth mask
            GL.DepthMask( true );

            // Disable blending after drawing transparent objects
            GL.Disable( EnableCap.Blend );
        }


        private void AnimateNodes( double animationTime )
        {
            foreach ( var glNode in Nodes )
            {
                var rotation    = glNode.Node.Rotation;
                var translation = glNode.Node.Translation;
                var scale       = glNode.Node.Scale;

                foreach ( var controller in glNode.Controllers )
                {
                    foreach ( var layer in controller.Layers )
                    {
                        Key curKey = null;
                        Key nextKey = null;

                        if ( controller != null )
                        {
                            (curKey, nextKey) = GetCurrentAndNextKeys( layer, animationTime );
                        }

                        if ( controller != null && curKey != null )
                        {
                            if ( layer.HasPRSKeyFrames )
                            {
                                var prsKey = ( PRSKey )curKey;
                                var nextPrsKey = ( PRSKey )nextKey;

                                if ( nextPrsKey != null )
                                {
                                    InterpolateKeys( animationTime, layer, ref rotation, ref translation, ref scale, prsKey, nextPrsKey );
                                }
                                else
                                {
                                    if ( prsKey.HasRotation )
                                        rotation = prsKey.Rotation;

                                    if ( prsKey.HasPosition )
                                        translation = prsKey.Position * layer.PositionScale;

                                    if ( prsKey.HasScale )
                                        scale = prsKey.Scale * layer.ScaleScale;
                                }
                            }
                            else
                            {
                                //Debugger.Break();
                            }
                        }
                    }
                }

                // Calculate current transform
                var transform = Matrix4x4.CreateFromQuaternion( rotation ) * Matrix4x4.CreateScale( glNode.Node.Scale );
                transform.Translation   = translation;
                glNode.CurrentTransform = transform;

                // Calculate world transform
                glNode.WorldTransform =
                    glNode.Parent == null ? glNode.CurrentTransform : glNode.CurrentTransform * glNode.Parent.WorldTransform;
            }
        }

        private void InterpolateKeys( double animationTime, AnimationLayer layer, ref Quaternion rotation, ref Vector3 translation, ref Vector3 scale, PRSKey prsKey, PRSKey nextPrsKey )
        {
            var nextTime = ( nextPrsKey.Time < prsKey.Time
                ? ( nextPrsKey.Time + Animation.Duration )
                : nextPrsKey.Time );

            var blend = ( float ) ( animationTime / nextTime );

            if ( prsKey.HasRotation )
                rotation = Quaternion.Slerp( prsKey.Rotation, nextPrsKey.Rotation, blend );

            if ( prsKey.HasPosition )
            {
                translation = Vector3.Lerp( prsKey.Position * layer.PositionScale,
                                            nextPrsKey.Position * layer.PositionScale,
                                            blend );
            }

            if ( prsKey.HasScale )
            {
                scale = Vector3.Lerp( prsKey.Scale * layer.ScaleScale,
                                      nextPrsKey.Scale * layer.ScaleScale,
                                      blend );
            }
        }

        private static (Key curKey, Key nextKey) GetCurrentAndNextKeys( AnimationLayer layer, double animationTime )
        {
            Key curKey = null;
            Key nextKey = null;

            // Find most recent key
            foreach ( var key in layer.Keys )
            {
                if ( key.Time <= animationTime )
                    curKey = key;
            }

            // Find next key
            if ( curKey != null )
            {
                foreach ( var key in layer.Keys )
                {
                    if ( key != curKey && key.Time != curKey.Time && key.Time >= animationTime )
                    {
                        nextKey = key;
                        break;
                    }
                }

                if ( nextKey == null )
                {
                    nextKey = layer.Keys.FirstOrDefault( x => x.Time != curKey.Time );
                }
            }

            return ( curKey, nextKey );
        }

        #region IDisposable Support
        private bool mDisposed; // To detect redundant calls

        protected virtual void Dispose( bool disposing )
        {
            if ( !mDisposed )
            {
                if ( disposing )
                {
                    GLVertexArray.UnbindAll();
                    GL.BindBuffer( BufferTarget.ArrayBuffer, 0 );
                    GL.BindBuffer( BufferTarget.ElementArrayBuffer, 0 );
                    GL.BindTexture( TextureTarget.Texture2D, 0 );

                    foreach ( var glNode in Nodes )
                    {
                        glNode.Dispose();

                        foreach ( var geometry in glNode.Meshes )
                            geometry.Dispose();
                    }
                }

                mDisposed = true;
            }
        }

        // This code added to correctly implement the disposable pattern.
        public void Dispose()
        {
            // Do not change this code. Put cleanup code in Dispose(bool disposing) above.
            Dispose( true );
        }
        #endregion
    }

    public class DrawContext
    {
        public ShaderRegistry ShaderRegistry { get; init; }
        public GLCamera Camera { get; init; }
        public double AnimationTime { get; init; }
        public Mesh SelectedMesh { get; init; }
        public Material SelectedMaterial { get; init; }
        public System.Numerics.Matrix4x4 ModelTransform { get; init; } = System.Numerics.Matrix4x4.Identity;
        public Vector3 SceneAmbientColor { get; init; } = new Vector3(0.8f);
        public Vector3 SceneDiffuseColor { get; init; } = Vector3.One;
        public Vector3 SceneLightDirection { get; init; } = Vector3.Normalize(new Vector3(1, 1, 1));
        public bool EnvironmentFogEnabled { get; init; }
        public float EnvironmentFogStart { get; init; }
        public float EnvironmentFogEnd { get; init; }
        public System.Numerics.Vector4 EnvironmentFogColor { get; init; }
        public float EnvironmentFogOpacity { get; init; }
        public bool EnvironmentFloorFogEnabled { get; init; }
        public float EnvironmentFloorFogStart { get; init; }
        public float EnvironmentFloorFogEnd { get; init; }
        public System.Numerics.Vector4 EnvironmentFloorFogColor { get; init; }
        public float EnvironmentFloorFogStrength { get; init; } = 1f;
        public bool CustomCornerFogEnabled { get; init; }
        public Vector3 CustomCornerFogCenter { get; init; }
        public float CustomCornerFogRadius { get; init; }
        public float CustomCornerFogSpread { get; init; }
        public float CustomCornerFogHeight { get; init; }
        public float CustomCornerFogDensity { get; init; }
        public System.Numerics.Vector4 CustomCornerFogColor { get; init; }
        public float CustomCornerFogVolume { get; init; }
        public bool CustomCornerFogMotionEnabled { get; init; }
        public float CustomCornerFogMotionSpeed { get; init; }
        public float CustomCornerFogTime { get; init; }
    }
}
