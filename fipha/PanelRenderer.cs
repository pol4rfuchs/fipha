using System.Collections.Generic;
using System.Globalization;
using System.Net;
using System.Text;
using NowPlayingPage = fipha.NowPlayingData.NowPlayingPage;
using SensorPage = fipha.SensorData.SensorPage;

namespace fipha
{
    // Fixed, compiled markup. External values are data, never template source.
    public static class PanelRenderer
    {
        private const string MainStart = "<div class=\"main\">";
        private const string MainEnd = "</div>";
        private const string CaptionSpacer = "<div class=\"cardcaption\">&nbsp;</div>";

        private static string Encode(string value)
        {
            return WebUtility.HtmlEncode(value ?? string.Empty);
        }

        public static string RenderInit()
        {
            return MainStart +
                   "<div class=\"imgcenter\" style=\"margin-top: 20px;\"><img src=\"init.png\" /></div>" +
                   MainEnd;
        }

        public static string RenderNowPlaying(string artist, string title, string albumName,
            string seriesName, string season, string episode, string pictureUrl)
        {
            var html = new StringBuilder(MainStart).Append(CaptionSpacer);
            html.Append("<div style=\"text-align: center;\">").Append(Encode(artist)).Append("</div>");
            html.Append("<div style=\"text-align: center;font-weight: bold\">").Append(Encode(title)).Append("</div>");
            html.Append("<div style=\"text-align: center;\">").Append(Encode(albumName)).Append("</div>");

            if (!string.IsNullOrEmpty(seriesName))
            {
                html.Append("<div style=\"text-align: center;\">").Append(Encode(seriesName))
                    .Append(" S").Append(Encode(season)).Append("E").Append(Encode(episode)).Append("</div>");
            }

            if (!string.IsNullOrEmpty(pictureUrl))
            {
                html.Append("<div style=\"text-align: center;\"><img src=\"")
                    .Append(Encode(pictureUrl)).Append("\" width=\"150\" height=\"150\"/></div>");
            }

            return html.Append(MainEnd).ToString();
        }

        public static string RenderSensors(SensorPage page, int pageIndex, int chartWidth)
        {
            var html = new StringBuilder(MainStart).Append(CaptionSpacer);
            foreach (var section in page.Sections)
            {
                if (page.Sections.Count > 1)
                {
                    html.Append("<table><tbody><tr><td class=\"caption center\">")
                        .Append(Encode(section.Name)).Append("</td></tr></tbody></table>");
                }

                foreach (var sensor in section.Sensors)
                {
                    html.Append("<table><tbody><tr><td class=\"caption\">").Append(Encode(sensor.Name))
                        .Append("</td><td class=\"data right\">").Append(Encode(sensor.Value))
                        .Append("</td></tr></tbody></table>");

                    if (sensor.Chart && sensor.Points != null)
                    {
                        // Keep the legacy height attribute unchanged; the image callback
                        // supplies the chart bitmap using the existing dimensions.
                        html.Append("<table><tbody><tr><td><img src=\"")
                            .Append(Encode("chart" + pageIndex.ToString(CultureInfo.InvariantCulture) + "~" + sensor.EntityId))
                            .Append("\" width=\"").Append(chartWidth.ToString(CultureInfo.InvariantCulture))
                            .Append("\" height=\"Model.ChartImageDisplayHeight\"/></td></tr></tbody></table>");
                    }
                }
            }

            return html.Append(MainEnd).ToString();
        }

        public static string RenderCardCaption(LcdTab currentTab,
            IList<NowPlayingPage> nowPlayingPages, IList<SensorPage> sensorPages)
        {
            var tab = (int)currentTab;
            var html = new StringBuilder(MainStart);
            if (tab >= (int)LcdTab.NowPlayingPage1 && tab <= (int)LcdTab.NowPlayingPage5)
            {
                html.Append("<div class=\"cardcaption\">")
                    .Append(Encode(nowPlayingPages[tab - (int)LcdTab.NowPlayingPage1].CaptionName)).Append("</div>");
            }
            else if (tab >= (int)LcdTab.SensorPage1 && tab <= (int)LcdTab.SensorPage5)
            {
                html.Append("<div class=\"cardcaption\">")
                    .Append(Encode(sensorPages[tab - (int)LcdTab.SensorPage1].CaptionName)).Append("</div>");
            }

            return html.Append(MainEnd).ToString();
        }

        private static void MenuRow(StringBuilder html, string cssClass, string encodedText)
        {
            html.Append("<tr><td><div class=\"").Append(cssClass).Append("\">")
                .Append(encodedText).Append("</div></td></tr>");
        }

        private static string NavigationClass(LcdTab cursor, LcdTab target)
        {
            return "navigation " + (cursor == target ? "menucursor" : "");
        }

        private static string EntryClass(LcdTab currentTab, LcdTab cursor, LcdTab target)
        {
            return (currentTab == target ? "highlight" : "") + " " +
                   (cursor == target ? "menucursor" : "");
        }

        public static string RenderMenu(LcdTab currentTab, LcdPage currentPage, LcdTab cursor,
            IList<NowPlayingPage> nowPlayingPages, IList<SensorPage> sensorPages)
        {
            var html = new StringBuilder("<div class=\"menu\">");
            if (currentPage == LcdPage.HomeMenu)
            {
                html.Append("<table class=\"menu\"><tbody>");
                MenuRow(html, NavigationClass(cursor, LcdTab.NowPlayingMenu), "PLAYING &#x25b6;");
                MenuRow(html, NavigationClass(cursor, LcdTab.SensorMenu), "SENSORS &#x25b6;");
                for (int i = 0; i < 4; i++)
                    MenuRow(html, "disabled", "&nbsp;");
                html.Append("</tbody></table>");
            }
            else if (currentPage == LcdPage.NowPlayingMenu || currentPage == LcdPage.SensorMenu)
            {
                bool playing = currentPage == LcdPage.NowPlayingMenu;
                html.Append("<table class=\"menu\"><tbody>");
                MenuRow(html, NavigationClass(cursor, playing ? LcdTab.NowPlayingBack : LcdTab.SensorBack),
                    "&#x25c0; BACK");

                for (int i = 0; i < 5; i++)
                {
                    if (i < (playing ? nowPlayingPages.Count : sensorPages.Count))
                    {
                        var target = (LcdTab)((int)(playing ? LcdTab.NowPlayingPage1 : LcdTab.SensorPage1) + i);
                        var name = playing ? nowPlayingPages[i].MenuName : sensorPages[i].MenuName;
                        MenuRow(html, EntryClass(currentTab, cursor, target), Encode(name));
                    }
                    else
                    {
                        MenuRow(html, "disabled", "&nbsp;");
                    }
                }

                html.Append("</tbody></table>");
            }

            return html.Append("</div>").ToString();
        }
    }
}
