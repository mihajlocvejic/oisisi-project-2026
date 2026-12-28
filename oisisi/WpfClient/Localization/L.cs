using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Markup;

namespace WpfClient.Localization;

// Changes only UI strings. CSV formats and existing domain values remain unchanged.
public static class L
{
    // DataGridColumn does not participate in the visual tree's dynamic resource updates.
    public static TranslationSource Strings { get; } = new();
    public static string Language { get; private set; } = "sr";
    public static CultureInfo DisplayCulture =>
        CultureInfo.GetCultureInfo(Language == "en" ? "en-GB" : "sr-Latn-RS");
    public static XmlLanguage DateLanguage => XmlLanguage.GetLanguage(DisplayCulture.IetfLanguageTag);

    private static ResourceDictionary Load(string language) => new()
    {
        Source = new Uri($"/WpfClient;component/Localization/Strings.{language}.xaml", UriKind.Relative)
    };

    private static ResourceDictionary? _fallback;

    public static void SetLanguage(string language)
    {
        if (language is not ("sr" or "en"))
            throw new ArgumentException("Unsupported language.", nameof(language));

        var resource = Load(language);
        var dictionaries = Application.Current.Resources.MergedDictionaries;
        for (int i = dictionaries.Count - 1; i >= 0; i--)
            if (dictionaries[i].Source?.OriginalString.Contains("Localization/Strings.") == true)
                dictionaries.RemoveAt(i);
        dictionaries.Add(resource);
        Language = language;
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(language == "en" ? "en-GB" : "sr-Latn-RS");
        _fallback = resource;
        Strings.Refresh();
    }

    public static string Get(string key, params object[] arguments)
    {
        var value = Application.Current?.TryFindResource(key) as string
            ?? (_fallback ??= Load(Language))[key] as string
            ?? throw new InvalidOperationException($"Missing translation: {key}");
        return arguments.Length == 0 ? value : string.Format(DisplayCulture, value, arguments);
    }

    public static string VisitorError(string error) => error switch
    {
        "Proverite podatke posetioca." => Get("InvalidVisitor"),
        "Posetilac sa tim brojem clanske karte vec postoji." => Get("DuplicateVisitor"),
        "Posetilac nije pronaden ili je promenjen broj clanske karte." => Get("VisitorIdentityError"),
        "Sva polja adrese su obavezna i ne smeju sadrzati | ili novi red." => Get("InvalidAddress"),
        _ => Get("VisitorSaveFailed")
    };

    public static string PublisherError(string error) => error switch
    {
        "Izabrani autor nije izdavao knjige kod ovog izdavaca." => Get("ChiefIneligible"),
        "Sef izdavaca mora imati najmanje 5 godina iskustva." => Get("ChiefExperience"),
        "Sef izdavaca nije sacuvan." => Get("ChiefSaveFailed"),
        _ => Get("ChiefSaveFailed")
    };
}


// Explicit binding source for nonvisual objects such as DataGridColumn.
public sealed class TranslationSource : INotifyPropertyChanged
{
    public string this[string key] => L.Get(key);
    public event PropertyChangedEventHandler? PropertyChanged;
    internal void Refresh() => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs("Item[]"));
}
