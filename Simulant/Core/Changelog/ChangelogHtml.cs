using System;
using System.Collections.Generic;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;

namespace Simulant.Core.Changelog
{
    /// <summary>更新說明網頁的顏色（CSS 色碼）。這個檔案不能引用 WinForms，所以用字串（繁中服分支新增，版本更新說明）。</summary>
    internal sealed class ChangelogStyle
    {
        internal string Background, Text, Muted, Accent, Code;

        /// <summary>外掛介面的配色（WorkbenchTheme 的 Canvas、Text、Muted、Accent、Field）。</summary>
        internal static ChangelogStyle Default { get; } = new ChangelogStyle
        {
            Background = "#0f141e",
            Text = "#eaf0f8",
            Muted = "#a1b2c6",
            Accent = "#75b2ff",
            Code = "#1e2837"
        };
    }

    /// <summary>
    /// 更新紀錄的 Markdown 轉成網頁（繁中服分支新增，版本更新說明）。只支援 docs/更新紀錄.md 用到的寫法：
    /// <c>###</c>／<c>####</c> 標題、<c>-</c> 清單（每 2 格縮排一層）、清單項目底下縮排的段落、<c>**粗體**</c>、<c>`程式碼`</c>、<c>[文字](連結)</c>。
    /// 其他文字照原樣（HTML 特殊字元跳脫），一行一個段落。
    /// </summary>
    internal static class ChangelogHtml
    {
        /// <summary>相對連結（docs 裡的 .md 檔）改成 GitHub 上發布分支的同一個檔案。</summary>
        internal const string DocsBaseUrl = "https://github.com/lancepokaiwang/Simulant/blob/tc-main/docs/";

        private static readonly Regex ListItem = new Regex(@"^( *)- (.*)$", RegexOptions.CultureInvariant);
        private static readonly Regex CodeSpan = new Regex("`([^`]*)`", RegexOptions.CultureInvariant);
        private static readonly Regex Bold = new Regex(@"\*\*(.+?)\*\*", RegexOptions.CultureInvariant);
        private static readonly Regex Link = new Regex(@"\[([^\]]+)\]\(([^)\s]+)\)", RegexOptions.CultureInvariant);

        internal static string ResolveLink(string target)
        {
            if (string.IsNullOrEmpty(target))
                return string.Empty;
            return target.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                   target.StartsWith("https://", StringComparison.OrdinalIgnoreCase)
                ? target
                : DocsBaseUrl + target;
        }

        internal static string ToHtmlFragment(string markdown)
        {
            var html = new StringBuilder();
            // 還開著的清單層級（每一層有一個還沒關的 <li>）。
            var open = new Stack<int>();

            void CloseTo(Func<int, bool> keep)
            {
                while (open.Count != 0 && !keep(open.Peek()))
                {
                    open.Pop();
                    html.Append("</li></ul>\n");
                }
            }

            void CloseAll() => CloseTo(_ => false);

            foreach (var raw in (markdown ?? string.Empty).Replace("\r\n", "\n").Split('\n'))
            {
                var line = raw.TrimEnd();
                if (line.Length == 0)
                    continue; // 空行不結束清單。

                var item = ListItem.Match(line);
                if (item.Success)
                {
                    var level = item.Groups[1].Value.Length / 2;
                    CloseTo(top => top <= level);
                    if (open.Count != 0 && open.Peek() == level)
                        html.Append("</li>\n<li>");
                    else
                    {
                        html.Append("<ul><li>");
                        open.Push(level);
                    }
                    html.Append(Inline(item.Groups[2].Value));
                    continue;
                }

                var indent = line.Length - line.TrimStart(' ').Length;
                var text = line.Trim();
                if (indent > 0 && open.Count != 0)
                {
                    // 清單項目底下縮排的段落：放進內容縮排（層級 × 2 + 2）不超過這一行縮排的最深那一項。
                    CloseTo(top => top * 2 + 2 <= indent);
                    if (open.Count != 0)
                    {
                        html.Append("<p>").Append(Inline(text)).Append("</p>");
                        continue;
                    }
                }

                CloseAll();
                if (indent == 0 && text.StartsWith("#### ", StringComparison.Ordinal))
                    html.Append("<h4>").Append(Inline(text.Substring(5).Trim())).Append("</h4>\n");
                else if (indent == 0 && text.StartsWith("### ", StringComparison.Ordinal))
                    html.Append("<h3>").Append(Inline(text.Substring(4).Trim())).Append("</h3>\n");
                else
                    html.Append("<p>").Append(Inline(text)).Append("</p>\n");
            }

            CloseAll();
            return html.ToString();
        }

        internal static string ToPage(string title, string markdown, ChangelogStyle style)
        {
            style = style ?? ChangelogStyle.Default;
            var css =
                "body{margin:14px 18px;background:" + style.Background + ";color:" + style.Text +
                ";font-family:\"Microsoft JhengHei UI\",\"Microsoft JhengHei\",sans-serif;font-size:14px;line-height:1.6;}" +
                "h3{font-size:16px;margin:16px 0 6px;color:" + style.Accent + ";}" +
                "h4{font-size:15px;margin:12px 0 4px;color:" + style.Muted + ";}" +
                "ul{margin:2px 0;padding-left:22px;}li{margin:2px 0;}p{margin:4px 0;}li p{color:" + style.Muted + ";}" +
                "code{background:" + style.Code + ";padding:0 4px;border-radius:3px;font-family:Consolas,monospace;}" +
                "a{color:" + style.Accent + ";}strong{color:#ffffff;}";
            return "<!DOCTYPE html>\n<html><head>\n<meta charset=\"utf-8\">\n" +
                   "<meta http-equiv=\"X-UA-Compatible\" content=\"IE=edge\">\n" +
                   "<title>" + Escape(title) + "</title>\n<style>" + css + "</style>\n</head><body>\n" +
                   ToHtmlFragment(markdown) + "</body></html>";
        }

        private static string Inline(string text)
        {
            var html = new StringBuilder();
            var last = 0;
            foreach (Match code in CodeSpan.Matches(text))
            {
                html.Append(Format(text.Substring(last, code.Index - last)));
                html.Append("<code>").Append(Escape(code.Groups[1].Value)).Append("</code>");
                last = code.Index + code.Length;
            }
            html.Append(Format(text.Substring(last)));
            return html.ToString();
        }

        // 程式碼以外的文字：先跳脫，再轉粗體與連結。
        private static string Format(string text)
        {
            var html = Bold.Replace(Escape(text), "<strong>$1</strong>");
            return Link.Replace(html, match =>
                "<a href=\"" + Escape(ResolveLink(WebUtility.HtmlDecode(match.Groups[2].Value))) + "\">" + match.Groups[1].Value + "</a>");
        }

        private static string Escape(string text)
            => (text ?? string.Empty).Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\"", "&quot;");
    }
}
