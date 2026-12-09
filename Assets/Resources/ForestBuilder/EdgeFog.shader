Shader "ForestBuilder/Edge Fog"
{
    Properties
    {
        _FogColor ("Fog Color", Color) = (0.83, 0.89, 0.92, 0.95)
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _FogColor;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float2 worldXZ : TEXCOORD1;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                output.worldXZ = TransformObjectToWorld(input.positionOS.xyz).xz;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 p = input.worldXZ;
                half cloud = sin(dot(p, float2(0.19, 0.14)) + _Time.y * 0.24);
                cloud += 0.5 * sin(dot(p, float2(-0.23, 0.31)) - _Time.y * 0.18);
                half nearFade = lerp(0.28, 1.0, smoothstep(0.0, 3.8, input.uv.y + cloud * 0.45));
                half farFade = 1.0 - smoothstep(0.74, 1.0, input.uv.x);
                half3 tint = _FogColor.rgb * (0.96 + cloud * 0.036);
                return half4(tint, _FogColor.a * nearFade * farFade);
            }
            ENDHLSL
        }
    }
}
