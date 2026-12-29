// Nave proyectada como holograma en el menú (HUB 2). La malla la arma holograma.py en Blender:
// color de vértice = color original (sRGB), UV0 = (línea de luz, emisión), UV1.x = claridad de la pieza.
// Se dibuja en una RenderTexture transparente que la UI compone con alfa premultiplicado: escribe profundidad y no
// mezcla, así se ve solo la superficie de adelante (no las piezas internas) y el alfa deja pasar el fondo.
Shader "NavesShooter/Holograma"
{
    Properties
    {
        [HDR] _Color ("Color", Color) = (0.42, 0.74, 1.0, 1)
        _ColorMix ("Color original de la nave", Range(0, 1)) = 0.2
        _Opacity ("Opacidad del cuerpo", Range(0, 1)) = 0.72

        [Header(Luz)]
        _Ambient ("Base", Range(0, 1)) = 0.09
        _Top ("Desde arriba", Range(0, 1)) = 0.2
        _Rim ("Contorno", Range(0, 3)) = 0.9
        _RimPower ("Contorno: exponente", Range(0.5, 8)) = 2.4
        _Lines ("Aristas y paneles", Range(0, 3)) = 0.9

        [Header(Proyeccion)]
        _ScanDensity ("Franjas por unidad", Float) = 5
        _ScanStrength ("Franjas: contraste", Range(0, 1)) = 0.45
        _ScanSpeed ("Franjas: velocidad", Float) = 0.35
        _Sweep ("Barrido", Range(0, 2)) = 0.55
        _SweepPeriod ("Barrido: segundos", Float) = 4.5
        _Flicker ("Titileo", Range(0, 0.5)) = 0.07
        _Glitch ("Corte horizontal (unidades)", Range(0, 1)) = 0.22

        [Header(Estado)]
        _Reveal ("Materialización", Range(0, 1)) = 1
        _HeightMin ("Altura mínima", Float) = 0.9
        _HeightMax ("Altura máxima", Float) = 5
        _Dim ("Atenuación (naves de los costados)", Range(0, 1)) = 1
        _Flash ("Destello (compra)", Range(0, 1)) = 0
        _FlashColor ("Color del destello", Color) = (0.22, 1, 0.53, 1)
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
            half4 _Color, _FlashColor;
            half _ColorMix, _Opacity, _Ambient, _Top, _Rim, _RimPower, _Lines;
            float _ScanDensity, _ScanSpeed, _SweepPeriod, _HeightMin, _HeightMax;
            half _ScanStrength, _Sweep, _Flicker, _Glitch, _Reveal, _Dim, _Flash;
        CBUFFER_END

        struct Attributes
        {
            float4 positionOS : POSITION;
            float3 normalOS : NORMAL;
            half4 color : COLOR;
            float2 uv0 : TEXCOORD0;
            float2 uv1 : TEXCOORD1;
        };

        struct Varyings
        {
            float4 positionCS : SV_POSITION;
            half3 color : COLOR;
            half3 normalWS : TEXCOORD0;
            float3 viewWS : TEXCOORD1;
            float4 surface : TEXCOORD2; // línea, emisión, claridad, altura en unidades del modelo
        };

        float Hash(float x) { return frac(sin(x * 127.1) * 43758.5453); }

        Varyings Vert(Attributes v)
        {
            Varyings o;
            float height = v.positionOS.y;
            // Cada tanto una franja de la imagen se corre un instante.
            float tick = floor(_Time.y * 14);
            float cut = step(0.965, Hash(tick)) * step(0.6, Hash(floor(height * 2.5) + tick * 0.37));
            float3 p = TransformObjectToWorld(v.positionOS.xyz);
            p += UNITY_MATRIX_V[0].xyz * (cut * _Glitch * (Hash(tick + 3.1) - 0.5) * 2 * length(UNITY_MATRIX_M._m00_m10_m20));
            o.positionCS = TransformWorldToHClip(p);
            o.normalWS = TransformObjectToWorldNormal(v.normalOS);
            o.viewWS = GetWorldSpaceViewDir(p);
            half3 c = v.color.rgb; // sRGB a lineal, aproximación polinómica
            o.color = c * (c * (c * 0.305306011 + 0.682171111) + 0.012522878);
            o.surface = float4(v.uv0, v.uv1.x, height);
            return o;
        }

        half4 Frag(Varyings i) : SV_Target
        {
            float height = i.surface.w;
            float front = lerp(_HeightMin - 0.1, _HeightMax + 0.6, _Reveal);
            clip(front - height);

            half3 n = normalize(i.normalWS);
            half3 v = normalize(i.viewWS);
            half rim = pow(1 - saturate(dot(n, v)), _RimPower);
            half scan = 1 - _ScanStrength * (0.5 + 0.5 * sin((height * _ScanDensity - _Time.y * _ScanSpeed * _ScanDensity) * TWO_PI));

            half light = ((_Ambient + _Top * saturate(n.y)) * i.surface.z + rim * _Rim) * scan;
            light += i.surface.x * _Lines + i.surface.y * 1.5;

            // Barrido de abajo hacia arriba, y el borde de la materialización.
            float sweep = lerp(_HeightMin - 1.5, _HeightMax + 1.5, frac(_Time.y / _SweepPeriod));
            float behind = sweep - height;
            light += _Sweep * (behind > 0 ? exp(-behind * 3.5) : exp(behind * 30));
            light += (_Reveal < 1 ? 1.6 : 0) * exp((height - front) * 9);

            light *= 1 - _Flicker * (0.5 + 0.5 * sin(_Time.y * 31) * sin(_Time.y * 7.3));

            half3 tint = lerp(_Color.rgb, i.color * 1.8, _ColorMix * (1 - i.surface.x));
            tint = lerp(tint, _FlashColor.rgb, _Flash);
            half3 c = tint * (light + _Flash * 0.12) * _Dim;
            half alpha = saturate(max(_Opacity * lerp(0.75, 1, scan), max(c.r, max(c.g, c.b))));
            return half4(min(c, alpha), alpha);
        }
        ENDHLSL

        Pass
        {
            Name "Holograma2D"
            Tags { "LightMode" = "Universal2D" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            ENDHLSL
        }

        Pass
        {
            Name "HologramaForward"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            ENDHLSL
        }
    }
}
