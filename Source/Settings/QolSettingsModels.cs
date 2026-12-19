using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Monocle;

namespace Celeste.Mod.MicroblocksQolUtils;

internal sealed partial class QolSettingsOverlay {
    private enum RecorderSettingsSection { Automatic, DeathReplay, Quality, Storage, Controls, Library }

    private static string FormatDuration(double seconds) {
        TimeSpan duration = TimeSpan.FromSeconds(Math.Max(0, seconds));
        return duration.TotalHours >= 1
            ? $"{(int)duration.TotalHours:00}:{duration.Minutes:00}:{duration.Seconds:00}"
            : $"{duration.Minutes:00}:{duration.Seconds:00}";
    }

    private static string FormatBytes(long bytes) {
        string[] units = ["B", "KB", "MB", "GB", "TB"];
        double value = Math.Max(0, bytes);
        int unit = 0;
        while (value >= 1024d && unit < units.Length - 1) {
            value /= 1024d;
            unit++;
        }
        return unit == 0 ? $"{value:0} {units[unit]}" : $"{value:0.#} {units[unit]}";
    }

    /// <summary>Dialog text when the key exists, otherwise the built-in fallback.</summary>
    private static string Localized(string key, string fallback) =>
        Dialog.Has(key) ? Dialog.Clean(key) : fallback;

    private static string FormatEnum<T>(T value) where T : struct, Enum => value switch {
        MiniMapShape.Circle => "圆形",
        MiniMapShape.Square => "方形",
        MiniMapAvatarShape.Circle => "圆形",
        MiniMapAvatarShape.Square => "方形",
        MiniMapNameMode.None => "不显示",
        MiniMapNameMode.WatchedOnly => "仅关心的人",
        MiniMapNameMode.Everyone => "所有人",
        RecorderSettingsSection.Automatic => "自动录制",
        RecorderSettingsSection.DeathReplay => "死亡回放",
        RecorderSettingsSection.Quality => "画质声音",
        RecorderSettingsSection.Storage => "存储清理",
        RecorderSettingsSection.Controls => "快捷键",
        RecorderSettingsSection.Library => "录像库",
        AutoRecordingMode.Off => "关闭",
        AutoRecordingMode.Chapter => "完整流程",
        AutoRecordingMode.Golden => "金草莓挑战",
        GoldenRecordingEnd.BerryCollected => "金草莓结算",
        GoldenRecordingEnd.ChapterComplete => "整关完成",
        GoldenRecordingDeath.Discard => "丢弃录制",
        GoldenRecordingDeath.Continue => "不停止录制",
        GoldenRecordingDeath.Save => "保存录像",
        RecordingPolicy.EveryRoom => "完整流程",
        RecordingPolicy.GoldenRunsOnly => "仅金草莓",
        // Localised: both locale files carry the option names, and the Chinese
        // literal stays as the fallback when a language does not.
        BgmRecordingMode.CaptureGameMix => Localized("modoptions_microblocksqolutils_bgmmode_live",
            "保留游戏现场"),
        BgmRecordingMode.SfxOnlyWithPostMix => Localized("modoptions_microblocksqolutils_bgmmode_seamless",
            "自动无缝拼接"),
        CollisionBoxDisplayMode.Hidden => "不显示碰撞箱",
        CollisionBoxDisplayMode.Visible => "显示碰撞箱",
        CollisionBoxDisplayMode.Only => "只显示碰撞箱",
        _ => value.ToString()
    };

    private static string Trim(string value, int maxCharacters) => value.Length <= maxCharacters
        ? value
        : value[..Math.Max(1, maxCharacters - 1)] + "…";

    private static string TrimFromLeft(string value, int maxCharacters) => value.Length <= maxCharacters
        ? value
        : "…" + value[^Math.Max(1, maxCharacters - 1)..];

    private enum SettingKind {
        Toggle,
        Range,
        Enum,
        Text,
        Action,
        Status
    }

