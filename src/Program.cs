using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Windows.Forms;
using System.Xml;

[assembly: System.Reflection.AssemblyTitle("DOCX Compressor")]
[assembly: System.Reflection.AssemblyDescription("Local, offline DOCX image compressor")]
[assembly: System.Reflection.AssemblyProduct("DOCX Compressor")]
[assembly: System.Reflection.AssemblyCompany("DOCX Compressor")]
[assembly: System.Reflection.AssemblyVersion("0.1.1.0")]
[assembly: System.Reflection.AssemblyFileVersion("0.1.1.0")]
[assembly: System.Reflection.AssemblyInformationalVersion("0.1.1-preview")]

internal static class Program
{
    const int MaxWidth = 640;
    const long JpegQuality = 60L;
    const long MaxImageBytes = 50L * 1024 * 1024;
    const long MaxPixels = 60000000;
    const string RelNS = "http://schemas.openxmlformats.org/package/2006/relationships";
    const string TypesNS = "http://schemas.openxmlformats.org/package/2006/content-types";

    [STAThread]
    static int Main(string[] args)
    {
        // Noninteractive entry point for end-to-end tests (same compression engine).
        if (args.Length != 0)
        {
            if (args.Length != 2 || args[0] != "--compress") return 2;
            try { Compress(args[1], null); return 0; }
            catch (Exception) { return 1; }
        }
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        string input;
        using (var picker = new OpenFileDialog())
        {
            picker.Title = "Виберіть документ Word для стискання";
            picker.Filter = "Документи Word (*.docx)|*.docx";
            picker.CheckFileExists = true;
            picker.Multiselect = false;
            picker.RestoreDirectory = true;
            if (picker.ShowDialog() != DialogResult.OK) return 0;
            input = picker.FileName;
        }
        try
        {
            long before = new FileInfo(input).Length;
            Result result;
            using (var form = new ProgressForm())
            {
                result = form.Run(input);
            }
            long after = new FileInfo(result.Path).Length;
            double savings = before > 0 ? (1.0 - (double)after / before) * 100.0 : 0;
            string message = "Готово! Оригінал не змінено.\n\n" +
                "Збережено:\n" + result.Path + "\n\n" +
                "Було: " + SizeText(before) + "\n" +
                "Стало: " + SizeText(after) + "\n" +
                "Зменшення: " + savings.ToString("0.0") + "%\n" +
                "Стиснуто зображень: " + result.Changed + " із " + result.Candidates;
            if (result.Skipped > 0) message += "\nПропущено для безпеки або через помилку декодування: " + result.Skipped;
            if (after >= before) message += "\n\nЗагальний розмір документа не зменшився.";
            MessageBox.Show(message, "DOCX Compressor", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show("Не вдалося обробити документ.\nОригінал не змінено.\n\n" +
                ex.Message, "DOCX Compressor", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return 1;
        }
        return 0;
    }

    static string SizeText(long n)
    {
        return n.ToString("N0") + " байт (" + (n / 1048576.0).ToString("0.00") + " МіБ)";
    }

    sealed class ProgressForm : Form
    {
        readonly Label label;
        readonly ProgressBar bar;
        readonly BackgroundWorker worker;
        string input;
        Exception error;
        Result result;
        bool finished;

        public ProgressForm()
        {
            Text = "DOCX Compressor — стискання";
            ClientSize = new Size(445, 100);
            AutoScaleMode = AutoScaleMode.Font;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterScreen;
            MaximizeBox = false; MinimizeBox = false; ControlBox = false;
            Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            label = new Label { Left = 16, Top = 17, Width = 413, Height = 24, Text = "Підготовка документа..." };
            bar = new ProgressBar { Left = 16, Top = 48, Width = 413, Height = 25, Minimum = 0, Maximum = 100 };
            Controls.Add(label); Controls.Add(bar);
            worker = new BackgroundWorker { WorkerReportsProgress = true };
            worker.DoWork += delegate(object sender, DoWorkEventArgs e)
            {
                e.Result = Compress(input, delegate(int completed, int total, string caption)
                {
                    int value = total == 0 ? 0 : Math.Min(100, (int)(100L * completed / total));
                    worker.ReportProgress(value, caption);
                });
            };
            worker.ProgressChanged += delegate(object sender, ProgressChangedEventArgs e)
            { label.Text = (string)e.UserState; bar.Value = e.ProgressPercentage; };
            worker.RunWorkerCompleted += delegate(object sender, RunWorkerCompletedEventArgs e)
            {
                error = e.Error;
                if (error == null) result = (Result)e.Result;
                finished = true;
                Close();
            };
            Shown += delegate { worker.RunWorkerAsync(); };
            FormClosing += delegate(object sender, FormClosingEventArgs e)
            { if (!finished && e.CloseReason == CloseReason.UserClosing) e.Cancel = true; };
        }

        public Result Run(string file)
        {
            input = file;
            ShowDialog();
            if (error != null) throw error;
            if (result == null) throw new InvalidOperationException("Обробку перервано.");
            return result;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && worker != null) worker.Dispose();
            base.Dispose(disposing);
        }
    }

    internal sealed class Result
    {
        public string Path;
        public int Candidates, Changed, Skipped;
    }

    static bool IsImage(string name)
    {
        if (!name.StartsWith("word/media/", StringComparison.OrdinalIgnoreCase)) return false;
        if (name.Substring("word/media/".Length).IndexOf('/') >= 0) return false;
        string ext = Path.GetExtension(name).ToLowerInvariant();
        return ext == ".png" || ext == ".jpg" || ext == ".jpeg";
    }

    internal static Result Compress(string input, Action<int, int, string> progress)
    {
        if (!String.Equals(Path.GetExtension(input), ".docx", StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Потрібен файл із розширенням .docx.");
        string directory = Path.GetDirectoryName(Path.GetFullPath(input));
        string baseName = Path.GetFileNameWithoutExtension(input);
        string temporary = Path.Combine(directory, ".docx-compressor-" + Guid.NewGuid().ToString("N") + ".tmp");
        var result = new Result();
        bool tempCreated = false;
        try
        {
            using (var sourceFile = new FileStream(input, FileMode.Open, FileAccess.Read, FileShare.Read))
            using (var source = new ZipArchive(sourceFile, ZipArchiveMode.Read))
            {
                var reserved = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (var entry in source.Entries)
                {
                    if (!reserved.Add(PartKey(entry.FullName)))
                        throw new InvalidDataException("Документ має повторювані назви внутрішніх файлів.");
                    if (entry.FullName.StartsWith("_xmlsignatures/", StringComparison.OrdinalIgnoreCase))
                        throw new InvalidDataException("Документ містить цифровий підпис. Стискання може його пошкодити.");
                }
                if (source.GetEntry("[Content_Types].xml") == null || source.GetEntry("word/document.xml") == null)
                    throw new InvalidDataException("Файл не є звичайним документом Word DOCX.");

                // Reject package signatures even when their parts use a nonstandard folder.
                var rootRels = source.GetEntry("_rels/.rels");
                if (rootRels != null)
                {
                    foreach (XmlElement rel in LoadXml(rootRels).GetElementsByTagName("Relationship", RelNS))
                        if (rel.GetAttribute("Type").IndexOf("/digital-signature/", StringComparison.OrdinalIgnoreCase) >= 0)
                            throw new InvalidDataException("Документ містить цифровий підпис.");
                }

                var renamed = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                var jpegParts = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                result.Candidates = source.Entries.Count(e => IsImage(e.FullName));
                var metadata = source.Entries.Where(e => e.FullName == "[Content_Types].xml" ||
                    e.FullName.EndsWith(".rels", StringComparison.OrdinalIgnoreCase)).ToList();

                using (var tempFile = new FileStream(temporary, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None))
                {
                    tempCreated = true;
                    using (var dest = new ZipArchive(tempFile, ZipArchiveMode.Create))
                    {
                        int processed = 0;
                        int total = source.Entries.Count;
                        foreach (var entry in source.Entries)
                        {
                            if (metadata.Contains(entry)) continue;
                            if (progress != null) progress(processed, total, "Обробка: " + processed + " / " + total);
                            byte[] jpeg = null;
                            if (IsImage(entry.FullName))
                            {
                                try
                                {
                                    if (entry.Length > MaxImageBytes) result.Skipped++;
                                    else
                                    {
                                        jpeg = MakeJpeg(entry);
                                        if (jpeg == null) result.Skipped++;
                                    }
                                }
                                catch (ArgumentException) { result.Skipped++; }
                                catch (System.Runtime.InteropServices.ExternalException) { result.Skipped++; }
                            }
                            if (jpeg != null && jpeg.LongLength < entry.Length)
                            {
                                string newName = entry.FullName;
                                if (!String.Equals(Path.GetExtension(newName), ".jpg", StringComparison.OrdinalIgnoreCase))
                                {
                                    string stem = newName.Substring(0, newName.Length - Path.GetExtension(newName).Length);
                                    newName = stem + ".jpg";
                                    int suffix = 1;
                                    while (!reserved.Add(PartKey(newName))) newName = stem + "_compressed" + (suffix++) + ".jpg";
                                    renamed.Add(PartKey(entry.FullName), newName);
                                }
                                jpegParts.Add(PartKey(newName));
                                WriteBytes(dest, entry, newName, jpeg);
                                result.Changed++;
                            }
                            else CopyEntry(dest, entry);
                            processed++;
                        }

                        foreach (var entry in metadata)
                        {
                            if (progress != null) progress(processed, total, "Оновлення структури документа...");
                            XmlDocument document = null;
                            if (entry.FullName == "[Content_Types].xml" && jpegParts.Count > 0)
                                document = UpdateTypes(entry, renamed, jpegParts);
                            else if (entry.FullName.EndsWith(".rels", StringComparison.OrdinalIgnoreCase) && renamed.Count > 0)
                                document = UpdateRelationships(entry, renamed);
                            if (document == null) CopyEntry(dest, entry);
                            else
                            {
                                var output = NewEntry(dest, entry, entry.FullName);
                                using (var stream = output.Open()) document.Save(stream);
                            }
                            processed++;
                        }
                        if (progress != null) progress(total, total, "Збереження копії документа...");
                    }
                }
            }

            // Never overwrite either the input or an earlier output.
            for (int i = 0; ; i++)
            {
                string suffix = i == 0 ? "_ultra" : "_ultra_" + i;
                string candidate = Path.Combine(directory, baseName + suffix + ".docx");
                if (File.Exists(candidate) || Directory.Exists(candidate)) continue;
                try { File.Move(temporary, candidate); result.Path = candidate; break; }
                catch (IOException) { if (File.Exists(candidate) || Directory.Exists(candidate)) continue; throw; }
            }
            return result;
        }
        finally
        {
            if (tempCreated && File.Exists(temporary))
            {
                try { File.Delete(temporary); } catch (IOException) {} catch (UnauthorizedAccessException) {}
            }
        }
    }

    static byte[] MakeJpeg(ZipArchiveEntry entry)
    {
        using (var original = new MemoryStream())
        {
            using (var stream = entry.Open()) stream.CopyTo(original);
            original.Position = 0;
            using (var image = Image.FromStream(original, false, true))
            {
                if ((long)image.Width * image.Height > MaxPixels) return null;
                // Preserve images whose EXIF orientation might be interpreted differently by Word.
                if (image.PropertyIdList.Contains(0x0112))
                {
                    byte[] orientation = image.GetPropertyItem(0x0112).Value;
                    if (orientation.Length < 2 || (orientation[0] != 1 || orientation[1] != 0)) return null;
                }
                double scale = image.Width > MaxWidth ? (double)MaxWidth / image.Width : 1.0;
                int w = Math.Max(1, (int)Math.Round(image.Width * scale));
                int h = Math.Max(1, (int)Math.Round(image.Height * scale));
                using (var bitmap = new Bitmap(w, h, PixelFormat.Format24bppRgb))
                using (var graphics = Graphics.FromImage(bitmap))
                using (var output = new MemoryStream())
                using (var parameters = new EncoderParameters(1))
                {
                    graphics.Clear(Color.White);
                    graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    graphics.DrawImage(image, 0, 0, w, h);
                    var codec = ImageCodecInfo.GetImageEncoders().First(c => c.MimeType == "image/jpeg");
                    parameters.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, JpegQuality);
                    bitmap.Save(output, codec, parameters);
                    return output.ToArray();
                }
            }
        }
    }

    static ZipArchiveEntry NewEntry(ZipArchive dest, ZipArchiveEntry old, string name)
    {
        var entry = dest.CreateEntry(name, CompressionLevel.Optimal);
        entry.LastWriteTime = old.LastWriteTime;
        return entry;
    }

    static void CopyEntry(ZipArchive dest, ZipArchiveEntry old)
    {
        var entry = NewEntry(dest, old, old.FullName);
        using (var input = old.Open())
        using (var output = entry.Open()) input.CopyTo(output);
    }

    static void WriteBytes(ZipArchive dest, ZipArchiveEntry old, string name, byte[] data)
    {
        var entry = NewEntry(dest, old, name);
        using (var output = entry.Open()) output.Write(data, 0, data.Length);
    }

    static XmlDocument LoadXml(ZipArchiveEntry entry)
    {
        var doc = new XmlDocument { PreserveWhitespace = true, XmlResolver = null };
        var settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null };
        using (var stream = entry.Open())
        using (var reader = XmlReader.Create(stream, settings)) doc.Load(reader);
        return doc;
    }

    // A relationship's target is relative to the part owning the .rels file.
    static string RelationshipFolder(string name)
    {
        if (name == "_rels/.rels") return "";
        int mark = name.LastIndexOf("/_rels/", StringComparison.Ordinal);
        return mark < 0 ? null : name.Substring(0, mark + 1);
    }

    static string PartKey(string name)
    { return Uri.UnescapeDataString(name); }

    static string PartUri(string name)
    { return String.Join("/", name.Split('/').Select(seg => Uri.EscapeDataString(PartKey(seg))).ToArray()); }

    static string ResolvePart(string folder, string target)
    {
        Uri baseUri = new Uri("https://docx.invalid/" + PartUri(folder));
        Uri resolved;
        if (!Uri.TryCreate(baseUri, target, out resolved) ||
            resolved.Scheme != "https" || resolved.Host != "docx.invalid" ||
            resolved.Query.Length != 0 || resolved.Fragment.Length != 0) return null;
        return Uri.UnescapeDataString(resolved.AbsolutePath.TrimStart('/'));
    }

    static XmlDocument UpdateRelationships(ZipArchiveEntry entry, Dictionary<string, string> renamed)
    {
        string folder = RelationshipFolder(entry.FullName);
        if (folder == null) return null;
        var doc = LoadXml(entry);
        bool changed = false;
        foreach (XmlElement rel in doc.GetElementsByTagName("Relationship", RelNS))
        {
            if (String.Equals(rel.GetAttribute("TargetMode"), "External", StringComparison.OrdinalIgnoreCase)) continue;
            string target = rel.GetAttribute("Target");
            string part = ResolvePart(folder, target);
            string replacement;
            if (part == null || !renamed.TryGetValue(part, out replacement)) continue;
            // New image remains in the same package directory.
            int lastSlash = target.LastIndexOf('/');
            string prefix = lastSlash < 0 ? "" : target.Substring(0, lastSlash + 1);
            string fileName = replacement.Substring(replacement.LastIndexOf('/') + 1);
            rel.SetAttribute("Target", prefix + Uri.EscapeDataString(PartKey(fileName)));
            changed = true;
        }
        return changed ? doc : null;
    }

    static XmlDocument UpdateTypes(ZipArchiveEntry entry, Dictionary<string, string> renamed, HashSet<string> jpegParts)
    {
        var doc = LoadXml(entry);
        var root = doc.DocumentElement;
        if (root == null || root.LocalName != "Types" || root.NamespaceURI != TypesNS)
            throw new InvalidDataException("Некоректний [Content_Types].xml.");
        bool changed = false, jpgFound = false, jpgCorrect = false;
        var overrides = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (XmlElement node in doc.GetElementsByTagName("Default", TypesNS))
        {
            if (!String.Equals(node.GetAttribute("Extension"), "jpg", StringComparison.OrdinalIgnoreCase)) continue;
            jpgFound = true;
            jpgCorrect = node.GetAttribute("ContentType") == "image/jpeg";
        }
        foreach (XmlElement node in doc.GetElementsByTagName("Override", TypesNS))
        {
            string part = Uri.UnescapeDataString(node.GetAttribute("PartName").TrimStart('/'));
            string replacement;
            if (renamed.TryGetValue(part, out replacement))
            {
                part = PartKey(replacement);
                node.SetAttribute("PartName", "/" + PartUri(replacement));
                changed = true;
            }
            overrides.Add(part);
            if (jpegParts.Contains(part) && node.GetAttribute("ContentType") != "image/jpeg")
            { node.SetAttribute("ContentType", "image/jpeg"); changed = true; }
        }
        if (!jpgFound)
        {
            var node = doc.CreateElement("Default", TypesNS);
            node.SetAttribute("Extension", "jpg");
            node.SetAttribute("ContentType", "image/jpeg");
            // OPC's content-type table: Defaults before Overrides.
            var firstOverride = root.ChildNodes.OfType<XmlElement>().FirstOrDefault(e => e.LocalName == "Override");
            if (firstOverride == null) root.AppendChild(node); else root.InsertBefore(node, firstOverride);
            jpgCorrect = true; changed = true;
        }
        if (!jpgCorrect)
        {
            foreach (string part in jpegParts)
            {
                if (overrides.Contains(part)) continue;
                var node = doc.CreateElement("Override", TypesNS);
                node.SetAttribute("PartName", "/" + String.Join("/", part.Split('/').Select(Uri.EscapeDataString).ToArray()));
                node.SetAttribute("ContentType", "image/jpeg");
                root.AppendChild(node); changed = true;
            }
        }
        return changed ? doc : null;
    }
}
