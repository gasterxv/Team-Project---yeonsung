// [12-10] 분열한 작은 보스 색 바꾸기 (보스 그림 기본 재질 Sprite-Unlit-Default와 같고, 색만 돌림)
// 보스 그림이 빨간색이라 색을 곱하는 방식(SpriteRenderer.color)으로는 보라색이 안 나와서, 색상(Hue)을 돌리고 채도를 바꿈.
//   _Hue: 도 단위. 빨강 → 음수로 돌리면 자주·보라 쪽 / _Sat: 1 = 그대로, 1보다 크면 더 진하게
// 맞았을 때 깜빡임(SpriteRenderer.color)은 색을 돌린 뒤에 곱해서 그대로 보임. BossSplitPhase가 Resources에서 불러 씀.
Shader "NewMap/BossHue"
{
    Properties
    {
        _MainTex ("Sprite Texture", 2D) = "white" {}
        _Hue ("Hue (deg)", Float) = 0
        _Sat ("Saturation", Float) = 1
        [HideInInspector] _Color ("Tint", Color) = (1,1,1,1)
    }

    SubShader
    {
        Tags {"Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Cull Off
        ZWrite Off

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"

        struct Attributes
        {
            float3 positionOS : POSITION;
            float4 color      : COLOR;
            float2 uv         : TEXCOORD0;
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };

        struct Varyings
        {
            float4 positionCS : SV_POSITION;
            half4  color      : COLOR;
            float2 uv         : TEXCOORD0;
            UNITY_VERTEX_OUTPUT_STEREO
        };

        TEXTURE2D(_MainTex);
        SAMPLER(sampler_MainTex);

        CBUFFER_START(UnityPerMaterial)
            half4 _Color;
            float _Hue;
            float _Sat;
        CBUFFER_END

        Varyings Vert(Attributes v)
        {
            Varyings o = (Varyings)0;
            UNITY_SETUP_INSTANCE_ID(v);
            UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
            SetUpSpriteInstanceProperties();
            v.positionOS = UnityFlipSprite(v.positionOS, unity_SpriteProps.xy);
            o.positionCS = TransformObjectToHClip(v.positionOS);
            o.uv = v.uv;
            o.color = v.color * _Color * unity_SpriteColor;
            return o;
        }

        half4 Frag(Varyings i) : SV_Target
        {
            half4 tex = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);
            float3 c = tex.rgb;
            // 회색 축을 중심으로 색 돌리기 (밝기·명암은 그대로)
            float a = radians(_Hue);
            float3 k = float3(0.57735, 0.57735, 0.57735);
            float ca = cos(a);
            c = c * ca + cross(k, c) * sin(a) + k * dot(k, c) * (1.0 - ca);
            float lum = dot(c, float3(0.299, 0.587, 0.114));
            c = saturate(lerp(lum.xxx, c, _Sat));
            return half4(c, tex.a) * i.color;
        }
        ENDHLSL

        Pass
        {
            Tags { "LightMode" = "Universal2D" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            ENDHLSL
        }

        Pass
        {
            Tags { "LightMode" = "UniversalForward" "Queue"="Transparent" "RenderType"="Transparent"}
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            ENDHLSL
        }
    }
}
