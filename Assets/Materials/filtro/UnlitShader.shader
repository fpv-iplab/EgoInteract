Shader "Custom/AriaMaskShader_Transparent"
{
    Properties
    {
        _MaskRadius ("Mask Radius", Range(0.0, 1.0)) = 0.45
        _Softness ("Edge Softness", Range(0.0001, 0.2)) = 0.01
        _MaskColor ("Mask Color", Color) = (0, 0, 0, 1)
    }

    SubShader
    {
        Tags
        {
            "RenderType"="Transparent"
            "Queue"="Transparent"
            "RenderPipeline"="HDRenderPipeline"
        }

        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            Name "Forward"
            
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
            #include "Packages/com.unity.render-pipelines.high-definition/Runtime/ShaderLibrary/ShaderVariables.hlsl"

            struct Attributes
            {
                float3 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            CBUFFER_START(UnityPerMaterial)
                float _MaskRadius;
                float _Softness;
                float4 _MaskColor;
            CBUFFER_END

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS);
                output.uv = input.uv;
                return output;
            }

            float4 frag(Varyings input) : SV_Target
            {
                float2 center = float2(0.5, 0.5);
                float dist = distance(input.uv, center);

                float alpha = smoothstep(_MaskRadius - _Softness, _MaskRadius, dist);

                float4 col = _MaskColor;
                col.a *= alpha;
                return col;
            }
            ENDHLSL
        }
    }
}
