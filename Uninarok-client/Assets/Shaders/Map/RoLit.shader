// Uninarok/RoLit (PLAN-0006 4.4, D21; SPEC-0006 FR-8): o shader dos materiais do terreno e dos modelos.
// O cliente original soma a luz por canal e a limita a 1: cor = albedo · min(1, ambiente + max(0, N·L) · sol). O URP Lit não
// limita a soma. Este shader é o URP Simple Lit (propriedades, entrada, vértice, InputData e os passes de sombra e
// profundidade, por include e UsePass); só o fragmento do passe de frente é nosso: ele soma ambiente e sol (com a sombra em
// tempo real), limita a 1, soma por cima as lâmpadas (luzes adicionais do URP, PLAN-0006 4.14, D29) e multiplica pelo albedo:
// cor = albedo · (min(1, ambiente + sol) + lâmpadas). Escrito à mão.
Shader "Uninarok/RoLit"
{
    // As propriedades do Simple Lit, para o mesmo CBUFFER (SRP Batcher) nos passes reaproveitados.
    Properties
    {
        [MainTexture] _BaseMap("Base Map (RGB) Alpha (A)", 2D) = "white" {}
        [MainColor]   _BaseColor("Base Color", Color) = (1, 1, 1, 1)

        _Cutoff("Alpha Clipping", Range(0.0, 1.0)) = 0.5

        _Smoothness("Smoothness", Range(0.0, 1.0)) = 0.0
        _SpecColor("Specular Color", Color) = (0.5, 0.5, 0.5, 0.5)
        _SpecGlossMap("Specular Map", 2D) = "white" {}
        _SmoothnessSource("Smoothness Source", Float) = 0.0
        _SpecularHighlights("Specular Highlights", Float) = 0.0

        [HideInInspector] _BumpScale("Scale", Float) = 1.0
        [NoScaleOffset] _BumpMap("Normal Map", 2D) = "bump" {}

        [HDR] _EmissionColor("Emission Color", Color) = (0,0,0)
        [NoScaleOffset]_EmissionMap("Emission Map", 2D) = "white" {}

        // Estado de mistura, definido pelo importador (RoMaterialFactory.Setup).
        _Surface("__surface", Float) = 0.0
        _Blend("__blend", Float) = 0.0
        _Cull("__cull", Float) = 2.0
        [ToggleUI] _AlphaClip("__clip", Float) = 0.0
        [HideInInspector] _SrcBlend("__src", Float) = 1.0
        [HideInInspector] _DstBlend("__dst", Float) = 0.0
        [HideInInspector] _SrcBlendAlpha("__srcA", Float) = 1.0
        [HideInInspector] _DstBlendAlpha("__dstA", Float) = 0.0
        [HideInInspector] _ZWrite("__zw", Float) = 1.0
        [HideInInspector] _BlendModePreserveSpecular("_BlendModePreserveSpecular", Float) = 0.0
        [HideInInspector] _AlphaToMask("__alphaToMask", Float) = 0.0

        [ToggleUI] _ReceiveShadows("Receive Shadows", Float) = 1.0
        _QueueOffset("Queue offset", Float) = 0.0

        [HideInInspector] _MainTex("BaseMap", 2D) = "white" {}
        [HideInInspector] _Color("Base Color", Color) = (1, 1, 1, 1)
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "RenderPipeline" = "UniversalPipeline"
            "UniversalMaterialType" = "SimpleLit"
            "IgnoreProjector" = "True"
        }
        LOD 300

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            Blend[_SrcBlend][_DstBlend], [_SrcBlendAlpha][_DstBlendAlpha]
            ZWrite[_ZWrite]
            Cull[_Cull]
            AlphaToMask[_AlphaToMask]

            HLSLPROGRAM
            #pragma target 2.0

            #pragma vertex LitPassVertexSimple
            #pragma fragment RoLitFragment

            // Keywords do material (as do Simple Lit que o importador usa).
            #pragma shader_feature_local _RECEIVE_SHADOWS_OFF
            #pragma shader_feature_local_fragment _SURFACE_TYPE_TRANSPARENT
            #pragma shader_feature_local_fragment _ALPHATEST_ON

            // Keywords do URP (as do passe de frente do Simple Lit, menos decalques).
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _LIGHT_FALLOFF_QUADRATIC
            #pragma multi_compile _ EVALUATE_SH_MIXED EVALUATE_SH_VERTEX
            #pragma multi_compile _ LIGHTMAP_SHADOW_MIXING
            #pragma multi_compile _ SHADOWS_SHADOWMASK
            #pragma multi_compile _ _LIGHT_LAYERS
            #pragma multi_compile_fragment _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile _ _EXPOSURE
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _SCREEN_SPACE_IRRADIANCE
            #pragma multi_compile_fragment _ _LIGHT_COOKIES
            #pragma multi_compile_fragment _ _VOLUMETRIC_FOG
            #pragma multi_compile_fragment _FOG_ANALYTIC _FOG_VOLUMETRIC
            #pragma shader_feature_local_fragment _TRANSPARENT_RECEIVE_FOG
            #include_with_pragmas "Packages/com.unity.render-pipelines.core/ShaderLibrary/FoveatedRenderingKeywords.hlsl"
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/ProbeVolumeVariants.hlsl"
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"

            #pragma multi_compile _ DIRLIGHTMAP_COMBINED
            #pragma multi_compile _ LIGHTMAP_ON
            #pragma multi_compile_fragment _ LIGHTMAP_BICUBIC_SAMPLING
            #pragma multi_compile_fragment _ REFLECTION_PROBE_ROTATION
            #pragma multi_compile _ DYNAMICLIGHTMAP_ON
            #pragma multi_compile _ USE_LEGACY_LIGHTMAPS
            #pragma multi_compile_fragment _ DEBUG_DISPLAY
            #pragma multi_compile _ LOD_FADE_CROSSFADE

            #pragma multi_compile_instancing
            #pragma instancing_options renderinglayer
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"

            #define BUMP_SCALE_NOT_SUPPORTED 1

            #include "Packages/com.unity.render-pipelines.universal/Shaders/SimpleLitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/SimpleLitForwardPass.hlsl"

            // Globais das lâmpadas (MapLamps, runtime): _RoLampsOn liga e desliga a soma; _RoLampNormalWeight é o peso da normal.
            float _RoLampsOn;
            float _RoLampNormalWeight;

            // O fragmento do Simple Lit (LitPassFragmentSimple): ambiente + sol limitados a 1, mais as lâmpadas, vezes o albedo.
            void RoLitFragment(
                Varyings input
                , out half4 outColor : SV_Target0
            #ifdef _WRITE_RENDERING_LAYERS
                , out uint outRenderingLayers : SV_Target1
            #endif
            )
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                SurfaceData surfaceData;
                InitializeSimpleLitSurfaceData(input.uv, surfaceData, false, false, false, false, false, false);

                LODFadeCrossFade(input.positionCS);

                InputData inputData;
                InitializeInputData(input, surfaceData.normalTS, inputData);
                SETUP_DEBUG_TEXTURE_DATA(inputData, UNDO_TRANSFORM_TEX(input.uv, _BaseMap));
                InitializeBakedGIData(input, inputData);

                half3 albedo = surfaceData.albedo;

                // Sol e ambiente: mesma conta do UniversalFragmentBlinnPhong (sombra, oclusão, GI misturado ao sol), limitada a 1.
                // A sombra do sol só entra aqui, na parcela do sol (FR-8); as lâmpadas ficam de fora dela.
                uint meshRenderingLayers = GetMeshRenderingLayer();
                half4 shadowMask = CalculateShadowMask(inputData);
                AmbientOcclusionFactor aoFactor = CreateAmbientOcclusionFactor(inputData, surfaceData, IsSurfaceTypeTransparent());
                Light mainLight = GetMainLight(inputData, shadowMask, aoFactor, ReceiveShadows(), IsSurfaceTypeTransparent());
                MixRealtimeAndBakedGI(mainLight, inputData.normalWS, inputData.bakedGI, aoFactor);

                half3 sunAndAmbient = inputData.bakedGI;
                if (IsMatchingLightLayer(mainLight, meshRenderingLayers))
                {
                    half3 sunColor = mainLight.color * (mainLight.distanceAttenuation * mainLight.shadowAttenuation);
                    sunAndAmbient += LightingLambert(sunColor, mainLight.direction, inputData.normalWS);
                }
                sunAndAmbient = min(sunAndAmbient, 1.0);

                // Lâmpadas (D29, FR-25): soma à parte, depois do limite, pelo laço do URP (aglomerado no Forward+). Cada uma:
                // cor · atenuação · lerp(1, saturate(N·L), peso da normal). Sem sombra (as lâmpadas não projetam). Desligadas
                // pelo global _RoLampsOn = 0.
                half3 lamps = half3(0.0, 0.0, 0.0);
            #if defined(_ADDITIONAL_LIGHTS)
                uint pixelLightCount = GetAdditionalLightsCount();
            #if USE_CLUSTER_LIGHT_LOOP
                [loop] for (uint lightIndex = 0; lightIndex < min(URP_FP_DIRECTIONAL_LIGHTS_COUNT, MAX_VISIBLE_LIGHTS); lightIndex++)
                {
                    CLUSTER_LIGHT_LOOP_SUBTRACTIVE_LIGHT_CHECK
                    Light dirLight = GetAdditionalLight(lightIndex, inputData.positionWS);
                    if (IsMatchingLightLayer(dirLight, meshRenderingLayers))
                        lamps += dirLight.color * (dirLight.distanceAttenuation
                            * lerp(1.0, saturate(dot(inputData.normalWS, dirLight.direction)), _RoLampNormalWeight));
                }
            #endif
                LIGHT_LOOP_BEGIN(pixelLightCount)
                    Light lamp = GetAdditionalLight(lightIndex, inputData.positionWS);
                    if (IsMatchingLightLayer(lamp, meshRenderingLayers))
                        lamps += lamp.color * (lamp.distanceAttenuation
                            * lerp(1.0, saturate(dot(inputData.normalWS, lamp.direction)), _RoLampNormalWeight));
                LIGHT_LOOP_END
            #endif
            #if defined(_ADDITIONAL_LIGHTS_VERTEX)
                lamps += inputData.vertexLighting;
            #endif

                half4 color = half4(albedo * (sunAndAmbient + lamps * _RoLampsOn), surfaceData.alpha);
                color.rgb = ClampExposed(inputData.preExposureMultiplier * BlendDistanceFog(color.rgb, input.positionCS));
            #if defined(_TRANSPARENT_RECEIVE_FOG)
                if (IsSurfaceTypeTransparent())
                    color.rgb = MixVolumetricFog(color.rgb, color.a, _Blend, false, input.positionCS);
            #endif
                color.a = OutputAlpha(color.a, IsSurfaceTypeTransparent());

                outColor = color;

            #ifdef _WRITE_RENDERING_LAYERS
                outRenderingLayers = EncodeMeshRenderingLayer();
            #endif
            }
            ENDHLSL
        }

        UsePass "Universal Render Pipeline/Simple Lit/SHADOWCASTER"
        UsePass "Universal Render Pipeline/Simple Lit/DEPTHONLY"
        UsePass "Universal Render Pipeline/Simple Lit/DEPTHNORMALS"
    }

    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
