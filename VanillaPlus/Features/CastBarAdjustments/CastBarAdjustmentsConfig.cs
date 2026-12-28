using System.Numerics;
using FFXIVClientStructs.FFXIV.Component.GUI;
using VanillaPlus.Classes;

namespace VanillaPlus.Features.CastBarAdjustments;

public class CastBarAdjustmentsConfig : GameModificationConfig<CastBarAdjustmentsConfig> {
    protected override string FileName => nameof(CastBarAdjustments);

    public bool HideCasting;
    public bool HideIcon;
    public bool HideInterrupted;
    public bool HideCountdown;
    public bool HideName;

    public AlignmentType NameAlignment = AlignmentType.Left;
    public Vector2 NameOffset;
    public AlignmentType CountdownAlignment = AlignmentType.Right;
    public Vector2 CountdownOffset;

    public bool ShowSlideCast;
    public bool AutomaticWindow;
    public bool ClassicMode;
    public int Width = 3;
    public int ExtraHeight;
    public int OffsetMilliseconds = 500;
    public static readonly Vector4 DefaultMarkerColor = new(0.8f, 0.3f, 0.3f, 1);
    public static readonly Vector4 DefaultReadyColor = new(0.3f, 0.8f, 0.3f, 1);
    public Vector4 MarkerColor = DefaultMarkerColor;
    public Vector4 ReadyColor = DefaultReadyColor;
}
