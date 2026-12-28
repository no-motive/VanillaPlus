using System;
using System.Numerics;
using Dalamud.Game.ClientState.Conditions;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.UI;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.Core.Enums;
using KamiToolKit.UI.Nodes;
using KamiToolKit.UI.Nodes.Simplified;

namespace VanillaPlus.Features.CastBarAdjustments;

internal unsafe class CastBarController(CastBarAdjustmentsConfig config, AdaptiveWindow timing, Action refresh) {
    private SimpleNineGridNode? window;
    private ColorImageNode? line;
    private TextNode? name;
    private TextNode? countdown;
    private readonly uint[] hiddenNodes = new uint[5];
    private int hiddenCount;

    public void Restore(AddonCastBar* bar) {
        while (hiddenCount > 0) {
            var node = bar->GetNodeById(hiddenNodes[--hiddenCount]);
            if (node is not null) node->ToggleVisibility(true);
        }
    }

    public void FinalizeBar(AddonCastBar* bar) {
        Restore(bar);
        timing.ResetCast();
        name?.Dispose();
        countdown?.Dispose();
        name = countdown = null;
        window?.Dispose();
        line?.Dispose();
        window = null;
        line = null;
    }

    public void UpdateMarkerVisibility(AddonCastBar* bar) {
        if (window is not null) window.IsVisible = false;
        if (line is not null) line.IsVisible = false;
        if (!config.ShowSlideCast || bar->CastTime <= 0) {
            timing.ResetCast();
            return;
        }

        if (config.AutomaticWindow) {
            var previous = timing.Estimate;
            var interrupted = bar->GetNodeById(2);
            timing.Observe(bar->CastTime * 10f, bar->CastPercent, ICondition.Get()[ConditionFlag.Casting],
                interrupted is not null && interrupted->IsVisible() && interrupted->Color.A > 0);
            if (previous != timing.Estimate) refresh();
        }

        UpdateMarker(bar);
    }

    public void ApplyLayout(AddonCastBar* bar) {
        if (hiddenCount != 0) Restore(bar);
        if (name is not null) name.IsVisible = false;
        if (countdown is not null) countdown.IsVisible = false;
        if (config.HideInterrupted) Hide(bar, 2);

        var track = bar->GetNodeById(9);
        if (track is null || track->Width <= 8) return;
        if (config.HideIcon) Hide(bar, 8);
        if (config.HideCasting) Hide(bar, 6);
        if (config.HideName) Hide(bar, 4);
        else PositionText(bar, 4, ref name, track, 0, config.NameAlignment, config.NameOffset);
        if (config.HideCountdown) Hide(bar, 7);
        else if (config.HideCasting) PositionText(bar, 7, ref countdown, track, 30, config.CountdownAlignment, config.CountdownOffset);
    }

    private void PositionText(AddonCastBar* bar, uint id, ref TextNode? label, AtkResNode* track,
        int y, AlignmentType alignment, Vector2 offset) {
        var source = bar->GetTextNodeById(id);
        if (source is null || track->ParentNode is null || !source->IsVisible()) return;
        if (label is null) {
            label = new TextNode();
            label.AttachNode(track, NodePosition.AfterTarget);
        }

        label.FontType = source->FontType;
        label.FontSize = source->FontSize;
        label.TextFlags = source->TextFlags;
        label.AlignmentType = alignment;
        label.Size = new Vector2(160, source->Height);
        label.Position = new Vector2(track->X + 4, y) + offset;
        label.Node->TextColor = source->TextColor;
        label.Node->EdgeColor = source->EdgeColor;
        label.Node->Color = source->Color;
        if (!label.Node->NodeText.AsSpan().SequenceEqual(source->NodeText.AsSpan())) {
            label.Node->SetText(source->NodeText.AsSpan());
        }
        label.IsVisible = true;
        Hide(bar, id);
    }

    private void Hide(AddonCastBar* bar, uint id) {
        var node = bar->GetNodeById(id);
        if (node is null || !node->IsVisible()) return;
        hiddenNodes[hiddenCount++] = id;
        node->ToggleVisibility(false);
    }

    internal static float SlideStart(float castTime, int milliseconds)
        => castTime <= 0 ? 1 : Math.Clamp(1 - milliseconds / (castTime * 10f), 0, 1);

    private void UpdateMarker(AddonCastBar* bar) {
        var progress = bar->GetNodeById(11);
        if (progress is null || progress->Type != NodeType.NineGrid || progress->ParentNode is null) return;

        var start = SlideStart(bar->CastTime, timing.Window(config.AutomaticWindow, config.OffsetMilliseconds));
        var x = 160 * start;
        var ready = config.AutomaticWindow ? timing.Ready : bar->CastPercent > start * 100;
        var color = ready ? config.ReadyColor : config.MarkerColor;

        if (config.ClassicMode) {
            if (line is null) {
                line = new ColorImageNode();
                line.AttachNode(progress, NodePosition.AfterTarget);
            }

            var extra = Math.Clamp(config.ExtraHeight, 0, 20);
            line.Position = new Vector2(x, 4 - extra);
            line.Size = new Vector2(Math.Clamp(config.Width, 1, 10), 12 + 2 * extra);
            line.Color = color;
            line.IsVisible = true;
            return;
        }

        if (window is null) {
            var background = bar->GetNodeById(10);
            if (background is null || background->ParentNode != progress->ParentNode) return;

            var grid = (AtkNineGridNode*)progress;
            if (grid->PartsList is null || grid->PartsList->PartCount == 0 || grid->PartsList->Parts is null) return;
            var part = grid->PartsList->Parts;
            var path = part->LoadedPath;
            if (string.IsNullOrEmpty(path)) return;

            window = new SimpleNineGridNode {
                TexturePath = path,
                TextureCoordinates = new Vector2(part->U, part->V),
                TextureSize = new Vector2(part->Width, part->Height),
                Offsets = new Vector4(grid->TopOffset, grid->BottomOffset, grid->LeftOffset, grid->RightOffset),
            };
            window.AttachNode(background, NodePosition.AfterTarget);
        }

        window.Position = new Vector2(x - 8, 0);
        window.Size = new Vector2(168 - (int)x, 20);
        window.AddColor = new Vector3(color.X, color.Y, color.Z);
        window.MultiplyColor = window.AddColor * 2.55f;
        window.Alpha = color.W;
        window.IsVisible = true;
    }
}
