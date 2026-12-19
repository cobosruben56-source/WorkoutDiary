using Microsoft.Maui.Controls.Shapes;

namespace MauiApp1.Views;

/// <summary>Small shared styling helpers so every page looks the same.</summary>
public static class UiKit
{
    public static readonly Color Ink = Color.FromArgb("#20252D");
    public static readonly Color Muted = Color.FromArgb("#737B87");
    public static readonly Color Accent = Color.FromArgb("#3D6F5B");
    public static readonly Color Canvas = Color.FromArgb("#F4F6F5");
    public static readonly Color CardStroke = Color.FromArgb("#E2E6E4");
    public static readonly Color Warn = Color.FromArgb("#B4543A");

    public static Border Card(View content, double padding = 14, Color? stroke = null) => new()
    {
        BackgroundColor = Colors.White,
        Stroke = new SolidColorBrush(stroke ?? CardStroke),
        StrokeThickness = 1,
        StrokeShape = new RoundRectangle { CornerRadius = 14 },
        Padding = padding,
        Content = content
    };

    public static Label SectionHeader(string text) => new()
    {
        Text = text,
        FontSize = 16,
        FontAttributes = FontAttributes.Bold,
        TextColor = Ink,
        Margin = new Thickness(0, 8, 0, 0)
    };

    public static Border MetricCard(string value, string label)
    {
        var stack = new VerticalStackLayout { Spacing = 2 };
        stack.Add(new Label
        {
            Text = value,
            FontSize = 22,
            FontAttributes = FontAttributes.Bold,
            TextColor = Ink
        });
        stack.Add(new Label { Text = label, FontSize = 11, TextColor = Muted });

        return Card(stack, 12);
    }

    public static Button PrimaryButton(string text) => new()
    {
        Text = text,
        BackgroundColor = Accent,
        TextColor = Colors.White,
        CornerRadius = 12,
        HeightRequest = 48,
        FontAttributes = FontAttributes.Bold,
        FontSize = 15
    };
}
