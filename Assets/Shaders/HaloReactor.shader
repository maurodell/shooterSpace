// Luz aditiva del reactor (halo y chispas) dentro del URP 2D Renderer. Color de vértice (sRGB) x alfa x intensidad.
// No escribe profundidad pero sí la prueba: las columnas de adelante lo tapan. `_DepthPush` igual que el del reactor.
Shader "NavesShooter/HaloReactor"
{
    Properties
    {
        _Intensity ("Intensidad", Range(0, 4)) = 2
        _DepthPush ("Profundidad extra (partida)", Float) = 8
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent" }
        Cull Off
        ZWrite Off
        ZTest LEqual
        Blend One One

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half _Intensity;
            float _DepthPush;
        CBUFFER_END

        struct Attributes
        {
            float4 positionOS : POSITION;
            half4 color : COLOR;
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };

        struct Varyings
        {
            float4 positionCS : SV_POSITION;
            half3 color : COLOR;
        };

        Varyings Vert(Attributes v)
        {
            UNITY_SETUP_INSTANCE_ID(v);
            Varyings o;
            float3 p = TransformObjectToWorld(v.positionOS.xyz);
            o.positionCS = TransformWorldToHClip(p);
            float4 pushed = TransformWorldToHClip(p + float3(0, 0, _DepthPush));
            o.positionCS.z = pushed.z / pushed.w * o.positionCS.w;
            half3 c = v.color.rgb; // sRGB a lineal, aproximación polinómica (igual que NaveLit)
            o.color = c * (c * (c * 0.305306011 + 0.682171111) + 0.012522878) * v.color.a;
            return o;
        }

        half4 Frag(Varyings i) : SV_Target
        {
            return half4(i.color * _Intensity, 1);
        }
        ENDHLSL

        Pass
        {
            Name "Halo2D"
            Tags { "LightMode" = "Universal2D" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            ENDHLSL
        }

        Pass
        {
            Name "HaloForward"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            ENDHLSL
        }
    }
}
