using System.Collections;
using System.Diagnostics;
using System.Diagnostics.Tracing;
using System.Globalization;
using System.Reflection;
using System.Text;
using Microsoft.Diagnostics.NETCore.Client;
using Microsoft.Diagnostics.Symbols;
using Microsoft.Diagnostics.Tracing;
using Microsoft.Diagnostics.Tracing.Etlx;
using Microsoft.Diagnostics.Tracing.Stacks;
using MonoMod.RuntimeDetour;

namespace Celeste.Mod.MicroblocksQolUtils;

internal enum ManagedSamplingStage {
    Idle,
    WarmingUp,
    Sampling,
    Analyzing,
    Complete,
    Failed
}

internal sealed record ManagedProfileEntry(
    string Owner,
    string Method,
    string? HookTarget,
    bool IsMod,
    double Milliseconds,
    double Percent
);

internal sealed record ManagedProfileReport(
    DateTime CapturedAt,
    double DurationSeconds,
    int StackSamples,
    double UpdateCpuMilliseconds,
    double RenderCpuMilliseconds,
    double OtherCpuMilliseconds,
    int FrameCount,
    double AverageFrameMilliseconds,
    double MaximumFrameMilliseconds,
    double MaximumUpdateMilliseconds,
    double MaximumRenderMilliseconds,
    IReadOnlyList<ManagedProfileEntry> Update,
    IReadOnlyList<ManagedProfileEntry> Render,
    string TracePath,
    string SummaryPath
);
