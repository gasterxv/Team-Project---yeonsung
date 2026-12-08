// 새 맵 땅 그림의 '땅 속' 전용 (12-06): 두꺼운 땅 속이 검은 단색이라 구멍처럼 보이던 것 → 땅 무늬로 채움
// 무늬는 세상 좌표로 깔아서 블록이 여러 개 붙어 있어도 이음새 없이 이어짐 (블록 크기·위치와 상관없음)
Shader "NewMap/GroundInsidePattern"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Pattern ("Pattern", 2D) = "white" {}
        _TileSize ("Tile Size (칸)", Float) = 4
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "PreviewType"="Plane" "CanUseSpriteAtlas"="True" }
        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_Pattern);
            SAMPLER(sampler_Pattern);
            float _TileSize;

            struct Attributes { float4 positionOS : POSITION; float4 color : COLOR; };
            struct Varyings { float4 positionCS : SV_POSITION; float4 color : COLOR; float2 world : TEXCOORD0; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                float3 w = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(w);
                o.color = v.color;
                o.world = w.xy;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                half4 c = SAMPLE_TEXTURE2D(_Pattern, sampler_Pattern, i.world / _TileSize) * i.color;
                return half4(c.rgb, i.color.a);
            }
            ENDHLSL
        }
    }
}
