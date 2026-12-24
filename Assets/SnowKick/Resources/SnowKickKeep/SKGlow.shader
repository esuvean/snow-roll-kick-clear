// 반짝이 전용: 별똥별 꼬리, 별가루, 번쩍이는 빛 (SKSpark.cs 에서 자리와 색을 정한다)
// 하얀 눈 위에서도 보이도록 '빛 더하기'와 '덧칠하기'를 섞는다
Shader "SnowKick/Glow"
{
    Properties
    {
        [NoScaleOffset] _MainTex ("Shapes", 2D) = "white" {}
        _Add ("Additive", Range(0, 1)) = 0.22
        _Power ("Brightness", Float) = 1.2
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent+10" "IgnoreProjector" = "True" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                float _Add;
                float _Power;
            CBUFFER_END

            struct Attributes { float4 pos : POSITION; float4 col : COLOR; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float4 col : COLOR; float2 uv : TEXCOORD0; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.pos.xyz);
                o.col = float4(v.col.rgb * v.col.rgb, v.col.a);
                o.uv = v.uv;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                half4 m = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);   // r = 가운데 하얀 심, a = 모양
                half a = m.a * i.col.a;
                half3 c = lerp(i.col.rgb, half3(1, 1, 1), m.r) * _Power;
                return half4(c * a, a * (1 - _Add));
            }
            ENDHLSL
        }
    }
}
