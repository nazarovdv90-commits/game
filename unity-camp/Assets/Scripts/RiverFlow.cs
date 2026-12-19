using System;

// One-dimensional, finite-volume, gravity-driven channel approximation.
// Each cell has the same plan area; boundaries are closed. Flux is damped,
// and outflow is limited by available depth, preserving non-negative volume.
// This is not a full Navier-Stokes or validated hydraulic solver.
public sealed class RiverFlow
{
    const float Gravity = 9.81f;
    readonly float[] bed;
    readonly float[] depth;
    readonly float[] flux;
    readonly float[] proposed;
    readonly float[] outgoing;
    readonly float[] delta;
    readonly float spacing;
    readonly float damping;

    public int Count { get { return depth.Length; } }
    public RiverFlow(float[] bedHeights, float cellSpacing, float initialDepth, float friction = 1.5f)
    {
        if (bedHeights == null || bedHeights.Length < 2) throw new ArgumentException("At least two cells are required.");
        if (cellSpacing <= 0f || initialDepth < 0f || friction < 0f) throw new ArgumentOutOfRangeException();
        bed = (float[])bedHeights.Clone(); spacing = cellSpacing; damping = friction;
        depth = new float[bed.Length]; flux = new float[bed.Length - 1]; proposed = new float[flux.Length];
        outgoing = new float[bed.Length]; delta = new float[bed.Length];
        for (int i = 0; i < depth.Length; i++) depth[i] = initialDepth;
    }
    public float Surface(int i) { return bed[i] + depth[i]; }
    public float Depth(int i) { return depth[i]; }
    public float MeanFlux()
    {
        float total = 0f; for (int i = 0; i < flux.Length; i++) total += flux[i];
        return total / flux.Length;
    }
    public float[] CopyDepth(){return (float[])depth.Clone();}
    public float[] CopyFlux(){return (float[])flux.Clone();}
    public void Restore(float[] savedDepth,float[] savedFlux)
    {
        if(savedDepth==null||savedFlux==null||savedDepth.Length!=depth.Length||savedFlux.Length!=flux.Length)throw new ArgumentException("Invalid flow state.");
        foreach(float value in savedDepth)if(float.IsNaN(value)||float.IsInfinity(value)||value<0f)throw new ArgumentException("Invalid depth.");
        foreach(float value in savedFlux)if(float.IsNaN(value)||float.IsInfinity(value))throw new ArgumentException("Invalid flux.");
        Array.Copy(savedDepth,depth,depth.Length);Array.Copy(savedFlux,flux,flux.Length);
    }
    public void Step(float dt)
    {
        if (dt <= 0f) return;
        Array.Clear(outgoing, 0, outgoing.Length); Array.Clear(delta, 0, delta.Length);
        for (int i = 0; i < flux.Length; i++)
        {
            float meanDepth = (depth[i] + depth[i + 1]) * .5f;
            float gradient = (Surface(i + 1) - Surface(i)) / spacing;
            float q = (flux[i] - Gravity * meanDepth * gradient * dt) / (1f + damping * dt);
            // Candidate transfer measured as water depth per cell.
            float transfer = q * dt / spacing;
            proposed[i] = transfer;
            if (transfer > 0f) outgoing[i] += transfer;
            else outgoing[i + 1] -= transfer;
        }
        for (int i = 0; i < proposed.Length; i++)
        {
            float transfer = proposed[i]; int donor = transfer >= 0f ? i : i + 1;
            if (outgoing[donor] > depth[donor] && outgoing[donor] > 0f)
                transfer *= depth[donor] / outgoing[donor];
            delta[i] -= transfer; delta[i + 1] += transfer;
            flux[i] = transfer * spacing / dt;
        }
        for (int i = 0; i < depth.Length; i++) depth[i] = Math.Max(0f, depth[i] + delta[i]);
    }
}
