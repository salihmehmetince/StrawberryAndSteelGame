Shader "StrawberryAndSteel/Transformation 3D Metal"
{
    Properties
    {
        _Color ("Tint", Color) = (1,1,1,1)
        _EmissionColor ("Ice Emission", Color) = (0.14,0.34,0.58,1)
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            // Renderer2D only draws Universal2D or SRPDefaultUnlit passes.
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite On
            Cull Off

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            fixed4 _Color;
            fixed4 _EmissionColor;

            struct Attributes
            {
                float4 position : POSITION;
                float3 normal : NORMAL;
                fixed4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 worldPosition : TEXCOORD0;
                float3 worldNormal : TEXCOORD1;
                fixed4 color : COLOR;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionCS = UnityObjectToClipPos(input.position);
                output.worldPosition = mul(unity_ObjectToWorld, input.position).xyz;
                output.worldNormal = UnityObjectToWorldNormal(input.normal);
                output.color = input.color * _Color;
                return output;
            }

            fixed4 frag(Varyings input) : SV_Target
            {
                float3 normal = normalize(input.worldNormal);
                float3 lightDirection = normalize(float3(-0.4, 0.65, -0.75));
                float3 viewDirection = normalize(
                    _WorldSpaceCameraPos.xyz - input.worldPosition
                );
                float3 halfDirection = normalize(lightDirection + viewDirection);

                float diffuse = 0.3 + 0.7 * abs(dot(normal, lightDirection));
                float specular = pow(
                    saturate(abs(dot(normal, halfDirection))),
                    42.0
                );
                float rim = pow(
                    1.0 - saturate(abs(dot(normal, viewDirection))),
                    3.0
                );

                float3 metallic = input.color.rgb * diffuse;
                metallic += specular * float3(0.78, 0.9, 1.0) * 0.8;
                metallic += rim * float3(0.2, 0.58, 0.9) * 0.25;
                metallic += _EmissionColor.rgb;

                return fixed4(saturate(metallic), input.color.a);
            }
            ENDCG
        }
    }
    Fallback "Unlit/Color"
}
