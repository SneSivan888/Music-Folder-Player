using System.Windows;
using System.Windows.Media;

namespace MusicFolderPlayer;

public static class ThemeService
{
    public static void Apply(Settings settings)
    {
        void Brush(string key, string night, string day)
        {
            var color = (Color)ColorConverter.ConvertFromString(settings.LightTheme ? day : night);
            var brush = new SolidColorBrush(color);
            brush.Freeze();
            Application.Current.Resources[key] = brush;
        }

        Brush("Bg",        "#111318", "#FFFFFF");
        Brush("Sidebar",   "#171A20", "#F5F6F9");
        Brush("Panel",     "#1B1E26", "#FBFCFD");
        Brush("Text",      "#F4F6FA", "#171B25");
        Brush("Muted",     "#A4ACBB", "#596273");
        Brush("Line",      "#2B2F39", "#DFE4EB");
        Brush("Input",     "#222630", "#E9EDF3");
        Brush("Hover",     "#2C313C", "#DFE6EF");
        Brush("Selection", "#303642", "#E2E9F3");
        Brush("Track",     "#424855", "#C9D0DA");
        Brush("Heart",     "#FF87A6", "#CC315C");
        Brush("Accent", settings.Violet ? "#C3ACFF" : "#62E6BC", settings.Violet ? "#6840BF" : "#00765E");
        Brush("Ink", "#10151C", "#FFFFFF");
        Brush("Playing", settings.Violet ? "#302A43" : "#1C3433", settings.Violet ? "#EDE7FC" : "#DEF5EF");
    }
}
