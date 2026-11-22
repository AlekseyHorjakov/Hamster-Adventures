// Мягкий край для воды: обычный alpha-blend (НЕ аддитивный) + затухание по UV у границ спрайта.
// Нужен потому, что спрайты LakeWater и WaterDeep полностью непрозрачные прямоугольники:
// без маски они рисуются «рамкой» с жёсткими краями и ломают землю на полоски.
// Работает со SpriteRenderer в режиме Simple; в Tiled режиме UV тайлятся и затухание края не имеет смысла.
Shader "Hamster/VFX/WaterSoftEdge"
{
    Properties
    {
        [MainTexture] _MainTex ("Texture", 2D) = "white" {}
        [MainColor] _Color ("Tint", Color) = (1, 1, 1, 1)
        _Alpha ("Alpha", Range(0, 1)) = 0.85
        _FadeX ("Затухание по краям X (доля UV)", Range(0, 0.5)) = 0.12
        _FadeY ("Затухание по краям Y (доля UV)", Range(0, 0.5)) = 0.25
        _NoiseStrength ("Пульсация альфы", Range(0, 0.3)) = 0.04
        _NoiseSpeed ("Скорость пульсации", Range(0, 4)) = 0.7
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
            "PreviewType" = "Plane"
        }

        Blend SrcAlpha OneMinusSrcAlpha
        Cull Off
        ZWrite Off

        Pass
        {
            Name "ForwardUnlit"

            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                half4 _Color;
                half _Alpha;
                half _FadeX;
                half _FadeY;
                half _NoiseStrength;
                half _NoiseSpeed;
            CBUFFER_END

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = TRANSFORM_TEX(input.uv, _MainTex);
                output.color = input.color;
                return output;
            }

            // 1 в центре, 0 у границ: так прямоугольник перестаёт читаться прямоугольником.
            half EdgeMask(float2 uv, half fadeX, half fadeY)
            {
                half maskX = 1.0;
                if (fadeX > 0.0001)
                    maskX = saturate(min(uv.x, 1.0 - uv.x) / fadeX);

                half maskY = 1.0;
                if (fadeY > 0.0001)
                    maskY = saturate(min(uv.y, 1.0 - uv.y) / fadeY);

                return smoothstep(0.0, 1.0, saturate(maskX)) * smoothstep(0.0, 1.0, saturate(maskY));
            }

            half4 frag(Varyings input) : SV_Target
            {
                half4 tex = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
                half4 col = tex * input.color * _Color;

                half mask = EdgeMask(input.uv, _FadeX, _FadeY);

                // Медленная пульсация: вода «дышит», даже если спрайт статичный.
                half pulse = 1.0 - _NoiseStrength * (0.5 + 0.5 * sin(_Time.y * _NoiseSpeed));

                col.a *= mask * _Alpha * pulse;
                return col;
            }
            ENDHLSL
        }
    }

    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
