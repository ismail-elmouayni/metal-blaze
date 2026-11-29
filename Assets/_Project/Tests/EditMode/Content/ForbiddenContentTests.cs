using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;

namespace MetalSlugX.Tests.EditMode.Content
{
    /// <summary>AC-24: original IP only. Deny-list is assembled from fragments so this file never matches itself.</summary>
    public sealed class ForbiddenContentTests
    {
        private static readonly string[] ScannedExtensions = { ".cs", ".asset", ".prefab", ".unity", ".md", ".inputactions" };
        private static readonly string[] Roots = { "Assets/_Project", "Assets/ThirdParty", "docs" };
        private const long MaxScanBytes = 8L * 1024 * 1024;

        private static readonly Regex DocMetaReference = new Regex(
            @"never|no third-party|TODO\(|https?://|guards it|AC-24", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        private static string ProjectRoot => Path.GetFullPath(Path.Combine(Application.dataPath, ".."));

        // Franchise title (with a separator), publisher, original character and faction names.
        private static Regex[] BuildDenyList()
        {
            string[] patterns =
            {
                "metal" + @"[ \-_]+" + "slug",                // franchise title (MetalSlugX identifier has no separator and is allowed)
                @"\b" + "S" + "N" + "K" + @"\b",              // publisher
                @"\b" + "Play" + "more" + @"\b",
                "Marco" + @"\s+" + "Rossi",
                "Tarma" + @"\s+" + "Roving",
                "Eri" + @"\s+" + "Kasamoto",
                "Fio" + @"\s+" + "Germi",
                "Allen" + @"\s+" + "O.?Neil",
                "General" + @"\s+" + "Morden",
                "Rebel" + @"\s+" + "Army",
                "Regular" + @"\s+" + "Army",
            };
            var result = new Regex[patterns.Length];
            for (int i = 0; i < patterns.Length; i++)
                result[i] = new Regex(patterns[i], RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
            return result;
        }

        private static IEnumerable<string> EnumerateFiles()
        {
            foreach (var root in Roots)
            {
                var abs = Path.Combine(ProjectRoot, root);
                if (!Directory.Exists(abs)) continue;
                foreach (var f in Directory.EnumerateFiles(abs, "*", SearchOption.AllDirectories))
                    yield return f;
            }
        }

        [Test]
        public void ProjectFiles_ContainNoForbiddenNames()
        {
            var deny = BuildDenyList();
            var offenders = new StringBuilder();
            int scanned = 0;

            foreach (var file in EnumerateFiles())
            {
                var rel = file.Substring(ProjectRoot.Length + 1).Replace('\\', '/');
                var name = Path.GetFileName(file);

                foreach (var rx in deny)
                    if (rx.IsMatch(name))
                        offenders.AppendLine($"file name: {rel}  (/{rx}/)");

                var ext = Path.GetExtension(file).ToLowerInvariant();
                if (Array.IndexOf(ScannedExtensions, ext) < 0) continue;
                if (new FileInfo(file).Length > MaxScanBytes) continue;

                scanned++;
                bool isDoc = rel.StartsWith("docs/", StringComparison.Ordinal);
                var lines = File.ReadAllLines(file);
                for (int i = 0; i < lines.Length; i++)
                {
                    // Design docs may name the franchise only to prohibit it, in research links or in open TODOs.
                    if (isDoc && DocMetaReference.IsMatch(lines[i])) continue;
                    foreach (var rx in deny)
                    {
                        var m = rx.Match(lines[i]);
                        if (m.Success)
                            offenders.AppendLine($"{rel}:{i + 1}  \"{m.Value}\"");
                    }
                }
            }

            Assert.That(scanned, Is.GreaterThan(0), "no files scanned - roots missing?");
            Assert.That(offenders.ToString(), Is.Empty, "forbidden names found:\n" + offenders);
        }

        [Test]
        public void ThirdPartyPacks_HaveLicenseFile_AndLedgerEntry()
        {
            var thirdParty = Path.Combine(ProjectRoot, "Assets/ThirdParty");
            if (!Directory.Exists(thirdParty)) Assert.Ignore("no Assets/ThirdParty folder");

            var ledgerPath = Path.Combine(ProjectRoot, "docs/ThirdPartyAssets.md");
            Assert.That(File.Exists(ledgerPath), "docs/ThirdPartyAssets.md missing");
            var ledger = File.ReadAllText(ledgerPath);

            var problems = new StringBuilder();
            foreach (var dir in Directory.GetDirectories(thirdParty))
            {
                var pack = Path.GetFileName(dir);
                bool hasLicense = false;
                foreach (var f in Directory.EnumerateFiles(dir, "*", SearchOption.AllDirectories))
                {
                    var n = Path.GetFileName(f);
                    if ((n.IndexOf("licen", StringComparison.OrdinalIgnoreCase) >= 0 ||
                         n.StartsWith("OFL", StringComparison.OrdinalIgnoreCase) ||
                         n.StartsWith("COPYING", StringComparison.OrdinalIgnoreCase)) &&
                        !n.EndsWith(".meta", StringComparison.OrdinalIgnoreCase))
                    { hasLicense = true; break; }
                }
                if (!hasLicense) problems.AppendLine($"{pack}: no LICENSE file");
                if (ledger.IndexOf("Assets/ThirdParty/" + pack, StringComparison.OrdinalIgnoreCase) < 0)
                    problems.AppendLine($"{pack}: no entry in docs/ThirdPartyAssets.md");
            }
            Assert.That(problems.ToString(), Is.Empty, problems.ToString());
        }
    }
}
