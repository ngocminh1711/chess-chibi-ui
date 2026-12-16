Shader "ChibiRealms/Royal"
{
    Properties {
        _Color ("Tint", Color) = (1,1,1,1)
        _MainTex ("Color", 2D) = "white" {}
        _DetailNormal ("Normal", 2D) = "bump" {}
        _Metal ("Metal", 2D) = "black" {}
        _Rough ("Roughness", 2D) = "gray" {}
    }
    SubShader {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Standard
        #pragma target 3.0
        sampler2D _MainTex, _DetailNormal, _Metal, _Rough;
        fixed4 _Color;
        struct Input { float2 uv_MainTex; };
        void surf(Input IN, inout SurfaceOutputStandard o) {
            float2 uv = IN.uv_MainTex;
            half3 baseColor = tex2D(_MainTex,uv).rgb * _Color.rgb;
            o.Albedo = baseColor * .86;
            o.Normal = normalize(lerp(half3(0,0,1),tex2D(_DetailNormal,uv).xyz * 2 - 1,.48));
            o.Metallic = .42 * tex2D(_Metal,uv).r;
            o.Smoothness = .16 + .42 * (1-tex2D(_Rough,uv).r);
            o.Emission = baseColor * .16;
            o.Alpha = 1;
        }
        ENDCG
    }
    FallBack "Standard"
}
