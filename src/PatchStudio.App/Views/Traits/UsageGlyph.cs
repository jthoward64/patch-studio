// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Rendering;
using Avalonia.Layout;
using Avalonia.Media;

namespace PatchStudio.Views.Traits;

/// <summary>
/// The <see cref="UsageIcons"/> glyph for the record types a Trait is used on, 14 pixels square in the text colour, the whole square
/// answering the pointer; hidden when unknown.
/// </summary>
internal sealed class UsageGlyph : Control, ICustomHitTest
{
    public static readonly StyledProperty<IReadOnlySet<string>?> UsedOnProperty = AvaloniaProperty.Register<UsageGlyph, IReadOnlySet<string>?>(nameof(UsedOn));

    public static readonly StyledProperty<IBrush?> ForegroundProperty = TextElement.ForegroundProperty.AddOwner<UsageGlyph>();

    private const double Size = 14;
    private static readonly Matrix Scale = Matrix.CreateScale(Size / 24, Size / 24);

    static UsageGlyph()
    {
        AffectsRender<UsageGlyph>(UsedOnProperty, ForegroundProperty);
        IsVisibleProperty.OverrideDefaultValue<UsageGlyph>(false);
        VerticalAlignmentProperty.OverrideDefaultValue<UsageGlyph>(VerticalAlignment.Center);
    }

    public IReadOnlySet<string>? UsedOn
    {
        get => GetValue(UsedOnProperty);
        set => SetValue(UsedOnProperty, value);
    }

    public IBrush? Foreground
    {
        get => GetValue(ForegroundProperty);
        set => SetValue(ForegroundProperty, value);
    }

    /// <summary>What it draws.</summary>
    public Geometry? Glyph { get; private set; }

    public override void Render(DrawingContext context)
    {
        if (Glyph is null)
        {
            return;
        }
        using (context.PushOpacity(0.75))
        using (context.PushTransform(Scale))
        {
            context.DrawGeometry(Foreground, null, Glyph);
        }
    }

    protected override Size MeasureOverride(Size availableSize) => new(Size, Size);

    public bool HitTest(Point point) => new Rect(Bounds.Size).Contains(point);

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == UsedOnProperty)
        {
            var usedOn = UsedOn;
            Glyph = UsageIcons.GlyphOf(usedOn);
            var tip = UsageIcons.TipOf(usedOn);
            IsVisible = usedOn is not null;
            ToolTip.SetTip(this, tip);
            AutomationProperties.SetName(this, tip);
        }
    }
}
