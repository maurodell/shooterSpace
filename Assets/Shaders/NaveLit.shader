// Naves 3D dentro del URP 2D Renderer: opaco, con profundidad y luz propia (no usa Light2D ni luces de escena).
// Color de vértice = color (sRGB), UV0 = (brillo, emisión / 4), UV1.x = metalizado. Los escribe exportar.py.
Shader "NavesShooter/NaveLit"
{
    Properties
    {
        _Tint ("Tinte", Color) = (1, 1, 1, 1)
        _KeyDir ("Luz principal: hacia la luz", Vector) = (-0.45, 0.55, -0.75, 0)
        [HDR] _KeyColor ("Luz principal", Color) = (1.0, 0.95, 0.9, 1)
        _FillDir ("Relleno: hacia la luz", Vector) = (0.8, -0.2, -0.3, 0)
        [HDR] _FillColor ("Relleno", Color) = (0.12, 0.16, 0.3, 1)
        _Ambient ("Ambiente", Color) = (0.42, 0.42, 0.52, 1)
        [HDR] _RimColor ("Contorno", Color) = (0.25, 0.7, 0.9, 1)
        _RimPower ("Contorno: exponente", Range(1, 8)) = 3.5
        _Specular ("Brillo especular", Range(0, 2)) = 0.7
        _Emission ("Emisión (motores)", Range(0, 4)) = 1
        _Glow ("Brillo del salto", Range(0, 1)) = 0
        [HDR] _GlowColor ("Color del brillo", Color) = (0.6, 2.2, 2.4, 1)
        _DepthPush ("Profundidad extra (partida)", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Transparent" }
        Cull Back
        ZWrite On
        ZTest LEqual
        Blend Off

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _Tint, _KeyColor, _FillColor, _Ambient, _RimColor, _GlowColor;
            float4 _KeyDir, _FillDir;
            half _RimPower, _Specular, _Emission, _Glow;
            float _DepthPush;
        CBUFFER_END

        struct Attributes
        {
            float4 positionOS : POSITION;
            float3 normalOS : NORMAL;
            half4 color : COLOR;
            float2 uv0 : TEXCOORD0;
            float2 uv1 : TEXCOORD1;
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };

        struct Varyings
        {
            float4 positionCS : SV_POSITION;
            half3 color : COLOR;
            half3 normalWS : TEXCOORD0;
            float3 viewWS : TEXCOORD1;
            half3 surface : TEXCOORD2; // brillo, emisión, metalizado
        };

        Varyings Vert(Attributes v)
        {
            UNITY_SETUP_INSTANCE_ID(v);
            Varyings o;
            float3 p = TransformObjectToWorld(v.positionOS.xyz);
            o.positionCS = TransformWorldToHClip(p);
            // Solo la profundidad se corre hacia el fondo: así el modelo no tapa lo que se dibuja en z = 0 (proyectiles,
            // chispas), que se ordena por sortingOrder, y su lugar en pantalla no cambia.
            float4 pushed = TransformWorldToHClip(p + float3(0, 0, _DepthPush));
            o.positionCS.z = pushed.z / pushed.w * o.positionCS.w;
            o.normalWS = TransformObjectToWorldNormal(v.normalOS);
            o.viewWS = GetWorldSpaceViewDir(p);
            half3 c = v.color.rgb; // sRGB a lineal, aproximación polinómica
            o.color = c * (c * (c * 0.305306011 + 0.682171111) + 0.012522878) * _Tint.rgb;
            o.surface = half3(v.uv0.x, v.uv0.y * 4, v.uv1.x);
            return o;
        }

        half3 Light(half3 n, half3 v, float3 dir, half3 color, half3 albedo, half3 f0, half shine, half energy)
        {
            half3 l = normalize(dir);
            half d = saturate(dot(n, l));
            half s = pow(saturate(dot(n, normalize(l + v))), shine) * energy;
            return color * d * (albedo + f0 * s);
        }

        half4 Frag(Varyings i) : SV_Target
        {
            half3 n = normalize(i.normalWS);
            half3 v = normalize(i.viewWS);
            half gloss = saturate(i.surface.x);
            half metal = saturate(i.surface.z);
            half3 albedo = i.color * (1 - metal * 0.5);
            half3 f0 = lerp(half3(0.08, 0.08, 0.08), i.color, metal);
            half shine = exp2(2 + gloss * 7);
            half energy = _Specular * (shine + 8) * 0.04;
            half3 c = albedo * _Ambient.rgb * (0.75 + 0.25 * n.y);
            c += Light(n, v, _KeyDir.xyz, _KeyColor.rgb, albedo, f0, shine, energy);
            c += Light(n, v, _FillDir.xyz, _FillColor.rgb, albedo, f0, shine, energy);
            c += _RimColor.rgb * pow(1 - saturate(dot(n, v)), _RimPower) * (0.15 + 0.85 * gloss);
            c += i.color * i.surface.y * _Emission;
            c = lerp(c, half3(1, 1, 1), _Glow * 0.6) + _GlowColor.rgb * _Glow;
            return half4(c, 1);
        }
        ENDHLSL

        Pass
        {
            Name "Nave2D"
            Tags { "LightMode" = "Universal2D" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            ENDHLSL
        }

        Pass
        {
            Name "NaveForward"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            ENDHLSL
        }
    }
}
