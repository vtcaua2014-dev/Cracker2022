Shader "Subway/Train Mobile Lit"
{
	Properties
	{
		_Color ("Tint", Color) = (1,1,1,1)
		_MainTex ("Train Atlas", 2D) = "white" {}
		_SpecColor ("Highlights", Color) = (0.12,0.12,0.12,1)
		_Glossiness ("Surface Smoothness", Range(0,1)) = 0.16
	}
	SubShader
	{
		Tags { "RenderType"="Opaque" "Queue"="Geometry" }
		LOD 150

		CGPROGRAM
		#pragma surface surf BlinnPhong addshadow
		#pragma target 2.0

		sampler2D _MainTex;
		fixed4 _Color;
		fixed _Glossiness;

		struct Input
		{
			float2 uv_MainTex;
		};

		void surf(Input IN, inout SurfaceOutput o)
		{
			fixed4 texel = tex2D(_MainTex, IN.uv_MainTex) * _Color;
			o.Albedo = texel.rgb;
			o.Alpha = texel.a;
			o.Specular = _Glossiness;
			o.Gloss = _Glossiness;
		}
		ENDCG
	}
	FallBack "Mobile/Diffuse"
}
