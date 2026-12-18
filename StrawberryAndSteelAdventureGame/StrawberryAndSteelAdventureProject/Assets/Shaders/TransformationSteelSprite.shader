Shader "StrawberryAndSteel/Transformation Steel Sprite"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Renderer Tint", Color) = (1,1,1,1)
        _TransformationAmount ("Transformation Amount", Range(0,1)) = 0
        _SteelShadow ("Steel Shadow", Color) = (0.12,0.17,0.23,1)
        _SteelGray ("Steel Gray", Color) = (0.42,0.52,0.62,1)
        _MetallicWhite ("Metallic White", Color) = (0.86,0.92,0.98,1)
        _IceBlue ("Ice Blue", Color) = (0.28,0.68,0.92,1)
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
            "IgnoreProjector" = "True"
            "CanUseSpriteAtlas" = "True"
        }

        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_ST;
            fixed4 _Color;
            fixed4 _SteelShadow;
            fixed4 _SteelGray;
            fixed4 _MetallicWhite;
            fixed4 _IceBlue;
            float _TransformationAmount;

            struct Attributes
            {
                float4 position : POSITION;
                fixed4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                fixed4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionCS = UnityObjectToClipPos(input.position);
                output.uv = TRANSFORM_TEX(input.uv, _MainTex);
                output.color = input.color * _Color;
                return output;
            }

            fixed4 frag(Varyings input) : SV_Target
            {
                fixed4 source = tex2D(_MainTex, input.uv) * input.color;
                float luminance = dot(source.rgb, float3(0.299, 0.587, 0.114));

                float shadowToSteel = smoothstep(0.02, 0.62, luminance);
                float steelToWhite = smoothstep(0.42, 0.96, luminance);
                float3 steel = lerp(
                    _SteelShadow.rgb,
                    _SteelGray.rgb,
                    shadowToSteel
                );
                steel = lerp(steel, _MetallicWhite.rgb, steelToWhite * 0.82);
                steel += _IceBlue.rgb * smoothstep(0.66, 1.0, luminance) * 0.1;

                source.rgb = lerp(
                    source.rgb,
                    saturate(steel),
                    saturate(_TransformationAmount)
                );
                return source;
            }
            ENDHLSL
        }
    }
    Fallback "Sprites/Default"
}
