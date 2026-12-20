using Avalonia.Media;

namespace GeneStories;

/// <summary>
/// A small, curated set of stroke icons (based on Lucide) used across the application.
/// Keeping them in one place lets both views and navigation items share the same geometry.
/// </summary>
public static class Icons
{
    public static Geometry Sprout { get; } = Parse(
        "M7 20h10 M10 20c5.5-2.5.8-6.4 3-10 M9.5 9.4c1.1.8 1.8 2.2 2.3 3.7-2 .4-3.5.4-4.8-.3-1.2-.6-2.3-1.9-3-4.2 2.8-.5 4.4 0 5.5.8Z M14.1 6a7 7 0 0 0-1.1 4c1.9-.1 3.3-.6 4.3-1.4 1-1 1.6-2.3 2-4.6-2.7.1-4.4.7-5.2 2Z");

    public static Geometry Dashboard { get; } = Parse(
        "M3 3h7v7H3z M14 3h7v7h-7z M14 14h7v7h-7z M3 14h7v7H3z");

    public static Geometry People { get; } = Parse(
        "M16 21v-2a4 4 0 0 0-4-4H6a4 4 0 0 0-4 4v2 M9 11a4 4 0 1 0 0-8 4 4 0 0 0 0 8Z M22 21v-2a4 4 0 0 0-3-3.87 M16 3.13a4 4 0 0 1 0 7.75");

    public static Geometry Family { get; } = Parse(
        "M19 14c1.49-1.46 3-3.21 3-5.5A5.5 5.5 0 0 0 16.5 3c-1.76 0-3 .5-4.5 2-1.5-1.5-2.74-2-4.5-2A5.5 5.5 0 0 0 2 8.5c0 2.3 1.5 4.05 3 5.5l7 7Z");

    public static Geometry Place { get; } = Parse(
        "M20 10c0 6-8 12-8 12s-8-6-8-12a8 8 0 0 1 16 0Z M12 13a3 3 0 1 0 0-6 3 3 0 0 0 0 6Z");

    public static Geometry Library { get; } = Parse(
        "M3 3h18v18H3z M9 9a2 2 0 1 0 0-4 2 2 0 0 0 0 4Z m21 15-5-5L5 21");

    public static Geometry Settings { get; } = Parse(
        "M4 21v-7 M4 10V3 M12 21v-9 M12 8V3 M20 21v-5 M20 12V3 M1 14h6 M9 8h6 M17 16h6");

    public static Geometry Wrench { get; } = Parse(
        "M14.7 6.3a1 1 0 0 0 0 1.4l1.6 1.6a1 1 0 0 0 1.4 0l3.77-3.77a6 6 0 0 1-7.94 7.94l-6.91 6.91a2.12 2.12 0 0 1-3-3l6.91-6.91a6 6 0 0 1 7.94-7.94l-3.76 3.76Z");

    public static Geometry ListFilter { get; } = Parse("M3 6h18 M7 12h14 M11 18h10");

