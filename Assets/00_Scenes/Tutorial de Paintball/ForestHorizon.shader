Shader "Skyfall/Forest Horizon"
{
    Properties
    {
        _MainTex ("Forest Panorama", 2D) = "white" {}
        _Exposure ("Exposure", Range(0, 8)) = 1
        _VerticalOffset ("Horizon Height", Range(-0.35, 0.35)) = -0.2
        _Sharpness ("Forest Detail", Range(0, 1)) = 0.55
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata { float4 vertex : POSITION; };
            struct v2f { float4 position : SV_POSITION; float3 direction : TEXCOORD0; };
            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            float _Exposure;
            float _VerticalOffset;
            float _Sharpness;

            v2f vert(appdata input)
            {
                v2f output;
                output.position = UnityObjectToClipPos(input.vertex);
                output.direction = mul((float3x3)unity_ObjectToWorld, input.vertex.xyz);
                return output;
            }

            fixed4 frag(v2f input) : SV_Target
            {
                float3 direction = normalize(input.direction);
                float2 uv;
                uv.x = atan2(direction.x, direction.z) * 0.159154943 + 0.5;
                uv.y = saturate(asin(clamp(direction.y, -1.0, 1.0)) * 0.318309886 +
                    0.5 + _VerticalOffset);
                float4 color = tex2D(_MainTex, uv);
                float2 stepUV = _MainTex_TexelSize.xy;
                float4 neighborhood = (
                    tex2D(_MainTex, uv + float2(stepUV.x, 0)) +
                    tex2D(_MainTex, uv - float2(stepUV.x, 0)) +
                    tex2D(_MainTex, uv + float2(0, stepUV.y)) +
                    tex2D(_MainTex, uv - float2(0, stepUV.y))) * 0.25;
                color.rgb = saturate(color.rgb + (color.rgb - neighborhood.rgb) * _Sharpness);
                return color * _Exposure;
            }
            ENDCG
        }
    }
    Fallback Off
}
