using UnityEngine;
using UnityEngine.UIElements;

public class WaveTransitionElement : VisualElement
{
    public float Progress { get; set; } // 0.0 to 1.0
    public float TimeValue { get; set; }
    public Color WaveColor { get; set; } = new Color(0.0f, 0.5f, 1.0f); // Ocean blue
    public float Frequency { get; set; } = 0.02f;
    public float AmplitudePercent { get; set; } = 0.05f;

    public WaveTransitionElement()
    {
        generateVisualContent += OnGenerateVisualContent;
        // Ensure we can see it
        style.flexGrow = 1;
        style.position = Position.Absolute;
        style.left = 0;
        style.right = 0;
        style.top = 0;
        style.bottom = 0;
        pickingMode = PickingMode.Ignore;
    }

    private void OnGenerateVisualContent(MeshGenerationContext ctx)
    {
        float width = contentRect.width;
        float height = contentRect.height;
        
        if (width < 1 || height < 1) return;

        int segments = 50; // Resolution of the wave
        float segmentWidth = width / segments;
        
        // Calculate Y position based on progress
        // Progress 0: Water is at bottom (y = height)
        // Progress 1: Water is at top (y = 0)
        // We add amplitude buffer so the wave peaks/troughs are fully off-screen at 0 and 1
        
        float amplitude = height * AmplitudePercent;
        
        // Interpolate base height
        // At 0, base is height + amplitude (fully below)
        // At 1, base is -amplitude (fully above)
        float baseHeight = Mathf.Lerp(height + amplitude, -amplitude, Progress);
        
        var mesh = ctx.Allocate(segments * 4, segments * 6);

        for (int i = 0; i < segments; i++)
        {
            float x1 = i * segmentWidth;
            float x2 = (i + 1) * segmentWidth;
            
            // Calculate wave height at x1 and x2
            // Note: In UI Toolkit, Y=0 is top, Y=height is bottom.
            // We want the wave to be the top edge of the filled area.
            // The filled area goes from the wave down to 'height'.
            
            float y1 = baseHeight + Mathf.Sin(x1 * Frequency + TimeValue) * amplitude;
            float y2 = baseHeight + Mathf.Sin(x2 * Frequency + TimeValue) * amplitude;
            
            // Vertices for the quad segment
            // Top-Left, Top-Right, Bottom-Right, Bottom-Left
            
            var v0 = new Vertex { position = new Vector3(x1, height, 0), tint = WaveColor }; // Bottom Left
            var v1 = new Vertex { position = new Vector3(x1, y1, 0), tint = WaveColor };     // Top Left (Wave)
            var v2 = new Vertex { position = new Vector3(x2, y2, 0), tint = WaveColor };     // Top Right (Wave)
            var v3 = new Vertex { position = new Vector3(x2, height, 0), tint = WaveColor }; // Bottom Right
            
            int idx = i * 4;
            mesh.SetNextVertex(v0);
            mesh.SetNextVertex(v1);
            mesh.SetNextVertex(v2);
            mesh.SetNextVertex(v3);
            
            // Triangle 1: 0-1-2
            mesh.SetNextIndex((ushort)(idx + 0));
            mesh.SetNextIndex((ushort)(idx + 1));
            mesh.SetNextIndex((ushort)(idx + 2));
            
            // Triangle 2: 0-2-3
            mesh.SetNextIndex((ushort)(idx + 0));
            mesh.SetNextIndex((ushort)(idx + 2));
            mesh.SetNextIndex((ushort)(idx + 3));
        }
    }
}
