// The engine's pass for the sun and the light from all around, with soft shadow edges. Everything else
// works out the same as in the original.
Texture2D Albedo : register(t0);
Texture2D Normals : register(t1);
Texture2D Positions : register(t2);
Texture2D Reflection : register(t3);
Texture2D Specular : register(t4);
Texture2D Surroundings : register(t6);
Texture2D ShadowMap : register(t7);
SamplerState Wrap : register(s0);
SamplerComparisonState Compare : register(s2);
cbuffer Scene : register(b1) { float4 S[34]; };
cbuffer Shader : register(b4) { float4 ToShadow[4]; };

// How much of the sun gets to a point. The engine asks the map once, which leaves edges in steps.
// This asks 9 times for a weighted 5x5 patch, so there's no grain and nothing that moves.
float Sun(float3 at, float3 n)
{
	float w, h; ShadowMap.GetDimensions(w, h);
	// A step off the surface, or the wider patch would find the surface itself.
	float texel = 2 / (w * length(float3(ToShadow[0].x, ToShadow[1].x, ToShadow[2].x)));
	at += n * texel * 0.7;
	float4 p = at.x * ToShadow[0] + at.y * ToShadow[1] + at.z * ToShadow[2] + ToShadow[3];
	p.xyz /= p.w;
	float2 uv = p.xy * float2(0.5, -0.5) + 0.5;
	if (any(uv != saturate(uv))) return 1;
	float2 t = uv * w, base = floor(t + 0.5), f = t + 0.5 - base; base = (base - 0.5) / w;
	float3 gx = float3(4 - 3 * f.x, 7, 1 + 3 * f.x), gy = float3(4 - 3 * f.y, 7, 1 + 3 * f.y);
	float3 ox = float3((3 - 2 * f.x) / gx.x - 2, (3 + f.x) / 7, f.x / gx.z + 2), oy = float3((3 - 2 * f.y) / gy.x - 2, (3 + f.y) / 7, f.y / gy.z + 2);
	float sum = 0;
	[unroll] for (int j = 0; j < 3; j++) [unroll] for (int i = 0; i < 3; i++)
		sum += gx[i] * gy[j] * ShadowMap.SampleCmpLevelZero(Compare, base + float2(ox[i], oy[j]) / w, p.z);
	return sum / 144;
}

float4 Light(float4 pos : SV_Position) : SV_Target
{
	int3 at = int3(pos.xy, 0);
	float4 albedo = Albedo.Load(at), n = Normals.Load(at), p = Positions.Load(at), mirror = Reflection.Load(at), spec = Specular.Load(at);
	float3 look = p.xyz * rsqrt(dot(p.xyz, p.xyz));
	float shade = 1 - Sun(p.xyz + S[12].xyz, n.xyz);
	float3 around = S[15].xyz + S[16].xyz * n.x + S[17].xyz * n.y + S[18].xyz * n.z + S[19].xyz * n.x * n.y + S[20].xyz * n.y * n.z + S[21].xyz * n.x * n.z + S[22].xyz * (n.z * n.z - 0.333333) + S[23].xyz * (n.x * n.x - n.y * n.y);
	around = max(around, 0);
	bool squared = S[13].z != 0;
	if (squared) around *= around;
	float2 r = look.xy - n.xy * 2 * dot(look, n.xyz);
	float3 seen = Surroundings.Sample(Wrap, r * float2(0.5, -0.5) + 0.5).xyz;
	if (squared) seen *= seen;
	float3 ambient = spec.w * S[31].xyz;
	float3 c = albedo.xyz * ambient * around + mirror.xyz * ambient * seen + albedo.xyz * mirror.w;
	int count = asint(S[30].x);
	for (int i = 0; i < count; i++)
	{
		float4 a = S[24 + 2 * i], b = S[25 + 2 * i];
		float3 half_ = normalize(look + a.xyz);
		float gloss = pow(saturate(-dot(n.xyz, half_)), a.w);
		float lit = saturate(-dot(n.xyz, a.xyz)) * (1 - b.w * shade);
		c += spec.w * lit * b.xyz * (spec.xyz * gloss + albedo.xyz);
	}
	return float4(c, 1);
}
