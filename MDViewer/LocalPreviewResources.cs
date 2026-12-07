using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net;
using HtmlAgilityPack;

namespace it.carpanese.utilities.MDViewer
{
    internal sealed class LocalPreviewResources
    {
        internal const string ImageUrlPrefix = "https://mdviewer.invalid/local-image/";

        private static readonly Dictionary<string, string> _imageTypes =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                [".avif"] = "image/avif",
                [".bmp"] = "image/bmp",
                [".gif"] = "image/gif",
                [".ico"] = "image/x-icon",
                [".jpeg"] = "image/jpeg",
                [".jpg"] = "image/jpeg",
                [".png"] = "image/png",
                [".svg"] = "image/svg+xml",
                [".webp"] = "image/webp"
            };

        private readonly Uri _documentUri;
        private readonly string _token;
        private readonly Dictionary<string, Uri> _links = new Dictionary<string, Uri>();
        private readonly Dictionary<string, Uri> _images = new Dictionary<string, Uri>();

        internal string DocumentPath { get; }

        internal LocalPreviewResources(string documentPath, string token)
        {
            DocumentPath = documentPath;
            // An explicit file URI preserves percent escapes and fragments in relative Markdown URLs.
            _documentUri = new Uri(new Uri(Path.GetFullPath(documentPath)).AbsoluteUri);
            _token = token;
        }

        internal string Rewrite(string html)
        {
            var document = new HtmlDocument();
            document.LoadHtml(html);
            var nodes = document.DocumentNode.SelectNodes("//a[@href] | //img[@src]");
            if (nodes == null)
                return html;

            foreach (var node in nodes)
            {
                bool isImage = node.Name == "img";
                string attribute = isImage ? "src" : "href";
                string value = HtmlEntity.DeEntitize(node.GetAttributeValue(attribute, string.Empty)).Trim();
                if (!TryResolveLocalUri(value, out var uri))
                    continue;

                if (isImage)
                {
                    if (!TryGetImageType(uri.LocalPath, out _))
                        continue;

                    string imageUrl = ImageUrlPrefix + _token + "/" + _images.Count.ToString(CultureInfo.InvariantCulture);
                    _images.Add(imageUrl, uri);
                    node.SetAttributeValue("src", imageUrl + uri.Fragment);
                }
                else
                {
                    string linkId = _token + "/" + _links.Count.ToString(CultureInfo.InvariantCulture);
                    _links.Add(linkId, uri);
                    node.SetAttributeValue("data-mdviewer-link", linkId);
                    node.SetAttributeValue("href", WebUtility.HtmlEncode(uri.AbsoluteUri));
                }
            }

            return document.DocumentNode.InnerHtml;
        }

        private bool TryResolveLocalUri(string value, out Uri uri)
        {
            uri = null;
            if (value.Length == 0 || value[0] == '#' || value[0] == '?' ||
                value.StartsWith("//", StringComparison.Ordinal))
                return false;

            return Uri.TryCreate(_documentUri, value, out uri) && uri.IsFile &&
                (!uri.IsUnc || string.Equals(uri.Host, _documentUri.Host, StringComparison.OrdinalIgnoreCase));
        }

        internal bool TryGetLink(string linkId, out Uri uri)
        {
            return _links.TryGetValue(linkId, out uri);
        }

        internal bool TryGetImage(string url, out Uri uri)
        {
            return _images.TryGetValue(url, out uri);
        }

        internal static bool TryGetImageType(string path, out string contentType)
        {
            contentType = null;
            // Windows accepts characters in URI paths that cannot occur in a file name.
            return path.IndexOfAny(Path.GetInvalidPathChars()) < 0 &&
                _imageTypes.TryGetValue(Path.GetExtension(path), out contentType);
        }
    }
}
