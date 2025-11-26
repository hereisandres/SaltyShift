float rand(float2 co){
    return frac(sin(dot(co.xy ,float2(12.9898,78.233))) * 43758.5453123);
}

float basicDithering (in float2 st, float intensity) {
    return lerp(-intensity/ 255., intensity/255., rand(st));
}

void dithering_float(float2 st, float intensity, out float Out) {
    Out = basicDithering(st, intensity);
}