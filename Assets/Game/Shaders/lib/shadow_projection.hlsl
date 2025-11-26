void projectUV_float(float4x4 camMat, float4x4 camProj, float3 worldPos, out float2 Out) {
    // float4 projCoord = mul(camProj * camMat, float4(worldPos, 1.0));
    float4 projCoord = mul(float4(worldPos, 1.0), camProj * camMat);
    float2 uv = (projCoord.xy / projCoord.w) * 0.5 + 0.5;

    Out = uv;
}