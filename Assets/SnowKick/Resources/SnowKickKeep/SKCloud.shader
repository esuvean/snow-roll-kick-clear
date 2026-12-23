// 움직이는 구름: 폭신한 동그라미 여러 장이 늘 카메라를 보면서 바람을 따라 흘러간다 (움직임은 그래픽 카드가 계산해서 가볍다)
// 구름 하나하나의 자리와 크기는 SKClouds.cs 에서 정한다
Shader "SnowKick/Cloud"
{
    Properties
    {
        [NoScaleOffset] _MainTex ("Puff", 2D) = "white" {}
        _Top ("Top", Color) = (0.95, 0.96, 1, 1)
        _Low ("Low", Color) = (0.72, 0.8, 0.95, 1)
        _Hole ("Mountain x z r", Vector) = (0, -3, 20, 0)
        _Span ("Width", Float) = 150
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent" "IgnoreProjector" = "True" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                half4 _Top;
                half4 _Low;
                float4 _Hole;
                float _Span;
            CBUFFER_END

            struct Attributes
            {
                float4 cloud : POSITION;   // 구름 가운데
                float4 puff : TEXCOORD0;   // 가운데에서 떨어진 거리, 크기
                float4 info : TEXCOORD1;   // 네 귀퉁이 x y, 씨앗, 빠르기
                float4 look : TEXCOORD2;   // 밝기, 진하기
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 k : TEXCOORD1;      // 밝기, 진하기, 안개
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                float t = _Time.y, s = v.info.z, r = v.puff.w;
                float3 c = v.cloud.xyz;
                c.x = (frac((c.x + t * v.info.w) / _Span + 0.5) - 0.5) * _Span;              // 끝까지 가면 반대쪽에서 다시 나온다
                float a = saturate((_Span * 0.5 - abs(c.x)) / 9.0);
                float3 q = v.puff.xyz;
                q.x += sin(t * 0.33 + s * 2.0) * r * 0.10;
                q.y += sin(t * 0.47 + s) * r * 0.09;
                r *= 1.0 + 0.06 * sin(t * 0.6 + s * 3.0);
                float3 p = c + q;
                a *= smoothstep(0.0, 4.0, length(p.xz - _Hole.xy) - r * 0.3 - _Hole.z);      // 산에 닿으면 스르르 사라진다
                float3 pv = TransformWorldToView(TransformObjectToWorld(p));
                pv.xy += v.info.xy * r;
                o.positionCS = TransformWViewToHClip(pv);
                o.uv = v.info.xy * 0.5 + 0.5;
                o.k = float3(v.look.x, v.look.y * a, ComputeFogFactor(o.positionCS.z));
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                half4 m = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);
                half3 col = lerp(_Low.rgb, _Top.rgb, saturate(m.r * i.k.x));
                col = MixFog(col, i.k.z);
                return half4(col, m.a * i.k.y);
            }
            ENDHLSL
        }
    }
}
