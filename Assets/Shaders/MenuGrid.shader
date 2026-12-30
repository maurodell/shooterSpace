Shader "NavesShooter/MenuGrid"
{
    // Grilla holográfica del HUB de misión (js/hub-mission.js): líneas, cruces, manchas de luz, onda de aparición
    // y nodos que titilan. Se calcula en unidades del Canvas desde el centro; los alfas salen convertidos a lineal.
    Properties
    {
        [PerRendererData] _MainTex ("Texture", 2D) = "white" {}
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

            float4 _Size;   // ancho y alto del rect, en unidades
            float _Wave;    // radio de la onda de aparición
            float _Settled; // 1 cuando la onda terminó
            float _Clock;

            static const float CELL = 50.0;

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.color = v.color;
                o.uv = v.uv;
                return o;
            }

            float hash(float n) { return frac(sin(n * 12.9898) * 43758.5453); }

            // Cobertura de una franja de semiancho h a distancia d, con borde suave de un pixel.
            float band(float d, float h, float pixel) { return saturate((h - d) / pixel + 0.5); }

            float over(float under, float above) { return above + under * (1.0 - above); }

            fixed4 frag(v2f i) : SV_Target
            {
                float2 p = (i.uv - 0.5) * _Size.xy;
                float pixel = max(fwidth(p.x), 0.001);
                float boost = 1.0;
                float len = length(p);
                if (_Settled < 0.5 && len > _Wave - 130.0) boost = 2.4;
                float visible = _Settled > 0.5 ? 1.0 : saturate((_Wave - len) / pixel);

                float2 index = round(p / CELL);
                float2 d = abs(p - index * CELL);
                float2 major = step(abs(fmod(index, 3.0)), 0.5);

                float glow = 0.0;
                float2 half_cells = ceil(_Size.xy * 0.5 / CELL);
                for (int n = 0; n < 9; n++)
                {
                    float2 center = round((float2(hash(n + 1.0), hash(n + 21.0)) * 2.0 - 1.0) * half_cells) * CELL;
                    float radius = 110.0 + hash(n + 41.0) * 90.0;
                    glow = over(glow, 0.13 * saturate(1.0 - distance(p, center) / radius));
                }

                float lines = band(d.x, major.x > 0.5 ? 1.0 : 0.75, pixel) * (major.x > 0.5 ? 0.36 : 0.11);
                lines = over(lines, band(d.y, major.y > 0.5 ? 1.0 : 0.75, pixel) * (major.y > 0.5 ? 0.36 : 0.11));
                float alpha = over(glow, saturate(lines * boost));

                // Cruces en cada intersección; rombo en las principales.
                float both = major.x * major.y;
                float arm = both > 0.5 ? 9.0 : 7.0;
                float cross = max(band(d.y, 1.0, pixel) * band(d.x, arm, pixel), band(d.x, 1.0, pixel) * band(d.y, arm, pixel));
                if (both > 0.5) cross = max(cross, band(d.x + d.y, 5.0, pixel));
                float strength = both > 0.5 ? 0.8 : (major.x + major.y > 0.5 ? 0.55 : 0.32);
                alpha = over(alpha, cross * saturate(strength * boost));

                float3 color = lerp(float3(0.502, 0.643, 0.769), float3(0.769, 0.847, 0.925), cross); // retícula, malla

                if (_Settled > 0.5 && both > 0.5)
                {
                    float seed = index.x * 7.0 + index.y;
                    float twinkle = pow(max(0.0, sin(_Clock * 0.7 + seed * 2.4)), 12.0);
                    float r = length(d);
                    float dot = max(band(r, 3.5, pixel), band(r, 11.0, pixel) * 0.25) * twinkle;
                    alpha = over(alpha, dot);
                    color = lerp(color, float3(0.91, 0.949, 0.98), saturate(dot * 4.0)); // blanco
                }

                fixed4 result = fixed4(GammaToLinearSpace(color), pow(saturate(alpha), 2.2) * visible);
                return result * i.color;
            }
            ENDCG
        }
    }
}
