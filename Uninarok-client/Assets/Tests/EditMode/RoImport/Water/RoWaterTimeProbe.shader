// Só para os testes da água (T11.6): grava em R o mesmo _TimeParameters.x que o Shader Graph lê, para o teste saber qual
// instante a GPU está usando. Não vai para o player.
Shader "Hidden/Uninarok/Tests/RoWaterTimeProbe"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" }
        Pass
        {
            Name "Probe"
            Tags { "LightMode" = "UniversalForward" }
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attr { float4 positionOS : POSITION; };
            struct Vary { float4 positionCS : SV_POSITION; };

            Vary Vert(Attr a)
            {
                Vary v;
                v.positionCS = TransformObjectToHClip(a.positionOS.xyz);
                return v;
            }

            float4 Frag(Vary v) : SV_Target
            {
                return float4(_TimeParameters.x, 0, 0, 1);
            }
            ENDHLSL
        }
    }
}
