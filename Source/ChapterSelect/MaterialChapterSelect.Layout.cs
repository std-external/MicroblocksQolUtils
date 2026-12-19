using System.Collections;
using System.Reflection;
using System.Text.RegularExpressions;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Monocle;
using MonoMod.RuntimeDetour;

namespace Celeste.Mod.MicroblocksQolUtils;

public sealed partial class MaterialChapterSelect {
    private void EnsureSelectionVisible() {
        if (entries.Count == 0) return;
        ChapterLayout layout = ChapterLayout.Create(0f);
        ChapterContentLayout content = BuildContentLayout(layout, 0f);
        CardPlacement? placement = content.Cards.FirstOrDefault(item => item.EntryIndex == selectedIndex);
        if (placement is null) return;
        float top = placement.Rect.Y - layout.Cards.Y;
        cardScroll.EnsureVisible(top, top + placement.Rect.Height,
            layout.Cards.Height, MaxCardScroll(layout));
    }

    private void EnsureLevelSetVisible() {
        ChapterLayout layout = ChapterLayout.Create(0f);
        float top = selectedLevelSet * (ChapterLayout.SidebarItemHeight + ChapterLayout.SidebarItemGap);
        levelSetScroll.EnsureVisible(top, top + ChapterLayout.SidebarItemHeight,
            layout.SidebarItems.Height, MaxLevelSetScroll(layout));
    }

    private int SidebarIndexAt(Vector2 mouse, ChapterLayout layout) {
        if (!layout.SidebarItems.Contains(mouse)) return -1;
        for (int index = 0; index < levelSets.Count; index++) {
            if (layout.SidebarItem(index, levelSetScroll.Offset).Contains(mouse)) return index;
        }
        return -1;
    }

    private int CardIndexAt(Vector2 mouse, ChapterLayout layout) {
        if (!layout.Cards.Contains(mouse)) return -1;
        foreach (CardPlacement placement in BuildContentLayout(layout, cardScroll.Offset).Cards) {
            if (placement.Rect.Contains(mouse)) return placement.EntryIndex;
        }
        return -1;
    }

    private int SectionHeaderIndexAt(Vector2 mouse, ChapterLayout layout) {
        if (!layout.Cards.Contains(mouse) || !string.IsNullOrWhiteSpace(searchText)) return -1;
        foreach (SectionPlacement placement in BuildContentLayout(layout, cardScroll.Offset).Sections) {
            if (placement.Rect.Contains(mouse)) return placement.SectionIndex;
        }
        return -1;
    }

    private ChapterContentLayout BuildContentLayout(ChapterLayout layout, float scrollOffset) {
        List<CardPlacement> cards = [];
        List<SectionPlacement> headers = [];
        float cardWidth = (layout.Cards.Width - CardHorizontalGap * (Columns - 1)) / Columns;
        float y = layout.Cards.Y - scrollOffset;

        AddCardGrid(0, ungroupedEntries.Count);
        if (ungroupedEntries.Count > 0 && sections.Count > 0) y += GroupVerticalGap;

        for (int sectionIndex = 0; sectionIndex < sections.Count; sectionIndex++) {
            ChapterSection section = sections[sectionIndex];
            headers.Add(new SectionPlacement(sectionIndex,
                new MaterialRect(layout.Cards.X, y, layout.Cards.Width, GroupHeaderHeight)));
            y += GroupHeaderHeight + GroupHeaderGap;
            AddCardGrid(section.VisibleStart, section.VisibleCount);
            if (sectionIndex < sections.Count - 1) y += GroupVerticalGap;
        }

        float contentHeight = Math.Max(0f, y - (layout.Cards.Y - scrollOffset));
        return new ChapterContentLayout(cards, headers, contentHeight);

        void AddCardGrid(int start, int count) {
            if (count <= 0) return;
            int rows = (count + Columns - 1) / Columns;
            for (int localIndex = 0; localIndex < count; localIndex++) {
                int column = localIndex % Columns;
                int row = localIndex / Columns;
                cards.Add(new CardPlacement(start + localIndex, new MaterialRect(
                    layout.Cards.X + column * (cardWidth + CardHorizontalGap),
                    y + row * (CardHeight + CardVerticalGap),
                    cardWidth,
                    CardHeight
                )));
            }
            y += rows * CardHeight + (rows - 1) * CardVerticalGap;
        }
    }

    private float MaxCardScroll(ChapterLayout layout) {
        return Math.Max(0f, BuildContentLayout(layout, 0f).ContentHeight - layout.Cards.Height);
    }

    private float MaxLevelSetScroll(ChapterLayout layout) {
        float contentHeight = levelSets.Count == 0
            ? 0f
            : levelSets.Count * ChapterLayout.SidebarItemHeight
                + (levelSets.Count - 1) * ChapterLayout.SidebarItemGap;
        return Math.Max(0f, contentHeight - layout.SidebarItems.Height);
    }

