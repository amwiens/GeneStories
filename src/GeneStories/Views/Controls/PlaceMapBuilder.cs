using System;
using System.Collections.Generic;
using System.Linq;
using Mapsui;
using Mapsui.Layers;
using Mapsui.Projections;
using Mapsui.Styles;
using Mapsui.Tiling;
using Mapsui.Tiling.Layers;
using Mapsui.UI.Avalonia;

namespace GeneStories.Views.Controls;

public static class PlaceMapBuilder
{
    private const string UserAgent = "GeneStories/1.0 (Avalonia desktop genealogy app)";

    public static void Update(MapControl mapControl, IEnumerable<PlaceMapPoint> points, bool fitToPoints)
    {
        var map = mapControl.Map;
        EnsureBaseMap(map);

        var list = points
            .Where(p => p.Latitude is >= -90 and <= 90 && p.Longitude is >= -180 and <= 180)
            .ToList();

        var pinLayer = map.Layers.OfType<MemoryLayer>().FirstOrDefault(l => l.Name == "Pins");
        if (pinLayer is null)
        {
            pinLayer = new MemoryLayer("Pins");
            map.Layers.Add(pinLayer);
        }

        pinLayer.Features = list.Select(CreateFeature).ToArray();
        pinLayer.Style = null;

        if (list.Count == 0)
        {
            var min = ToWorld(-20, -35);
            var max = ToWorld(45, 60);
            map.Navigator.ZoomToBox(new MRect(min.X, min.Y, max.X, max.Y), MBoxFit.Fit);
        }
        else if (list.Count == 1)
        {
            var p = list[0];
            var center = ToWorld(p.Longitude, p.Latitude);
            var resolution = map.Navigator.Resolutions.Count > 13
                ? map.Navigator.Resolutions[13]
                : 19.1;
            map.Navigator.CenterOnAndZoomTo(center, resolution);
        }
        else if (fitToPoints)
        {
            var coords = list.Select(p => ToWorld(p.Longitude, p.Latitude)).ToList();
            var minX = coords.Min(c => c.X);
            var maxX = coords.Max(c => c.X);
            var minY = coords.Min(c => c.Y);
            var maxY = coords.Max(c => c.Y);

            var padX = Math.Max((maxX - minX) * 0.2, 1000);
            var padY = Math.Max((maxY - minY) * 0.2, 1000);
            map.Navigator.ZoomToBox(new MRect(minX - padX, minY - padY, maxX + padX, maxY + padY), MBoxFit.Fit);
        }

        map.Refresh();
        mapControl.ForceUpdate();
    }

    private static void EnsureBaseMap(Map map)
    {
        map.CRS = "EPSG:3857";

        if (map.Layers.Any(l => l.Name == "OpenStreetMap"))
            return;

        map.Layers.Add(OpenStreetMap.CreateTileLayer(UserAgent));
    }

    private static MPoint ToWorld(double longitude, double latitude)
    {
        var (x, y) = SphericalMercator.FromLonLat(longitude, latitude);
        return new MPoint(x, y);
    }

    private static IFeature CreateFeature(PlaceMapPoint point)
    {
        var world = ToWorld(point.Longitude, point.Latitude);
        var feature = new PointFeature(world);
        feature["name"] = point.Label;
        feature.Styles.Add(new SymbolStyle
        {
            SymbolScale = point.IsPrimary ? 0.9 : 0.55,
            Fill = new Brush(point.IsPrimary ? Color.FromArgb(255, 201, 164, 92) : Color.FromArgb(255, 127, 200, 163)),
            Outline = new Pen(Color.FromArgb(255, 45, 45, 45), 2),
            SymbolType = SymbolType.Ellipse,
            Opacity = point.IsPrimary ? 1f : 0.95f,
        });

        if (point.IsPrimary)
        {
            feature.Styles.Add(new LabelStyle
            {
                Text = point.Label,
                ForeColor = Color.FromArgb(230, 35, 35, 35),
                BackColor = new Brush(Color.FromArgb(200, 255, 255, 255)),
                Halo = new Pen(Color.FromArgb(180, 255, 255, 255), 2),
                Offset = new Offset(0, -24),
                Font = new Font { Size = 12 },
                MaxWidth = 14,
                LineHeight = 1.1,
            });
        }

        return feature;
    }
}

public sealed record PlaceMapPoint(double Latitude, double Longitude, string Label, bool IsPrimary);
