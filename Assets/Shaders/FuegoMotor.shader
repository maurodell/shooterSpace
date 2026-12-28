// Estela de los propulsores (EngineFlames): aditivo y HDR, así dispara el bloom. Un quad por tobera, con tres rayos
// eléctricos finos (violeta, celeste y rojo) y arandelas de luz, una violeta y una celeste, que salen de la boca y se achican y apagan al alejarse.
// UV0 = (-1..1 a lo ancho, 0..1 de la tobera a la punta), UV1 = (largo, semilla, medio ancho de la tobera).
// `_Level` estira la estela.
Shader "NavesShooter/FuegoMotor"
{
    Properties
    {
        [Header(Rayos)]
        [HDR] _BoltColorA ("Rayo violeta", Color) = (1.5, 0.35, 2.8, 1)
        [HDR] _BoltColorB ("Rayo rojo", Color) = (2.8, 0.18, 0.3, 1)
        [HDR] _BoltColorC ("Rayo celeste", Color) = (0.2, 1.3, 2.8, 1)
        _BoltWidth ("Grosor (unidades)", Range(0.002, 0.05)) = 0.009
        _BoltReach ("Largo (fracción de la estela)", Range(0.1, 1)) = 0.6
        _BoltSway ("Desvío (en medios anchos)", Range(0, 1.4)) = 0.6
        _BoltDensity ("Quiebres por unidad", Float) = 13
        _BoltRate ("Cambios de forma por segundo", Float) = 18

        [Header(Arandelas)]
        [HDR] _RingColorA ("Violeta al salir", Color) = (1.7, 0.45, 2.8, 1)
        [HDR] _RingColorB ("Violeta al apagarse", Color) = (2.6, 0.15, 0.35, 1)
        [HDR] _RingColorC ("Celeste", Color) = (0.2, 1.3, 2.8, 1)
        _RingWidth ("Grosor (unidades)", Range(0.002, 0.05)) = 0.022
        _RingFlatten ("Achatado", Range(0.15, 1)) = 0.42
        _RingSize ("Radio al salir (en medios anchos)", Range(0.5, 1.5)) = 1.25
        _RingEndSize ("Radio al apagarse (en medios anchos)", Range(0, 1)) = 0.25
        _RingRate ("Recorridos por segundo", Float) = 1.8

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

            #define RINGS 3
            // Medio ancho del quad en medios anchos de tobera: igual a EngineFlames.QuadWidth.
            #define QUAD_WIDTH 2

            CBUFFER_START(UnityPerMaterial)
                half4 _BoltColorA, _BoltColorB, _BoltColorC, _RingColorA, _RingColorB, _RingColorC;
                float _BoltWidth, _BoltReach, _BoltSway, _BoltDensity, _BoltRate;
                float _RingWidth, _RingFlatten, _RingSize, _RingEndSize, _RingRate;
                float _Level;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                float3 data : TEXCOORD1;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 p : TEXCOORD0; // unidades desde la boca (y hacia la punta)
                nointerpolation float3 data : TEXCOORD1; // largo actual, semilla, medio ancho
            };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                float reach = v.data.x * _Level;
                float halfWidth = v.data.z;
                // Margen detrás de la boca para la mitad trasera de la arandela recién salida.
                float margin = halfWidth * _RingSize * _RingFlatten + _RingWidth * 2;
                float y = lerp(-margin, reach + margin, v.uv.y);
                float3 p = v.positionOS.xyz;
                p.y -= y;
                o.positionCS = TransformObjectToHClip(p);
                o.p = float2(v.uv.x * halfWidth * QUAD_WIDTH, y);
                o.data = float3(reach, v.data.y, halfWidth);
                return o;
            }

            float Hash(float2 p)
            {
                float3 q = frac(p.xyx * 0.1031);
                q += dot(q, q.yzx + 33.33);
                return frac((q.x + q.y) * q.z);
            }

            // Línea quebrada que cambia de forma `_BoltRate` veces por segundo; nace en el centro de la boca.
            half Bolt(float2 p, float reach, float halfWidth, float seed)
            {
                float v = saturate(p.y / (reach * _BoltReach));
                float cell = p.y * _BoltDensity;
                float k = floor(cell);
                float shape = fmod(floor(_Time.y * _BoltRate + seed * 3.7), 512) + seed * 31;
                float bend = lerp(Hash(float2(k + 7, shape)), Hash(float2(k + 8, shape)), cell - k) * 2 - 1;
                float x = p.x - bend * halfWidth * _BoltSway * saturate(v * 5);
                float glow = saturate(1 - abs(x) / (_BoltWidth * lerp(1.6, 0.8, v)));
                // Cada forma llega hasta un largo distinto y con distinto brillo.
                float end = lerp(0.55, 1, Hash(float2(shape, 3)));
                float power = lerp(0.6, 1.2, Hash(float2(shape, 5)));
                return glow * power * step(0, p.y) * smoothstep(end, end - 0.25, v);
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float reach = max(i.data.x, 0.001);
                float seed = i.data.y;
                float halfWidth = i.data.z;

                half3 c = _BoltColorA.rgb * Bolt(i.p, reach, halfWidth, seed + 1)
                        + _BoltColorB.rgb * Bolt(i.p, reach, halfWidth, seed + 2)
                        + _BoltColorC.rgb * Bolt(i.p, reach, halfWidth, seed + 3);

                float travel = _Time.y * _RingRate + seed;
                for (int r = 0; r < RINGS; r++)
                {
                    float turn = travel + r / (float)RINGS;
                    float age = frac(turn);
                    // Número de salida de la arandela: las pares son violetas y las impares celestes.
                    float odd = fmod(floor(turn) * RINGS + r, 2);
                    float radius = halfWidth * lerp(_RingSize, _RingEndSize, age);
                    float2 d = float2(i.p.x, (i.p.y - age * reach) / _RingFlatten);
                    float ring = saturate(1 - abs(length(d) - radius) / (_RingWidth * lerp(1, 0.6, age)));
                    float fade = saturate(age * 12) * (1 - age * age);
                    half3 color = lerp(lerp(_RingColorA.rgb, _RingColorB.rgb, age), _RingColorC.rgb, odd);
                    c += color * (ring * fade);
                }

                return half4(c * saturate(_Level * 2), 1);
            }
            ENDHLSL
        }
    }
}
