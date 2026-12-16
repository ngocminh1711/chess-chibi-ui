Shader "ChibiRealms/Contact"
{
    SubShader
    {
        Tags { "Queue"="Transparent-20" "RenderType"="Transparent" }
        Pass
        {
            ZWrite Off
            Cull Off
            Blend SrcAlpha OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct Output { float4 pos : SV_POSITION; half2 uv : TEXCOORD0; half fade : TEXCOORD1; };
            Output vert(appdata_base v)
            {
                Output o;
                float3 p = mul(unity_ObjectToWorld, v.vertex).xyz;
                // Match board is horizontal at world Y=0. Keep the shadow on it during leaps.
                o.fade = saturate(1.04 - unity_ObjectToWorld._m13);
                p.y = .029;
                o.pos = UnityWorldToClipPos(p);
                o.uv = v.texcoord.xy * 2 - 1;
                return o;
            }
            fixed4 frag(Output i) : SV_Target
            {
                half edge = saturate(1 - dot(i.uv, i.uv));
                return fixed4(.08, .025, .018, .64 * edge * edge * i.fade);
            }
            ENDCG
        }
    }
}