    public static Geometry Plus { get; } = Parse("M5 12h14 M12 5v14");
    public static Geometry Search { get; } = Parse("M11 19a8 8 0 1 0 0-16 8 8 0 0 0 0 16Z M21 21l-4.3-4.3");
    public static Geometry Database { get; } = Parse(
        "M12 3c4.97 0 9 1.34 9 3s-4.03 3-9 3-9-1.34-9-3 4.03-3 9-3Z M3 6v6c0 1.66 4.03 3 9 3s9-1.34 9-3V6 M3 12v6c0 1.66 4.03 3 9 3s9-1.34 9-3v-6");
    public static Geometry Folder { get; } = Parse(
        "M4 20h16a2 2 0 0 0 2-2V8a2 2 0 0 0-2-2h-7l-2-2H4a2 2 0 0 0-2 2v12a2 2 0 0 0 2 2Z");
    public static Geometry FileText { get; } = Parse(
        "M14 2H6a2 2 0 0 0-2 2v16a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V8z M14 2v6h6 M16 13H8 M16 17H8 M10 9H8");
    public static Geometry Music { get; } = Parse(
        "M9 18V5l12-2v13 M6 21a3 3 0 1 0 0-6 3 3 0 0 0 0 6Z M18 19a3 3 0 1 0 0-6 3 3 0 0 0 0 6Z");
    public static Geometry Video { get; } = Parse("m22 8-6 4 6 4V8Z M2 6h14v12H2z");
    public static Geometry Trash { get; } = Parse(
        "M3 6h18 M8 6V4h8v2 M19 6l-1 14H6L5 6 M10 11v6 M14 11v6");
    public static Geometry Save { get; } = Parse(
        "M19 21H5a2 2 0 0 1-2-2V5a2 2 0 0 1 2-2h11l5 5v11a2 2 0 0 1-2 2Z M17 21v-8H7v8 M7 3v5h8");
    public static Geometry Close { get; } = Parse("M18 6 6 18 M6 6l12 12");
    public static Geometry Sun { get; } = Parse(
        "M12 17a5 5 0 1 0 0-10 5 5 0 0 0 0 10Z M12 1v2 M12 21v2 M4.2 4.2l1.4 1.4 M18.4 18.4l1.4 1.4 M1 12h2 M21 12h2 M4.2 19.8l1.4-1.4 M18.4 5.6l1.4-1.4");
    public static Geometry Moon { get; } = Parse(
        "M21 12.8A9 9 0 1 1 11.2 3a7 7 0 0 0 9.8 9.8Z");
    public static Geometry Edit { get; } = Parse(
        "M17 3a2.85 2.83 0 1 1 4 4L7.5 20.5 2 22l1.5-5.5Z");
    public static Geometry Check { get; } = Parse("M20 6 9 17l-5-5");
    public static Geometry ChevronRight { get; } = Parse("m9 18 6-6-6-6");
    public static Geometry ArrowLeft { get; } = Parse("m12 19-7-7 7-7 M19 12H5");
    public static Geometry Map { get; } = Parse(
        "M3 6l6-3 6 3 6-3v15l-6 3-6-3-6 3z M9 3v15 M15 6v15");
    public static Geometry Home { get; } = Parse(
        "m3 9 9-7 9 7v11a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2z M9 22V12h6v10");
    public static Geometry User { get; } = Parse(
        "M19 21v-2a4 4 0 0 0-4-4H9a4 4 0 0 0-4 4v2 M12 11a4 4 0 1 0 0-8 4 4 0 0 0 0 8Z");
    public static Geometry Heart { get; } = Family;
    public static Geometry Link { get; } = Parse(
        "M10 13a5 5 0 0 0 7.54.54l3-3a5 5 0 0 0-7.07-7.07l-1.72 1.71 M14 11a5 5 0 0 0-7.54-.54l-3 3a5 5 0 0 0 7.07 7.07l1.71-1.71");
    public static Geometry External { get; } = Parse(
        "M15 3h6v6 M10 14 21 3 M18 13v6a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2V8a2 2 0 0 1 2-2h6");
    public static Geometry Warning { get; } = Parse(
        "m21.73 18-8-14a2 2 0 0 0-3.48 0l-8 14A2 2 0 0 0 4 21h16a2 2 0 0 0 1.73-3Z M12 9v4 M12 17h.01");
    public static Geometry Info { get; } = Parse(
        "M12 22a10 10 0 1 0 0-20 10 10 0 0 0 0 20Z M12 16v-4 M12 8h.01");
    public static Geometry Sparkles { get; } = Parse(
        "m12 3-1.9 5.8a2 2 0 0 1-1.3 1.3L3 12l5.8 1.9a2 2 0 0 1 1.3 1.3L12 21l1.9-5.8a2 2 0 0 1 1.3-1.3L21 12l-5.8-1.9a2 2 0 0 1-1.3-1.3Z M5 3v4 M3 5h4");
    public static Geometry Archive { get; } = Parse("M21 8v13H3V8 M1 3h22v5H1z M10 12h4");
    public static Geometry Calendar { get; } = Parse("M8 2v4 M16 2v4 M3 10h18 M3 4h18v18H3z");
    public static Geometry Camera { get; } = Parse(
        "M14.5 4h-5L7 7H4a2 2 0 0 0-2 2v9a2 2 0 0 0 2 2h16a2 2 0 0 0 2-2V9a2 2 0 0 0-2-2h-3l-2.5-3Z M12 17a4 4 0 1 0 0-8 4 4 0 0 0 0 8Z");
    public static Geometry Book { get; } = Parse(
        "M4 19.5A2.5 2.5 0 0 1 6.5 17H20 M6.5 2H20v20H6.5A2.5 2.5 0 0 1 4 19.5v-15A2.5 2.5 0 0 1 6.5 2Z");
    public static Geometry Minimize { get; } = Parse("M5 12h14");
    public static Geometry Maximize { get; } = Parse("M4 4h16v16H4z");
    public static Geometry Restore { get; } = Parse("M8 3H5a2 2 0 0 0-2 2v3 M21 8V5a2 2 0 0 0-2-2h-3 M3 16v3a2 2 0 0 0 2 2h3 M16 21h3a2 2 0 0 0 2-2v-3");
    public static Geometry Refresh { get; } = Parse(
        "M21 12a9 9 0 0 1-9 9 9.75 9.75 0 0 1-6.74-2.74L3 16 M3 21v-5h5 M3 12a9 9 0 0 1 9-9 9.75 9.75 0 0 1 6.74 2.74L21 8 M21 3v5h-5");
    public static Geometry Eye { get; } = Parse(
        "M2 12s3.5-7 10-7 10 7 10 7-3.5 7-10 7-10-7-10-7Z M12 15a3 3 0 1 0 0-6 3 3 0 0 0 0 6Z");

    private static Geometry Parse(string data) => StreamGeometry.Parse(data);
}
