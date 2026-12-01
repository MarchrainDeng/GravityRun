Shader "UI/RestartIris"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _Color ("Overlay Color", Color) = (0.16, 0.08, 0.23, 1)
        _Center ("Center", Vector) = (0.5, 0.5, 0, 0)
        _Radius ("Radius", Float) = 2
        _Aspect ("Aspect Ratio", Float) = 1.777778
        _Feather ("Edge Softness", Float) = 0.003
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Overlay"
            "RenderType" = "Transparent"
            "IgnoreProjector" = "True"
            "CanUseSpriteAtlas" = "False"
        }

        Cull Off
        Lighting Off
        ZWrite Off
        ZTest Always
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM

            #pragma vertex Vert
            #pragma fragment Frag

            #include "UnityCG.cginc"

            struct Attributes
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            fixed4 _Color;
            float4 _Center;
            float _Radius;
            float _Aspect;
            float _Feather;

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.position = UnityObjectToClipPos(input.vertex);
                output.uv = input.uv;
                return output;
            }

            fixed4 Frag(Varyings input) : SV_Target
            {
                float2 offset = input.uv - _Center.xy;

                // Keep the opening circular on different screen sizes.
                offset.x *= _Aspect;

                float distanceFromCenter = length(offset);
                float softness = max(_Feather, 0.0001);

                float opacity = smoothstep(
                    _Radius - softness,
                    _Radius + softness,
                    distanceFromCenter
                );

                return fixed4(
                    _Color.rgb,
                    _Color.a * opacity
                );
            }

            ENDCG
        }
    }
}