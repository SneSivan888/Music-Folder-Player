using System.Windows;
using System.Windows.Media;

namespace MusicFolderPlayer;

// Reusable vector sleeves for music without artwork. The same folder keeps
// its color in the library, the album header and the transport.
public sealed class CoverArt : FrameworkElement
{
    static DependencyProperty VisualProperty<T>(string name, T value) => DependencyProperty.Register(
        name, typeof(T), typeof(CoverArt), new FrameworkPropertyMetadata(value, FrameworkPropertyMetadataOptions.AffectsRender));
    public static readonly DependencyProperty SourceProperty = VisualProperty<ImageSource?>(nameof(Source), null);
    public static readonly DependencyProperty SeedProperty = VisualProperty(nameof(Seed), "");
    public static readonly DependencyProperty FavoriteProperty = VisualProperty(nameof(Favorite), false);
    public ImageSource? Source { get => (ImageSource?)GetValue(SourceProperty); set => SetValue(SourceProperty, value); }
    public string Seed { get => (string)GetValue(SeedProperty); set => SetValue(SeedProperty, value); }
    public bool Favorite { get => (bool)GetValue(FavoriteProperty); set => SetValue(FavoriteProperty, value); }

    static readonly DrawingImage[] Sleeves = [
        Sleeve("22425A", "78EEC9", "35828A", "195264", "112E42"),
        Sleeve("3B276F", "FF9AAB", "9863BC", "60368E", "261951", 1),
        Sleeve("883E53", "FFCD87", "F58163", "A54454", "4B2945", 2),
        Sleeve("1F3376", "8BDEFF", "4A91D8", "2F56AA", "162E6E", 3),
        Sleeve("312063", "BBBCFF", "7665DC", "4539A3", "211C60", 4),
        Sleeve("366356", "E6EEA3", "87BA79", "317D68", "183F46", 5),
        Sleeve("582059", "FFAC8B", "DF597D", "A12F67", "481949", 6)
    ];

