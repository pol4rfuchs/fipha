using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using fipha;
using NowPlayingPage = fipha.NowPlayingData.NowPlayingPage;
using SensorPage = fipha.SensorData.SensorPage;
using Section = fipha.SensorData.Section;
using Sensor = fipha.SensorData.Sensor;

internal static class PanelRendererSmoke
{
    private static int checks;

    private static void Equal(string expected, string actual, string label)
    {
        if (expected != actual)
            throw new InvalidOperationException(label + ": unexpected HTML");
        checks++;
    }

    private static void Check(bool condition, string label)
    {
        if (!condition)
            throw new InvalidOperationException(label);
        checks++;
    }

    private static int Count(string html, string element)
    {
        return html.Split(new[] { element }, StringSplitOptions.None).Length - 1;
    }

    private static void Contains(string html, string expected, string label)
    {
        Check(html.Contains(expected), label);
    }

    private static int Main()
    {
        try
        {
            var playing = new List<NowPlayingPage>
            {
                new NowPlayingPage { MenuName = "PC & TV", CaptionName = "Playing <PC>" },
                new NowPlayingPage { MenuName = "Radio", CaptionName = "Radio" }
            };
            var cpu = new Sensor
            {
                Name = "CPU <temp>", Value = "40 & rising", EntityId = "sensor.cpu",
                Chart = true, Points = new[] { new PointF(1, 2) }
            };
            var plain = new Sensor
            {
                Name = null, Value = "10", EntityId = "sensor.plain", Chart = false,
                Points = new[] { new PointF(1, 2) }
            };
            var missingChart = new Sensor
            {
                Name = "Missing chart", Value = null, EntityId = "sensor.missing",
                Chart = true, Points = null
            };
            var page = new SensorPage
            {
                MenuName = "PC sensors", CaptionName = "Sensors & history",
                Sections = new List<Section>
                {
                    new Section { Name = "CPU & GPU", Sensors = new List<Sensor> { cpu, plain } },
                    new Section { Name = "Other", Sensors = new List<Sensor> { missingChart } }
                }
            };
            var sensors = new List<SensorPage> { page };

            Equal("<div class=\"main\"><div class=\"imgcenter\" style=\"margin-top: 20px;\"><img src=\"init.png\" /></div></div>",
                PanelRenderer.RenderInit(), "startup and layout");

            var now = PanelRenderer.RenderNowPlaying("A & B", "<Title>", "Album", "Show", "2", "7",
                "https://example.invalid/a?x=1&y=\"two\"");
            Equal("<div class=\"main\"><div class=\"cardcaption\">&nbsp;</div>" +
                "<div style=\"text-align: center;\">A &amp; B</div>" +
                "<div style=\"text-align: center;font-weight: bold\">&lt;Title&gt;</div>" +
                "<div style=\"text-align: center;\">Album</div>" +
                "<div style=\"text-align: center;\">Show S2E7</div>" +
                "<div style=\"text-align: center;\"><img src=\"https://example.invalid/a?x=1&amp;y=&quot;two&quot;\" width=\"150\" height=\"150\"/></div></div>",
                now, "now playing, series, image and escaping");

            now = PanelRenderer.RenderNowPlaying(null, "@(1+1)", "", null, null, null, null);
            Contains(now, "@(1+1)", "external text is not compiled");
            Check(!now.Contains("<img"), "absent optional image");
            Check(!now.Contains(" S"), "absent optional series");

            Equal("<div class=\"main\"><div class=\"cardcaption\">Playing &lt;PC&gt;</div></div>",
                PanelRenderer.RenderCardCaption(LcdTab.NowPlayingPage1, playing, sensors), "media caption");
            Equal("<div class=\"main\"><div class=\"cardcaption\">Sensors &amp; history</div></div>",
                PanelRenderer.RenderCardCaption(LcdTab.SensorPage1, playing, sensors), "sensor caption");
            Equal("<div class=\"main\"></div>",
                PanelRenderer.RenderCardCaption(LcdTab.None, playing, sensors), "empty caption");

            var html = PanelRenderer.RenderSensors(page, 0, 286);
            Contains(html, "<td class=\"caption center\">CPU &amp; GPU</td>", "section header");
            Contains(html, "<td class=\"caption\">CPU &lt;temp&gt;</td><td class=\"data right\">40 &amp; rising</td>",
                "escaped sensor name and value");
            Contains(html, "src=\"chart0~sensor.cpu\" width=\"286\" height=\"Model.ChartImageDisplayHeight\"",
                "legacy chart markup");
            Check(Count(html, "<img ") == 1, "only available, enabled chart rendered");
            Check(Count(html, "caption center") == 2, "multiple section headings");
            var single = new SensorPage { Sections = new List<Section> { page.Sections[0] } };
            Check(!PanelRenderer.RenderSensors(single, 1, 286).Contains("caption center"), "single section heading hidden");

            html = PanelRenderer.RenderMenu(LcdTab.None, LcdPage.HomeMenu, LcdTab.SensorMenu, playing, sensors);
            Check(Count(html, "<tr>") == 6, "home menu six rows");
            Contains(html, "navigation menucursor\">SENSORS &#x25b6;", "home cursor");
            Check(Count(html, "class=\"disabled\"") == 4, "home disabled rows");

            html = PanelRenderer.RenderMenu(LcdTab.NowPlayingPage1, LcdPage.NowPlayingMenu,
                LcdTab.NowPlayingPage2, playing, sensors);
            Check(Count(html, "<tr>") == 6, "media menu six rows");
            Contains(html, "highlight \">PC &amp; TV", "media selection");
            Contains(html, " menucursor\">Radio", "media cursor");
            Check(Count(html, "class=\"disabled\"") == 3, "unused media rows");

            html = PanelRenderer.RenderMenu(LcdTab.SensorPage1, LcdPage.SensorMenu, LcdTab.SensorPage1, playing, sensors);
            Contains(html, "highlight menucursor\">PC sensors", "sensor selection and cursor");
            Check(Count(html, "class=\"disabled\"") == 4, "unused sensor rows");
            Check(Count(html, "<tr>") == 6, "sensor menu six rows");
            Equal("<div class=\"menu\"></div>",
                PanelRenderer.RenderMenu(LcdTab.None, LcdPage.Collapsed, LcdTab.None, playing, sensors), "collapsed menu");

            Check(!typeof(PanelRenderer).Assembly.GetReferencedAssemblies().Any(a =>
                a.Name == "RazorEngine" || a.Name == "System.Web.Razor"), "no Razor assembly references");

            Console.WriteLine("PASS: " + checks + " panel renderer checks");
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex);
            return 1;
        }
    }
}
