// Llamas de los propulsores (EngineFlames): aditivo y HDR, así dispara el bloom. Un quad por tobera.
// UV0 = (-1..1 a lo ancho, 0..1 de la tobera a la punta), UV1 = (largo, semilla). `_Level` estira la llama.
Shader "NavesShooter/FuegoMotor"
{
    Properties
    {
        [HDR] _CoreColor ("Núcleo", Color) = (2.6, 2.2, 1.5, 1)
        [HDR] _MidColor ("Medio", Color) = (2.4, 0.95, 0.15, 1)
        [HDR] _TipColor ("Borde y punta", Color) = (1.3, 0.16, 0.03, 1)
        _Flicker ("Parpadeo del largo", Range(0, 0.5)) = 0.18
        _Speed ("Velocidad del fuego", Float) = 9
        [HideInInspector] _Level ("Nivel", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent" }
        Cull Off
        ZWrite Off
        Blend One One

        Pass
        {
            Tags { "LightMode" = "Universal2D" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _CoreColor, _MidColor, _TipColor;
                float _Flicker, _Speed, _Level;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                float2 data : TEXCOORD1;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 uv : TEXCOORD0; // ancho, largo, semilla
            };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                float t = _Time.y * _Speed;
                float seed = v.data.y;
                float flick = 1 + _Flicker * (sin(t * 5.1 + seed * 7) * 0.6 + sin(t * 8.7 + seed * 13) * 0.4);
                float3 p = v.positionOS.xyz;
                p.y -= v.uv.y * v.data.x * _Level * flick;
                o.positionCS = TransformObjectToHClip(p);
                o.uv = float3(v.uv, seed);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float t = _Time.y * _Speed;
                float v = i.uv.y;
                // La llama ondula cada vez más hacia la punta.
                float x = i.uv.x + (sin(v * 9 - t * 2.3 + i.uv.z * 5) + sin(v * 17 - t * 3.7 + i.uv.z * 11) * 0.5) * 0.12 * v;
                float width = 0.62 * sqrt(saturate(1 - v)) + 0.02;
                float body = saturate(1 - abs(x) / width);
                float heat = body * (1 - v * 0.75);
                half3 c = lerp(_TipColor.rgb, _MidColor.rgb, smoothstep(0.1, 0.45, heat));
                c = lerp(c, _CoreColor.rgb, smoothstep(0.45, 0.85, heat));
                return half4(c * smoothstep(0, 0.35, body) * saturate((1 - v) * 1.6) * saturate(_Level * 2), 1);
            }
            ENDHLSL
        }
    }
}
