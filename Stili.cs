using Microsoft.UI.Xaml; using Microsoft.UI.Xaml.Markup;
namespace TappeApp;
#if FINESTRE
/// <summary>
/// Su Windows App.xaml non passa dal compilatore di Microsoft (gira solo su Windows): viaggia dentro il programma e si legge all'avvio.
/// Così l'app si compila anche senza GitHub e colori e stili restano in un file solo.
/// </summary>
static class Stili
{
    public static ResourceDictionary Leggi()
    {
        using var s = typeof(Stili).Assembly.GetManifestResourceStream("App.xaml")!; var x = new StreamReader(s).ReadToEnd();
        int a = x.IndexOf("<ResourceDictionary>"), z = x.LastIndexOf("</ResourceDictionary>"); x = x[(a + "<ResourceDictionary>".Length)..z];
        x = System.Text.RegularExpressions.Regex.Replace(x, " x:(DeferLoadStrategy=\"Lazy\"|Load=\"False\")", "");  // solo per lo XAML compilato
        foreach (var (file, nome, scorta) in new[] { ("Geist", "Geist", "Segoe UI Variable Text, Segoe UI"), ("GeistMono", "Geist Mono", "Cascadia Mono, Consolas"), ("Doto", "Doto", "Cascadia Mono, Consolas") }) x = x.Replace($"/Fonts/{file}.ttf<", $"/Fonts/{file}.ttf#{nome}, {scorta}<"); // Windows vuole anche il nome del carattere
        return (ResourceDictionary)XamlReader.Load("<ResourceDictionary xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\" xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\" xmlns:controls=\"using:VideoCreatorStudio.Controls\">" + x + "</ResourceDictionary>");
    }
}

/// <summary>Dice a Windows come si creano i nostri controlli nominati in App.xaml. Per il resto rimanda a quelli di Microsoft.</summary>
public partial class App : IXamlMetadataProvider
{
    Microsoft.UI.Xaml.XamlTypeInfo.XamlControlsXamlMetaDataProvider? _loro; Microsoft.UI.Xaml.XamlTypeInfo.XamlControlsXamlMetaDataProvider Loro => _loro ??= new();
    static readonly Dictionary<string, Tipo> Nostri = new Tipo[] { new(typeof(VideoCreatorStudio.Controls.SegTrack), typeof(Microsoft.UI.Xaml.Controls.Canvas), () => new VideoCreatorStudio.Controls.SegTrack()) }.ToDictionary(t => t.FullName);
    public IXamlType GetXamlType(Type type) => Nostri.TryGetValue(type.FullName!, out var t) ? t : Loro.GetXamlType(type);
    public IXamlType GetXamlType(string fullName) => Nostri.TryGetValue(fullName, out var t) ? t : Loro.GetXamlType(fullName);
    public XmlnsDefinition[] GetXmlnsDefinitions() => Loro.GetXmlnsDefinitions();
    void InitializeComponent() { }
}

/// <summary>Un nostro controllo, o la sua base di Microsoft (senza «fa»).</summary>
sealed partial class Tipo(Type tipo, Type? padre = null, Func<object>? fa = null) : IXamlType
{
    public string FullName => tipo.FullName!; public Type UnderlyingType => tipo; public IXamlType BaseType => padre is null ? null! : new Tipo(padre); public bool IsConstructible => fa is not null; public object ActivateInstance() => fa!();
    public IXamlType BoxedType => null!; public IXamlMember ContentProperty => null!; public bool IsArray => false; public bool IsBindable => false; public bool IsCollection => false; public bool IsDictionary => false; public bool IsMarkupExtension => false;
    public IXamlType ItemType => null!; public IXamlType KeyType => null!; public void AddToMap(object i, object k, object v) => throw new NotSupportedException(); public void AddToVector(object i, object v) => throw new NotSupportedException();
    public object CreateFromString(string v) => throw new NotSupportedException(); public IXamlMember GetMember(string n) => null!; public void RunInitializer() { }
}
#endif