    private enum CloseDestination {
        None,
        PauseMenu,
        Game
    }

    private sealed record SettingsTab(
        string Title,
        string Icon,
        List<SettingRow> Rows,
        bool RecorderPage = false,
        bool ProfilerPage = false
    );

    private sealed class SettingRow {
        public string Label { get; }
        public SettingKind Kind { get; }
        public Func<string> Value { get; }
        public Action<int>? Change { get; }
        public Func<bool>? IsVisible { get; set; }
        public Func<bool>? IsEnabled { get; }
        public Func<bool>? ToggleValue { get; }
        public bool HighlightWhenOn { get; }
        public Func<float>? Normalized { get; }
        public Action<float>? SetNormalized { get; }
        public IReadOnlyList<string>? Options { get; }
        public Func<int>? SelectedOption { get; }
        public Action<int>? SelectOption { get; }
        public Func<string>? EditValue { get; }
        public Func<string, bool>? CommitEdit { get; }
        public bool NumericInput { get; }
        public string? Placeholder { get; }
        public int MaxInputLength { get; }
        public float FocusAnimation { get; set; }
        public float HoverAnimation { get; set; }
        public float ToggleAnimation { get; set; }
        public float SliderAnimation { get; set; }
        public float Pulse { get; set; }

        public SettingRow(
            string label,
            SettingKind kind,
            Func<string> value,
            Action<int>? change = null,
            Func<bool>? isEnabled = null,
            Func<bool>? toggleValue = null,
            bool highlightWhenOn = false,
            Func<float>? normalized = null,
            Action<float>? setNormalized = null,
            IReadOnlyList<string>? options = null,
            Func<int>? selectedOption = null,
            Action<int>? selectOption = null,
            Func<string>? editValue = null,
            Func<string, bool>? commitEdit = null,
            bool numericInput = false,
            string? placeholder = null,
            int maxInputLength = 120
        ) {
            Label = label;
            Kind = kind;
            Value = value;
            Change = change;
            IsEnabled = isEnabled;
            ToggleValue = toggleValue;
            HighlightWhenOn = highlightWhenOn;
            Normalized = normalized;
            SetNormalized = setNormalized;
            Options = options;
            SelectedOption = selectedOption;
            SelectOption = selectOption;
            EditValue = editValue;
            CommitEdit = commitEdit;
            NumericInput = numericInput;
            Placeholder = placeholder;
            MaxInputLength = maxInputLength;
        }

        public bool Enabled() => IsEnabled?.Invoke() ?? true;

        public void InitializeVisuals() {
            ToggleAnimation = ToggleValue?.Invoke() == true ? 1f : 0f;
            SliderAnimation = Normalized?.Invoke() ?? 0f;
        }
    }

    private readonly record struct OverlayLayout(
        MaterialRect Panel,
        MaterialRect Header,
        MaterialRect Navigation,
        MaterialRect NavigationItems,
        MaterialRect Body,
        MaterialRect ContentHeader,
        MaterialRect Rows
    ) {
        public const float NavigationHeaderHeight = 64f;

        public static OverlayLayout Create(float transition) {
            MaterialSplitPageLayout page = MaterialSplitPageLayout.Create(transition);
            return new OverlayLayout(page.Frame, page.Header, page.Navigation,
                page.NavigationItems(NavigationHeaderHeight), page.Content, page.ContentHeader,
                page.ContentBody);
        }

        public MaterialRect Tab(int index, int count) {
            _ = count;
            return MaterialSplitPageLayout.Tab(NavigationItems, index);
        }

        public MaterialRect Row(int index, float scrollOffset) {
            int column = index % Columns;
            int band = index / Columns;
            float width = (Rows.Width - RowGap) / Columns;
            return new MaterialRect(
                Rows.X + column * (width + RowGap),
                Rows.Y + band * (RowHeight + RowGap) - scrollOffset,
                width,
                RowHeight
            );
        }
    }
}
