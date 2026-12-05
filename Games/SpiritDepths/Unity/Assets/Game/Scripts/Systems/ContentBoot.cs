using System;
using System.Collections.Generic;
using SpiritDepths.Core.Content;
using UnityEngine;

namespace SpiritDepths.Runtime.Systems
{
    /// <summary>
    /// Content loading for the app (DS-17): Resources "Content/&lt;name&gt;" TextAssets → <see cref="ContentLoader"/>.
    /// Never throws for bad data: errors come back as a list (GameApp shows the error screen).
    /// </summary>
    public static class ContentBoot
    {
        public const string ResourcesFolder = "Content/";

        /// <summary>Loads and validates. Success → db and an empty list; failure → null and the errors (at least one).</summary>
        public static ContentDb Load(IContentSource source, out IReadOnlyList<ContentError> errors)
        {
            if (source == null) throw new ArgumentNullException(nameof(source));
            try
            {
                ContentDb db = ContentLoader.Load(source);
                errors = Array.AsReadOnly(new ContentError[0]);
                return db;
            }
            catch (ContentException e)
            {
                errors = e.Errors;
                return null;
            }
            catch (Exception e)
            {
                // A content source failing in an unexpected way is reported the same way (no exception reaches Boot).
                errors = Array.AsReadOnly(new[] { new ContentError("content", "", e.GetType().Name + ": " + e.Message) });
                return null;
            }
        }

        /// <summary>The Resources-backed source (Data/Resources/Content/*.json, imported as TextAsset).</summary>
        public static IContentSource FromResources() => new ResourcesSource();

        private sealed class ResourcesSource : IContentSource
        {
            public string Read(string fileName)
            {
                var asset = Resources.Load<TextAsset>(ResourcesFolder + fileName);
                return asset != null ? asset.text : null;
            }
        }
    }
}
