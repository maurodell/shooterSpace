// Luz del proyector del menú (HUB 2): haz, aros que flotan y anillo de estado. Aditivo; no toca el alfa, porque se
// dibuja en una RenderTexture que la UI compone con alfa premultiplicado. La malla la arma holograma.py en Blender:
// color.r = intensidad, UV0 = (vuelta, altura).
Shader "NavesShooter/HazHolograma"
{
    Properties
    {
        [HDR] _Color ("Color", Color) = (0.35, 0.65, 1.0, 1)
        _Intensity ("Intensidad", Range(0, 4)) = 1
        _Soft ("Bordes suaves (conos)", Range(0, 4)) = 1.5
        _Streaks ("Rayas del haz", Range(0, 1)) = 0.45
        _StreakCount ("Cantidad de rayas (entero)", Float) = 22
        _Flow ("Ondas que suben", Range(0, 1)) = 0.3
        _Flicker ("Titileo", Range(0, 0.5)) = 0.08
        _Dim ("Atenuación (naves de los costados)", Range(0, 1)) = 1
        _Level ("Encendido", Range(0, 1)) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent+10" }
        Cull Off
        ZWrite Off
        ZTest LEqual
        Blend One One, Zero One

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _Color;
            float _StreakCount;
            half _Intensity, _Soft, _Streaks, _Flow, _Flicker, _Dim, _Level;
        CBUFFER_END

        struct Attributes
        {
            float4 positionOS : POSITION;
            float3 normalOS : NORMAL;
            half4 color : COLOR;
            float2 uv : TEXCOORD0;
        };

        struct Varyings
        {
            float4 positionCS : SV_POSITION;
            half power : COLOR;
            half3 normalWS : TEXCOORD0;
            float3 viewWS : TEXCOORD1;
            float2 uv : TEXCOORD2;
        };

        Varyings Vert(Attributes v)
        {
            Varyings o;
            float3 p = TransformObjectToWorld(v.positionOS.xyz);
            o.positionCS = TransformWorldToHClip(p);
            o.normalWS = TransformObjectToWorldNormal(v.normalOS);
            o.viewWS = GetWorldSpaceViewDir(p);
            o.power = v.color.r;
            o.uv = v.uv;
            return o;
        }

        half4 Frag(Varyings i) : SV_Target
        {
            half facing = abs(dot(normalize(i.normalWS), normalize(i.viewWS)));
            half k = i.power * _Intensity * _Level * _Dim;
            k *= _Soft > 0 ? pow(facing, _Soft) : 1;
            float a = i.uv.x * TWO_PI;
            half streak = sin(a * _StreakCount + _Time.y * 0.9) * sin(a * (_StreakCount - 9) - _Time.y * 0.6);
            k *= 1 - _Streaks * (0.5 + 0.5 * streak);
            k *= 1 - _Flow * (0.5 + 0.5 * sin(i.uv.y * 26 - _Time.y * 5));
            k *= 1 - _Flicker * (0.5 + 0.5 * sin(_Time.y * 31) * sin(_Time.y * 7.3));
            k *= smoothstep(0, 0.12, _Level * 1.12 - i.uv.y * (1 - _Level));
            return half4(_Color.rgb * k, 0);
        }
        ENDHLSL

        Pass
        {
            Name "Haz2D"
            Tags { "LightMode" = "Universal2D" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            ENDHLSL
        }

        Pass
        {
            Name "HazForward"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            ENDHLSL
        }
    }
}
