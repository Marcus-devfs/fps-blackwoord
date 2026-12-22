// Additive glow without fog: the torch beam and its halo, and (with _Sky = 1) stars and moon pinned to the far plane
// so hills and trees at any distance cover them.
Shader "TheLastCounty/Glow"
{
    Properties
    {
        [MainTexture] _BaseMap ("Base", 2D) = "white" {}
        [HDR] [MainColor] _BaseColor ("Color", Color) = (1,1,1,1)
        _Sky ("Sky", Float) = 0
        _Haze ("Haze", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Name "Glow"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha One
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                float4 _BaseColor;
                float _Sky;
                float _Haze;
            CBUFFER_END
            struct A { float4 pos : POSITION; float2 uv : TEXCOORD0; half4 col : COLOR; };
            struct V { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; half4 col : COLOR; float3 wp : TEXCOORD1; };
            V vert (A i)
            {
                V o;
                o.wp = TransformObjectToWorld(i.pos.xyz);
                o.pos = TransformWorldToHClip(o.wp);
                if (_Sky > 0.5)
                {
                #if UNITY_REVERSED_Z
                    o.pos.z = o.pos.w * 1e-7;
                #else
                    o.pos.z = o.pos.w * 0.9999999;
                #endif
                }
                o.uv = i.uv * _BaseMap_ST.xy + _BaseMap_ST.zw;
                o.col = i.col;
                return o;
            }
            half4 frag (V i) : SV_Target
            {
                half4 c = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv) * _BaseColor * i.col;
                // thin haze drifting through the beam
                float3 p = i.wp; float t = _Time.y;
                float h = sin(p.x * 0.9 + t * 0.35 + sin(p.y * 1.3 - t * 0.25) * 1.1) * sin(p.z * 0.8 - t * 0.22 + sin(p.x * 0.6) * 1.1);
                c.a *= saturate(1.0 + _Haze * h);
                return c;
            }
            ENDHLSL
        }
    }
}