    private static string CleanGroupTitle(string collabName, string fallback) {
        string localized = Dialog.CleanLevelSet(collabName);
        if (!string.IsNullOrWhiteSpace(localized)
            && !string.Equals(localized, collabName, StringComparison.Ordinal)) return localized;
        string value = System.Text.RegularExpressions.Regex.Replace(collabName, "(?<=[a-z])(?=[A-Z])", " ");
        value = System.Text.RegularExpressions.Regex.Replace(value, "(?<=[0-9])(?=[A-Z][a-z])", " ");
        return string.IsNullOrWhiteSpace(value) ? fallback : value;
    }

    private static string CleanName(string dialogKey, string fallback) {
        string value = Dialog.Clean(dialogKey ?? "");
        return string.IsNullOrWhiteSpace(value) || value == dialogKey ? fallback : value;
    }

    private static ChapterMetadata ResolveMetadata(AreaData area) {
        string key = area.Name ?? "";
        string author = CleanDialogValue(key + "_author", multiline: false);
        string description = FirstDialogValue(
            multiline: true,
            key + "_description",
            key + "_collabcredits"
        );
        List<ChapterMetadataTag> tags = ResolveMetadataTags(key + "_collabcreditstags");
        return new ChapterMetadata(author, description, tags);
    }

    private static string FirstDialogValue(bool multiline, params string[] keys) {
        foreach (string key in keys) {
            string value = CleanDialogValue(key, multiline);
            if (value.Length > 0) return value;
        }
        return "";
    }

    private static string CleanDialogValue(string key, bool multiline) {
        if (key.Length == 0 || !Dialog.Has(key)) return "";
        string cleaned = Dialog.Clean(key).Replace("\r", "");
        IEnumerable<string> lines = cleaned.Split('\n')
            .Select(line => WhitespaceRegex.Replace(line, " ").Trim())
            .Where(line => line.Length > 0);
        return multiline ? string.Join("\n", lines) : string.Join(" ", lines);
    }

    private static List<ChapterMetadataTag> ResolveMetadataTags(string key) {
        if (key.Length == 0 || !Dialog.Has(key)) return [];
        string raw = Dialog.Get(key).Replace("{break}", "\n").Replace("{n}", "\n");
        List<ChapterMetadataTag> tags = [];
        foreach (string rawLine in raw.Split('\n')) {
            string line = rawLine.Trim();
            if (line.Length == 0) continue;
            Color? textColor = null;
            Color? borderColor = null;
            Color? fillColor = null;
            Match match = CollabTagRegex.Match(line);
            if (match.Success) {
                line = match.Groups["text"].Value.Trim();
                CaptureCollection keys = match.Groups["key"].Captures;
                CaptureCollection values = match.Groups["value"].Captures;
                for (int index = 0; index < Math.Min(keys.Count, values.Count); index++) {
                    Color? color = TryParseColor(values[index].Value);
                    switch (keys[index].Value) {
                        case "color": textColor = color; break;
                        case "borderColor": borderColor = color; break;
                        case "fillColor": fillColor = color; break;
                    }
                }
            } else {
                line = DialogCommandRegex.Replace(line, "").Trim();
            }
            if (line.Length > 0) tags.Add(new ChapterMetadataTag(line, textColor, borderColor, fillColor));
        }
        return tags;
    }

    private static Color? TryParseColor(string value) {
        try {
            return Calc.HexToColor(value);
        } catch {
            return null;
        }
    }

    private static Color ContrastColor(Color background) {
        float luminance = (background.R * 0.2126f + background.G * 0.7152f + background.B * 0.0722f) / 255f;
        return luminance > 0.58f ? new Color(28, 24, 31) : Color.White;
    }

    private static List<string> WrapText(string value, float maxWidth, float scale, int maxLines) {
        List<string> lines = [];
        bool truncated = false;
        foreach (string paragraph in value.Replace("\r", "").Split('\n')) {
            string remaining = paragraph.Trim();
            if (remaining.Length == 0) continue;
            while (remaining.Length > 0) {
                if (lines.Count >= maxLines) {
                    truncated = true;
                    break;
                }
                int take = remaining.Length;
                while (take > 1 && SystemTtfFont.MeasureVisible(remaining[..take], scale).X > maxWidth) take--;
                if (take < remaining.Length) {
                    int whitespace = remaining.LastIndexOf(' ', take - 1, take);
                    if (whitespace > 0) take = whitespace;
                }
                lines.Add(remaining[..take].Trim());
                remaining = remaining[take..].TrimStart();
            }
            if (truncated) break;
        }
        if (truncated && lines.Count > 0)
            lines[^1] = MaterialTextUtil.Ellipsize(lines[^1] + "…", maxWidth, scale);
        return lines;
    }

    private static string UiText(string key, string fallback) {
        string value = Dialog.Clean(key);
        return string.IsNullOrWhiteSpace(value) || value == key ? fallback : value;
    }

    /// <summary>Dialog lookup that preserves <c>{0}</c> placeholders;
    /// <see cref="Dialog.Clean"/> strips them.</summary>
    private static string UiTextFormat(string key, string fallback) {
        string value = Dialog.Has(key) ? Dialog.Get(key) : "";
        return string.IsNullOrWhiteSpace(value) || value == key || value == $"[{key}]"
            ? fallback
            : value;
    }
}
