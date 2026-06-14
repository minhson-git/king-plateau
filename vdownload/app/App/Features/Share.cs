using HtmlAgilityPack;
using IOCore.Network;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using YoutubeDLSharp;

namespace IOApp.Features;

internal class Share
{
    public static async Task<bool> CheckForYtDlpUpdate(string ytDlpPath)
    {
        try
        {
            var tempYtDlpInstance = new YoutubeDL() { YoutubeDLPath = ytDlpPath };

            var resp = await NetUtils.Client.GetAsync("https://github.com/yt-dlp/yt-dlp/releases/latest", HttpCompletionOption.ResponseHeadersRead);
            var latestVersion = resp.RequestMessage?.RequestUri?.AbsoluteUri.Split('/').LastOrDefault(string.Empty);

            return tempYtDlpInstance.Version != latestVersion;
        }
        catch
        {
            return false;
        }
    }

    //

    public static async Task<bool> IsFileUrl(string url)
    {
        if (string.IsNullOrWhiteSpace(url))
            return false;

        try
        {
            if (Uri.IsWellFormedUriString(url, UriKind.Absolute))
            {
                var resp = await NetUtils.Client.GetAsync(url, HttpCompletionOption.ResponseHeadersRead);
                return NetUtils.IsLikelyBinaryFile(resp.Content.Headers.ContentType?.ToString(), resp.Content.Headers.ContentDisposition?.ToString());
            }
            else
            {
                if (File.Exists(url))
                    return true;

                if (Directory.Exists(url))
                    return false;

                return !string.IsNullOrEmpty(Path.GetExtension(Path.GetFileName(url)));
            }
        }
        catch
        {
            return false;
        }
    }

    //

    public static async Task<List<string>?> GetFileUrlsInDirectoryUrl(string url)
    {
        if (string.IsNullOrWhiteSpace(url))
            return null;

        if (!url.EndsWith('/'))
            url += "/";

        var resp = await NetUtils.Client.GetAsync(url, HttpCompletionOption.ResponseContentRead);

        var doc = new HtmlDocument();
        doc.LoadHtml(await resp.Content.ReadAsStringAsync());

        var links = doc.DocumentNode.SelectNodes("//a[@href]");

        if (links == null || links.Count == 0)
            return null;

        var fileUrls = new List<string>();

        foreach (var link in links)
        {
            var href = link.GetAttributeValue("href", string.Empty);
            var completeLink = new Uri(new Uri(url), href).AbsoluteUri;

            if (await IsFileUrl(completeLink))
                fileUrls.Add(completeLink);
        }

        return fileUrls;
    }
}