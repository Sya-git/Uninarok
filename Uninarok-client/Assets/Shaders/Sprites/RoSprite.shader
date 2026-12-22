// Uninarok/RoSprite (PLAN-0007 4.7, SPEC-0007 FR-1, FR-7): URP unlit sprite shader with an optional palette swap.
// Built on URP's Sprite-Unlit-Default (flip, renderer colour, instancing). When _PaletteOn is set (SpritePalette, through
// a property block) a pixel whose palette index (the sprite's secondary texture _IndexTex, R8) is above 0 takes its colour
// from _PaletteTex (256 x 1, point) and keeps its alpha. True-colour pixels have index 0 and are unchanged. Hand-written.
// _DepthBias (PLAN-0009 D7, SPEC-0009 FR-10) moves the depth the pixel is tested with toward the camera, in world units
// along the view axis; the position on screen and the size do not change. 0 (default) renders as before.
// With a bias, the depth is also never farther than that of an upright picture (PLAN-0009 4.10, D28, D29, SPEC-0009 FR-16):
// where the pixel's view ray meets the vertical plane through the ground point that faces the camera. The layer's height
// above its ground point comes in the z scale of its matrix (SpriteActor.SetGround); one that was not set changes nothing.
Shader "Uninarok/RoSprite"
{
    Properties
    {
        _MainTex ("Sprite Texture", 2D) = "white" {}
        [NoScaleOffset] _IndexTex ("Palette Index (secondary texture)", 2D) = "black" {}
        [NoScaleOffset] _PaletteTex ("Palette (256 x 1)", 2D) = "black" {}
        [Toggle] _PaletteOn ("Use Palette", Float) = 0
        _DepthBias ("Depth Bias (world units toward the camera)", Float) = 0
        // Água (SPEC-0006 FR-15, PLAN-0006 4.13): abaixo da altura mundial _WaterLevel, rgb = lerp(rgb, rgb * _WaterTint, _WaterStrength).
        _WaterLevel ("Water Level (world y)", Float) = -1000000
        _WaterTint ("Water Tint", Color) = (1,1,1,1)
        _WaterStrength ("Water Strength", Range(0, 1)) = 0

        // Legacy properties, as in URP's sprite shaders, so the material falls back gracefully.
        [HideInInspector] _Color ("Tint", Color) = (1,1,1,1)
        [HideInInspector] _RendererColor ("RendererColor", Color) = (1,1,1,1)
        [HideInInspector] _AlphaTex ("External Alpha", 2D) = "white" {}
        [HideInInspector] _EnableExternalAlpha ("Enable External Alpha", Float) = 0
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"

            #pragma vertex RoSpriteVertex
            #pragma fragment RoSpriteFragment
            #pragma multi_compile_instancing
            // Lâmpadas (SPEC-0006 FR-26): as mesmas variantes de luzes adicionais que o RoLit usa, para o laço do URP (Forward+).
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile _ _LIGHT_FALLOFF_QUADRATIC
            // Neblina (SPEC-0006 FR-22): as variantes do URP 17 (FOG_LINEAR/EXP/EXP2), como no RoLit.
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RealtimeLights.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DistanceFog.hlsl"

            struct Attributes
            {
                COMMON_2D_INPUTS
                half4 color : COLOR;
            };

            struct Varyings
            {
                COMMON_2D_OUTPUTS_SHARED
                half4 color : COLOR;
                float worldY : TEXCOORD4; // altura mundial do fragmento, para a água
            };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            TEXTURE2D(_IndexTex);
            SAMPLER(sampler_IndexTex);
            TEXTURE2D(_PaletteTex);
            SAMPLER(sampler_PaletteTex);

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float _PaletteOn;
                float _DepthBias;
                float _WaterLevel;
                half4 _WaterTint;
                float _WaterStrength;
            CBUFFER_END

            // Globais das lâmpadas (MapLamps, runtime): _RoLampsOn liga e desliga o tom; _RoLampTintStrength é a força (0 a 1).
            float _RoLampsOn;
            float _RoLampTintStrength;

            // Soma das lâmpadas na posição do pivô da unidade (uma amostra por unidade, contínua no espaço): cor · atenuação.
            half3 SumLampsAtPivot()
            {
                half3 lamps = half3(0.0, 0.0, 0.0);
            #if defined(_ADDITIONAL_LIGHTS)
                float4x4 m = GetObjectToWorldMatrix();
                InputData inputData = (InputData)0; // os macros do cluster leem inputData.positionWS e normalizedScreenSpaceUV
                inputData.positionWS = float3(m._m03, m._m13, m._m23);
                inputData.normalizedScreenSpaceUV = ComputeNormalizedDeviceCoordinatesWithZ(inputData.positionWS, UNITY_MATRIX_VP).xy;
                uint pixelLightCount = GetAdditionalLightsCount();
            #if USE_CLUSTER_LIGHT_LOOP
                [loop] for (uint lightIndex = 0; lightIndex < min(URP_FP_DIRECTIONAL_LIGHTS_COUNT, MAX_VISIBLE_LIGHTS); lightIndex++)
                {
                    CLUSTER_LIGHT_LOOP_SUBTRACTIVE_LIGHT_CHECK
                    Light dirLight = GetAdditionalLight(lightIndex, inputData.positionWS);
                    lamps += dirLight.color * dirLight.distanceAttenuation;
                }
            #endif
                LIGHT_LOOP_BEGIN(pixelLightCount)
                    Light lamp = GetAdditionalLight(lightIndex, inputData.positionWS);
                    lamps += lamp.color * lamp.distanceAttenuation;
                LIGHT_LOOP_END
            #endif
                return lamps;
            }

            // SpriteActor.HeightOffset: keeps the z scale that carries the height positive.
            #define HEIGHT_OFFSET 16.0

            // View-space z of the upright plane on this point's view ray, or plainZ where that is nearer (perspective only).
            float NearerOfUpright(float3 positionVS, float plainZ)
            {
                float4x4 m = GetObjectToWorldMatrix();
                float height = length(float3(m._m02, m._m12, m._m22)) - HEIGHT_OFFSET;
                float3 groundVS = TransformWorldToView(float3(m._m03, m._m13, m._m23));
                groundVS.y -= height; // the sprite's up is the screen's
                float3 upVS = float3(UNITY_MATRIX_V._m01, UNITY_MATRIX_V._m11, UNITY_MATRIX_V._m21);
                float3 n = float3(0.0, 0.0, -1.0) + upVS.z * upVS; // the view direction made horizontal
                float along = dot(n, positionVS);
                float ground = dot(n, groundVS);
                // Straight down, or a ray that does not meet the plane in front of the camera.
                if (unity_OrthoParams.w > 0.5 || dot(n, n) < 1e-4 || along < 1e-4 || ground < 1e-4) return plainZ;
                // Not past the near plane: a tall unit close to the camera would be clipped.
                float uprightZ = min(positionVS.z * ground / along, -_ProjectionParams.y * 1.01);
                return max(plainZ, uprightZ); // the view looks along -z
            }

            Varyings RoSpriteVertex(Attributes input)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                SetUpSpriteInstanceProperties();
                input.positionOS = UnityFlipSprite(input.positionOS, unity_SpriteProps.xy);
                o.positionCS = TransformObjectToHClip(input.positionOS);
                if (_DepthBias != 0.0)
                {
                    // Only z / w changes: the clip-space z of the point moved along the view axis, kept on this vertex's w.
                    float3 positionVS = TransformWorldToView(TransformObjectToWorld(input.positionOS));
                    positionVS.z = NearerOfUpright(positionVS, positionVS.z + _DepthBias);
                    float4 biased = TransformWViewToHClip(positionVS);
                    o.positionCS.z = biased.z / biased.w * o.positionCS.w;
                }
                o.worldY = TransformObjectToWorld(input.positionOS).y;
                o.uv = input.uv;
                o.color = input.color * _Color * unity_SpriteColor;
                return o;
            }

            half4 RoSpriteFragment(Varyings input) : SV_Target
            {
                half4 c = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
                if (_PaletteOn > 0.5)
                {
                    float index = floor(SAMPLE_TEXTURE2D(_IndexTex, sampler_IndexTex, input.uv).r * 255.0 + 0.5);
                    if (index > 0.5)
                        c.rgb = SAMPLE_TEXTURE2D_LOD(_PaletteTex, sampler_PaletteTex, float2((index + 0.5) / 256.0, 0.5), 0).rgb;
                }
                c *= input.color;
                // Abaixo do nível da água: tinge o rgb, sem mexer no alfa (nada é cortado).
                if (input.worldY < _WaterLevel)
                    c.rgb = lerp(c.rgb, c.rgb * _WaterTint.rgb, _WaterStrength);
                // Lâmpadas (FR-26): k = saturate(max(L)), tom = lerp(1, L / max(L, eps), k). O tom nunca passa de 1, então o
                // sprite nunca fica mais claro que a textura. Sem luzes L = 0, k = 0 e o tom é 1.
                half3 lamps = SumLampsAtPivot() * _RoLampsOn;
                half peak = max(lamps.r, max(lamps.g, lamps.b));
                half k = saturate(peak) * _RoLampTintStrength;
                half3 tone = lerp(half3(1.0, 1.0, 1.0), lamps / max(peak, 1e-4), k);
                c.rgb *= tone;
                // Neblina do RenderSettings (FR-22), o MixFog do URP 17: sem neblina o resultado é o mesmo.
                c.rgb = BlendDistanceFog(c.rgb, input.positionCS);
                return c;
            }
            ENDHLSL
        }
    }

    Fallback "Universal Render Pipeline/2D/Sprite-Unlit-Default"
}
