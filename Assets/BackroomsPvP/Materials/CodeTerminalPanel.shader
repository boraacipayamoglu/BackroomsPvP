Shader "BackroomsPvP/CodeTerminalPanel"
{
    SubShader
    {
        Tags { "Queue" = "Overlay" "RenderType" = "Transparent" }
        Pass
        {
            Cull Off
            ZWrite Off
            ZTest Always
            Blend SrcAlpha OneMinusSrcAlpha

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct PanelVertex { float4 position : SV_POSITION; float2 uv : TEXCOORD0; };

            PanelVertex vert(appdata_img input)
            {
                PanelVertex output;
                output.position = UnityObjectToClipPos(input.vertex);
                output.uv = input.texcoord;
                return output;
            }

            half4 frag(PanelVertex input) : SV_Target
            {
                float2 uv = input.uv;
                float2 edge = min(uv, 1.0 - uv);
                float bevel = edge.x + edge.y;
                float outer = min(edge.x, edge.y);
                float2 cell = frac(uv * float2(24.0, 27.0));
                float2 gridWidth = fwidth(uv * float2(24.0, 27.0));
                float grid = 1.0 - min(smoothstep(0.0, gridWidth.x, cell.x), smoothstep(0.0, gridWidth.y, cell.y));
                float sweep = 1.0 - smoothstep(0.0, 0.13, abs(uv.y - frac(_Time.y * 0.11)));
                half3 color = lerp(half3(0.052, 0.076, 0.085), half3(0.106, 0.148, 0.157), uv.y);
                color += half3(0.022, 0.034, 0.035) * (grid + sweep * 0.38);
                float border = 1.0 - smoothstep(0.004, 0.008, min(outer, bevel - 0.016));
                color = lerp(color, half3(0.28, 0.40, 0.42), border * 0.8);
                float rail = step(0.013, edge.y) * (1.0 - step(0.024, edge.y)) *
                    step(0.06, edge.x) * (1.0 - step(0.30, edge.x));
                float stripe = step(0.47, frac((uv.x - uv.y) * 53.0));
                color = lerp(color, half3(0.96, 0.68, 0.19), rail * stripe * 0.77);
                return half4(color, smoothstep(0.015, 0.018, bevel));
            }
            ENDCG
        }
    }
}
