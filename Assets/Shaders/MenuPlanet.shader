Shader "NavesShooter/MenuPlanet"
{
    // Planeta de partículas del menú: esfera calculada por píxel con una textura de puntos (R = punto, G = punto
    // grande, B = conexión) en proyección longitud/latitud, que gira. Compone en sRGB, como la maqueta, y convierte
    // al final.
    Properties
    {
        [PerRendererData] _MainTex ("Puntos", 2D) = "black" {}
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata { float4 vertex : POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; };

            sampler2D _MainTex;
            float _Radius, _Margin, _Yaw, _Tilt, _Dim, _Locked, _Selected, _RingWidth, _Clock;
            float4 _Core, _Ring; // en sRGB

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.color = v.color;
                o.uv = v.uv;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float2 units = (i.uv - 0.5) * 2.0 * (_Radius + _Margin);
                float len = length(units);
                float pixel = max(fwidth(units.x), 0.001);
                float2 p = units / max(_Radius, 0.001);

                // Fondo: degradé desde arriba a la izquierda.
                float shade = saturate(length(p - float2(-0.3, 0.5)) / 1.3);
                float3 color = lerp(_Core.rgb, float3(0.031, 0.031, 0.039), shade);
                float disc = saturate((_Radius - len) / pixel + 0.5);

                // Se deshace la inclinación y después el giro para saber qué punto de la esfera se ve.
                float2 q = float2(p.x, -p.y);
                float ct = cos(_Tilt), st = sin(_Tilt);
                float2 flat = float2(q.x * ct + q.y * st, -q.x * st + q.y * ct);
                float z = sqrt(saturate(1.0 - dot(flat, flat)));
                float cy = cos(_Yaw), sy = sin(_Yaw);
                float x = flat.x * cy - z * sy;
                float depth = flat.x * sy + z * cy;
                float2 map = float2(atan2(depth, x) / 6.2831853 + 0.5, asin(clamp(flat.y, -1.0, 1.0)) / 3.14159265 + 0.5);
                float3 dots = tex2Dlod(_MainTex, float4(map, 0, 0)).rgb;

                float light = saturate(0.6 + p.y * 0.6 - p.x * 0.2);
                float link = dots.b * 0.5 * _Dim * smoothstep(0.05, 0.15, z);
                color = lerp(color, float3(0.502, 0.643, 0.769), link);
                float3 particle = lerp(float3(0.69, 0.8, 0.886), float3(0.91, 0.949, 0.98), dots.g);
                color = lerp(color, particle, saturate(max(dots.r, dots.g)) * (0.25 + 0.75 * light) * _Dim);

                if (_Selected > 0.5) // onda de energía
                {
                    float u = clamp(p.x, -1.0, 1.0);
                    float amp = (1.0 - u * u) * 0.13;
                    float wave = -amp * (sin(u * 11.0 + _Clock * 2.4) + 0.5 * sin(u * 23.0 - _Clock * 3.1));
                    float slope = amp * (11.0 * cos(u * 11.0 + _Clock * 2.4) + 11.5 * cos(u * 23.0 - _Clock * 3.1));
                    float away = abs(p.y - wave) * _Radius / sqrt(1.0 + slope * slope);
                    color = lerp(color, float3(0.91, 0.949, 0.98), saturate((1.0 - away) / pixel + 0.5) * 0.9);
                }

                float ring = saturate((_RingWidth * 0.5 - abs(len - _Radius)) / pixel + 0.5) * _Ring.a;
                color = lerp(color, _Ring.rgb, ring / max(ring + disc * (1.0 - ring), 0.001));
                float alpha = ring + disc * (1.0 - ring);

                return fixed4(GammaToLinearSpace(color), alpha) * i.color;
            }
            ENDCG
        }
    }
}
