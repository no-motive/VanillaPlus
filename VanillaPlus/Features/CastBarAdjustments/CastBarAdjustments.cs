using System;
using System.Numerics;
using System.Threading.Tasks;
using FFXIVClientStructs.FFXIV.Client.UI;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.Controls.Builders;
using KamiToolKit.Services.Controllers;
using KamiToolKit.UI.Nodes.Components;
using VanillaPlus.Classes;
using VanillaPlus.Enums;

namespace VanillaPlus.Features.CastBarAdjustments;

public class CastBarAdjustments : GameModification {
    public override ModificationInfo ModificationInfo => new() {
        DisplayName = Strings.ModificationDisplay_CastBarAdjustments,
        Description = Strings.ModificationDescription_CastBarAdjustments,
        Authors = ["Caraxi"],
        Tags = ["SlideCast", "Slide Cast", "Castbar"],
        Type = ModificationType.UserInterface,
        CompatibilityModule = new SimpleTweaksCompatibilityModule("UiAdjustments@CastBarAdjustments"),
    };

    private sealed class WindowSlider : SliderNode {
        public void Refresh(bool automatic, int value) {
            if (IsDisposed) return;
            Step = automatic ? 1 : 50;
            SetValueSilent(value);
            IsEnabled = !automatic;
        }
    }

    private WindowSlider? slider;
    private readonly AdaptiveWindow timing = new();
    private AddonController<AddonCastBar>? controller;
    private CastBarAdjustmentsConfig? config;

    private void RefreshWindow() {
        if (config is null) return;
        slider?.Refresh(config.AutomaticWindow, timing.Window(config.AutomaticWindow, config.OffsetMilliseconds));
    }

    public override async Task OnEnableAsync() {
        config = await CastBarAdjustmentsConfig.Load();
        var adjustments = new CastBarController(config, timing, RefreshWindow);
        unsafe {
            controller = new AddonController<AddonCastBar> {
                AddonName = "_CastBar",
                OnPostUpdate = adjustments.UpdateMarkerVisibility,
                OnPreDraw = adjustments.ApplyLayout,
                OnPostDraw = adjustments.Restore,
                OnFinalize = adjustments.FinalizeBar,
            };
        }

        await controller.EnableAsync();
    }

    public override async Task OnDisableAsync() {
        await controller.DisposeAsyncSafe();
        controller = null;
        slider = null;
        timing.ResetCast();
        config = null;
    }

    public override void BuildConfigUi(NodeBuilder nodeBuilder) {
        if (config is null) return;

        nodeBuilder.Scrolling(builder => builder
            .Spacer(10)
            .CheckboxRow(Strings.CastBarAdjustments_HideCasting, config.HideCasting, value => {
                config.HideCasting = value;
                config.Save();
            })
            .CheckboxRow(Strings.CastBarAdjustments_HideIcon, config.HideIcon, value => {
                config.HideIcon = value;
                config.Save();
            })
            .CheckboxRow(Strings.CastBarAdjustments_HideInterrupted, config.HideInterrupted, value => {
                config.HideInterrupted = value;
                config.Save();
            })
            .CheckboxRow(Strings.CastBarAdjustments_HideCountdown, config.HideCountdown, value => {
                config.HideCountdown = value;
                config.Save();
            })
            .CheckboxRow(Strings.CastBarAdjustments_HideName, config.HideName, value => {
                config.HideName = value;
                config.Save();
            })
            .BuildAction(section => BuildTextSettings(section, Strings.CastBarAdjustments_Name,
                config.NameAlignment, config.NameOffset, value => config.NameAlignment = value, value => config.NameOffset = value))
            .BuildAction(section => BuildTextSettings(section, Strings.CastBarAdjustments_Countdown,
                config.CountdownAlignment, config.CountdownOffset, value => config.CountdownAlignment = value, value => config.CountdownOffset = value))
            .Spacer(10)
            .Separator()
            .Spacer(6)
            .CheckboxRow(Strings.CastBarAdjustments_ShowSlideCast, config.ShowSlideCast, value => {
                config.ShowSlideCast = value;
                config.Save();
            })
            .CheckboxRow(Strings.CastBarAdjustments_AutomaticWindow, config.AutomaticWindow, value => {
                config.AutomaticWindow = value;
                timing.ResetCast();
                RefreshWindow();
                config.Save();
            })
            .Row(Strings.CastBarAdjustments_OffsetMilliseconds, row => {
                slider = new WindowSlider {
                    Size = new Vector2(100, 24),
                    Min = 0,
                    Max = 1000,
                    Step = 50,
                    OnValueUpdate = value => {
                        if (config.AutomaticWindow) return;
                        config.OffsetMilliseconds = value;
                        config.Save();
                    },
                };
                row.AddNode(slider);
                RefreshWindow();
            })
            .ColorEditRow(Strings.CastBarAdjustments_MarkerColor, config.MarkerColor, CastBarAdjustmentsConfig.DefaultMarkerColor, value => {
                config.MarkerColor = value;
                config.Save();
            })
            .ColorEditRow(Strings.CastBarAdjustments_ReadyColor, config.ReadyColor, CastBarAdjustmentsConfig.DefaultReadyColor, value => {
                config.ReadyColor = value;
                config.Save();
            })
            .CheckboxRow(Strings.CastBarAdjustments_ClassicMode, config.ClassicMode, value => {
                config.ClassicMode = value;
                config.Save();
            })
            .IntSliderRow(Strings.CastBarAdjustments_Width, config.Width, 1, 10, value => {
                config.Width = value;
                config.Save();
            })
            .IntSliderRow(Strings.CastBarAdjustments_ExtraHeight, config.ExtraHeight, 0, 20, value => {
                config.ExtraHeight = value;
                config.Save();
            }));
    }

    private void BuildTextSettings(NodeBuilder builder, string title, AlignmentType alignment, Vector2 offset,
        Action<AlignmentType> setAlignment, Action<Vector2> setOffset) {
        builder.Spacer(10)
            .TextCentered(title, 18)
            .Separator()
            .Spacer(6)
            .ComboRow(Strings.TextNodeConfig_Alignment, [AlignmentType.Left, AlignmentType.Center, AlignmentType.Right],
                alignment, value => {
                    setAlignment(value);
                    config?.Save();
                }, value => value.Description)
            .IntSliderRow(Strings.CastBarAdjustments_X, (int)offset.X, -100, 100, value => {
                offset.X = value;
                setOffset(offset);
                config?.Save();
            })
            .IntSliderRow(Strings.CastBarAdjustments_Y, (int)offset.Y, -100, 100, value => {
                offset.Y = value;
                setOffset(offset);
                config?.Save();
            });
    }
}