    static DrawingImage Sleeve(string top, string sky, string back, string middle, string front, int design=0)
    {
        static Color ColorOf(string hex) => (Color)ColorConverter.ConvertFromString("#" + hex);
        static Brush Fill(string hex) => new SolidColorBrush(ColorOf(hex));
        var drawing = new DrawingGroup { ClipGeometry = new RectangleGeometry(new Rect(0,0,100,100)) };
        using (var dc = drawing.Open())
        {
            dc.DrawRectangle(new LinearGradientBrush(ColorOf(top), ColorOf(sky), 74), null, new Rect(0,0,100,100));
            if (design == 0) {
            dc.DrawEllipse(Fill("FFF1C9"), null, new Point(68,34), 12,12);
            dc.DrawGeometry(Fill(back), null, Geometry.Parse("M0,53 Q12,56 21,51 T42,45 C58,46 64,59 100,34 V100 H0 Z"));
            dc.DrawGeometry(Fill(middle), null, Geometry.Parse("M0,40 C28,43 41,74 74,63 Q88,58 100,60 V100 H0 Z"));
            dc.DrawGeometry(Fill(front), null, Geometry.Parse("M0,69 C40,96 55,66 100,50 V100 H0 Z"));
            }
            else if (design == 1)
            {
                dc.DrawEllipse(Fill("FFE1C2"),null,new Point(50,49),32,32);
                for (int i=0; i<10; i++)
                    dc.DrawRectangle(Fill(i<4 ? back : middle),null,new Rect(0,47+i*5,100,1+i*.36));
                dc.DrawGeometry(Fill(front),null,Geometry.Parse("M0,53 L18,67 L26,63 L46,80 L68,70 L80,76 L100,56 V100 H0 Z"));
            }
            else if (design == 2)
            {
                dc.DrawRectangle(new LinearGradientBrush(ColorOf(sky),ColorOf(back),85),null,new Rect(0,0,100,100));
                dc.DrawEllipse(Fill(front),null,new Point(64,68),53,53);
                for(int i=0;i<12;i++)
                    dc.DrawEllipse(null,new Pen(Fill("36FFFFFF"),.6),new Point(64,68),22+i*2.5,22+i*2.5);
                dc.DrawEllipse(Fill(back), null, new Point(64,68),18,18);
                dc.DrawEllipse(Fill(front),null,new Point(64,68),3,3);
            }
            else if (design == 3)
            {
                dc.DrawEllipse(Fill("C5F6FF"),null,new Point(40,39),23,23);
                dc.DrawGeometry(Fill(middle),null,Geometry.Parse("M0,76 L31,49 39,55 64,26 100,63 V100 H0 Z"));
                dc.DrawGeometry(Fill(back),null,Geometry.Parse("M22,76 L64,26 50,57 56,53 41,76 Z"));
                dc.DrawGeometry(Fill(front),null,Geometry.Parse("M0,62 L15,56 44,78 73,69 100,48 V100 H0 Z"));
            }
            else if (design == 4)
            {
                for (int i=0; i<20; i++)
                {
                    var path=new StreamGeometry();
                    using(var ctx=path.Open()){
                        ctx.BeginFigure(new Point(0,20+i*3),false,false);
                        ctx.BezierTo(new Point(48,120-i*2),new Point(57,-25+i*2),new Point(100,20+i*3),true,false);
                    }
                    dc.DrawGeometry(null,new Pen(Fill(i<10 ? sky : front),1.6),path);
                }
            }
            else if (design == 5)
            {
                dc.DrawEllipse(Fill("FFFDC7"),null,new Point(38,33),14,14);
                dc.DrawGeometry(Fill(middle),null,Geometry.Parse("M0,67 Q34,32 85,66 L100,90 H0 Z"));
                dc.DrawGeometry(Fill(front),null,Geometry.Parse("M0,96 Q45,52 100,53 V100 H0 Z"));
                for(int i=0; i<9; i++){
                    var x=36+i*8;
                    var y=78-i*3;
                    var height=10+i*3;
                    var tree = new StreamGeometry();
                    using(var ctx=tree.Open()){
                        ctx.BeginFigure(new Point(x,y-height),true,true);
                        ctx.LineTo(new Point(x+height*.25,y+4),true,false);
                        ctx.LineTo(new Point(x-height*.25,y+4),true,false);
                    }
                    dc.DrawGeometry(Fill(front),null,tree);
                }
            }
            else
            {
                dc.DrawRectangle(new LinearGradientBrush(ColorOf("CF4172"),ColorOf("602C91"),43),null,new Rect(0,0,100,100));
                for (int i=0; i<10; i++)
                    dc.DrawEllipse(null,new Pen(Fill("2AFFFFFF"),.6),new Point(95,99),54+i*4,54+i*4);
                dc.DrawGeometry(Brushes.White,null,Geometry.Parse("M50,73 C44,68 24,55 24,42 C24,27 41,22 50,35 C59,22 76,27 76,42 C76,55 56,68 50,73 Z"));
            }
        }
        var image = new DrawingImage(drawing);
        image.Freeze();
        return image;
    }

    protected override void OnRender(DrawingContext dc)
    {
        double size = Math.Min(ActualWidth, ActualHeight);
        if (size <= 0) return;
        uint hash = 0;
        foreach (char ch in System.IO.Path.GetFileName(Seed ?? "")) hash = unchecked(hash * 31 + ch);
        hash ^= hash >> 16;
        var rect = new Rect((ActualWidth-size)/2, (ActualHeight-size)/2, size, size);
        double radius = Math.Min(12,size*.14);
        dc.PushClip(new RectangleGeometry(rect,radius,radius));
        if (Source is {Width:>0,Height:>0} image && !Favorite)
        {
            var scale = Math.Max(size / image.Width, size / image.Height);
            double width = image.Width * scale, height = image.Height * scale;
            dc.DrawImage(image, new Rect((ActualWidth-width)/2,(ActualHeight-height)/2,width,height));
        }
        else dc.DrawImage(Favorite ? Sleeves[^1] : Sleeves[hash % (Sleeves.Length-1)], rect);
        dc.Pop();
    }
}
