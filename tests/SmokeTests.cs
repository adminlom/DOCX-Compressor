using System;
using System.IO;
using System.IO.Compression;
using System.Drawing;
using System.Drawing.Imaging;
using System.Linq;
using System.Text;
using System.Xml;
using System.Security.Cryptography;
using System.Diagnostics;

internal static class SmokeTests
{
    const string Relationships = "http://schemas.openxmlformats.org/package/2006/relationships";
    const string Types = "http://schemas.openxmlformats.org/package/2006/content-types";
    const string DocumentNs = "http://schemas.openxmlformats.org/wordprocessingml/2006/main";
    const string OfficeRel = "http://schemas.openxmlformats.org/officeDocument/2006/relationships/";
    static int assertions;

    static int Main(string[] args)
    {
        string root = Path.Combine(Path.GetTempPath(), "docx-compressor-test-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            TestImages(root);
            TestNoImages(root);
            TestInvalid(root);
            TestSigned(root);
            if (args.Length == 2 && args[0] == "--published")
                TestPublished(root, Path.GetFullPath(args[1]));
            else if (args.Length != 0)
                throw new ArgumentException("Usage: SmokeTests [--published path-to-exe]");
            Check(Directory.GetFiles(root, ".docx-compressor-*.tmp").Length == 0, "No leaked temporary archives");
            Console.WriteLine("PASS: " + assertions + " assertions.");
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex);
            return 1;
        }
        finally { Directory.Delete(root, true); }
    }

    static void Check(bool condition, string name)
    {
        if (!condition) throw new Exception("FAIL: " + name);
        assertions++;
        Console.WriteLine("PASS: " + name);
    }

    static byte[] GenerateImage(int w, int h, ImageFormat format, bool transparent)
    {
        using (var image = new Bitmap(w, h, PixelFormat.Format32bppArgb))
        using (var stream = new MemoryStream())
        {
            var rand = new Random(1234);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    image.SetPixel(x, y, transparent && x < w / 4
                        ? Color.Transparent : Color.FromArgb(255, rand.Next(256), rand.Next(256), rand.Next(256)));
            image.Save(stream, format);
            return stream.ToArray();
        }
    }

    static string DocumentXml(bool images)
    {
        var text = "<w:document xmlns:w='" + DocumentNs + "' xmlns:r='" + OfficeRel.TrimEnd('/') +
            "' xmlns:wp='http://schemas.openxmlformats.org/drawingml/2006/wordprocessingDrawing' xmlns:a='http://schemas.openxmlformats.org/drawingml/2006/main' xmlns:pic='http://schemas.openxmlformats.org/drawingml/2006/picture'><w:body><w:p><w:r><w:t>DOCX test — українська</w:t></w:r></w:p>";
        if (images)
            for (int i = 1; i <= 4; i++)
                text += "<w:p><w:r><w:drawing><wp:inline distT='0' distB='0' distL='0' distR='0'><wp:extent cx='3000000' cy='2250000'/><wp:docPr id='" + i + "' name='Image " + i + "'/><a:graphic><a:graphicData uri='http://schemas.openxmlformats.org/drawingml/2006/picture'><pic:pic><pic:nvPicPr><pic:cNvPr id='0' name='Image " + i + "'/><pic:cNvPicPr/></pic:nvPicPr><pic:blipFill><a:blip r:embed='rId" + i + "'/><a:stretch><a:fillRect/></a:stretch></pic:blipFill><pic:spPr><a:xfrm><a:off x='0' y='0'/><a:ext cx='3000000' cy='2250000'/></a:xfrm><a:prstGeom prst='rect'><a:avLst/></a:prstGeom></pic:spPr></pic:pic></a:graphicData></a:graphic></wp:inline></w:drawing></w:r></w:p>";
        return text + "<w:sectPr/></w:body></w:document>";
    }

    static void Package(string path, bool images, bool signed)
    {
        using (var z = new ZipArchive(File.Create(path), ZipArchiveMode.Create))
        {
            string typeXml = "<Types xmlns='" + Types + "'><Default Extension='rels' ContentType='application/vnd.openxmlformats-package.relationships+xml'/><Default Extension='xml' ContentType='application/xml'/>";
            if (images) typeXml += "<Default Extension='png' ContentType='image/png'/><Default Extension='jpeg' ContentType='image/jpeg'/><Default Extension='jpg' ContentType='image/jpeg'/><Override PartName='/word/media/picture.png' ContentType='image/png'/>";
            Text(z, "[Content_Types].xml", typeXml + "<Override PartName='/word/document.xml' ContentType='application/vnd.openxmlformats-officedocument.wordprocessingml.document.main+xml'/></Types>");
            string sig = signed ? "<Relationship Id='sig' Type='http://schemas.openxmlformats.org/package/2006/relationships/digital-signature/origin' Target='other/origin.sigs'/>" : "";
            Text(z, "_rels/.rels", "<Relationships xmlns='" + Relationships + "'><Relationship Id='rId1' Type='" + OfficeRel + "officeDocument' Target='word/document.xml'/>" + sig + "</Relationships>");
            Text(z, "word/document.xml", DocumentXml(images));
            if (images)
            {
                string rels = "<Relationships xmlns='" + Relationships + "'>";
                string[] names = { "picture.png", "picture.jpg", "tiny.png", "photo.jpeg" };
                for (int i = 0; i < names.Length; i++)
                    rels += "<Relationship Id='rId" + (i+1) + "' Type='" + OfficeRel + "image' Target='media/" + names[i] + "'/>";
                rels += "<Relationship Id='external' Type='" + OfficeRel + "image' Target='https://example.invalid/photo.jpeg' TargetMode='External'/></Relationships>";
                Text(z, "word/_rels/document.xml.rels", rels);
                Bytes(z, "word/media/picture.png", GenerateImage(1200, 900, ImageFormat.Png, true));
                Bytes(z, "word/media/picture.jpg", GenerateImage(20, 20, ImageFormat.Jpeg, false));
                Bytes(z, "word/media/tiny.png", GenerateImage(1, 1, ImageFormat.Png, false));
                Bytes(z, "word/media/photo.jpeg", GenerateImage(1300, 900, ImageFormat.Jpeg, false));
                Text(z, "word/charts/_rels/chart1.xml.rels", "<Relationships xmlns='" + Relationships + "'><Relationship Id='rId1' Type='" + OfficeRel + "image' Target='../media/picture.png'/></Relationships>");
                Text(z, "word/charts/chart1.xml", "<test/>");
            }
        }
    }

    static void Text(ZipArchive z, string name, string text) { Bytes(z, name, Encoding.UTF8.GetBytes(text)); }
    static void Bytes(ZipArchive z, string name, byte[] bytes)
    { using (var stream = z.CreateEntry(name).Open()) stream.Write(bytes, 0, bytes.Length); }
    static byte[] Read(ZipArchive z, string name)
    {
        var entry = z.GetEntry(name);
        if (entry == null) throw new Exception("Missing ZIP entry: " + name);
        using (var stream = entry.Open())
        using (var m = new MemoryStream()) { stream.CopyTo(m); return m.ToArray(); }
    }
    static XmlDocument Xml(ZipArchive z, string name)
    {
        var doc = new XmlDocument { XmlResolver = null };
        doc.LoadXml(Encoding.UTF8.GetString(Read(z, name)).TrimStart('\uFEFF'));
        return doc;
    }
    static string Hash(string path)
    { using (var sha = SHA256.Create()) using (var f = File.OpenRead(path)) return Convert.ToBase64String(sha.ComputeHash(f)); }

    static void TestImages(string root)
    {
        string input = Path.Combine(root, "Документ з фото.docx");
        Package(input, true, false);
        string originalHash = Hash(input);
        var r = Program.Compress(input, null);
        Check(r.Changed >= 2, "Large PNG and JPEG compressed");
        Check(r.Candidates == 4, "Four supported image candidates");
        Check(Hash(input) == originalHash, "Input SHA-256 unchanged");
        Check(r.Path.EndsWith("_ultra.docx"), "Output naming");
        Check(new FileInfo(r.Path).Length < new FileInfo(input).Length, "Document size reduced");
        using (var a = ZipFile.OpenRead(input))
        using (var b = ZipFile.OpenRead(r.Path))
        {
            Check(Read(a, "word/document.xml").SequenceEqual(Read(b, "word/document.xml")), "Word XML (text and drawing layout) byte-identical");
            Check(Read(a, "word/media/tiny.png").SequenceEqual(Read(b, "word/media/tiny.png")), "Tiny PNG retained");
            Check(b.GetEntry("word/media/picture.jpg") != null && b.GetEntry("word/media/picture_compressed1.jpg") != null, "JPEG name collision handled");
            Check(b.GetEntry("word/media/picture.png") == null, "Old PNG replaced");
            Check(b.GetEntry("word/media/photo.jpg") != null && b.GetEntry("word/media/photo.jpeg") == null, "JPEG extension normalized");
            using (var m = new MemoryStream(Read(b, "word/media/picture_compressed1.jpg")))
            using (var img = new Bitmap(m))
            {
                Check(img.Width == 640 && img.Height == 480, "Width and aspect ratio");
                Color c = img.GetPixel(20, 100);
                Check(c.R > 240 && c.G > 240 && c.B > 240, "Transparency becomes white");
            }
            var rels = Xml(b, "word/_rels/document.xml.rels");
            var ns = new XmlNamespaceManager(rels.NameTable); ns.AddNamespace("r", Relationships);
            Check(rels.SelectSingleNode("//r:Relationship[@Id='rId1']/@Target", ns).Value == "media/picture_compressed1.jpg", "Root image relationship updated");
            Check(rels.SelectSingleNode("//r:Relationship[@Id='rId4']/@Target", ns).Value == "media/photo.jpg", "JPEG relationship updated");
            Check(rels.SelectSingleNode("//r:Relationship[@Id='external']/@Target", ns).Value == "https://example.invalid/photo.jpeg", "External relationship unchanged");
            var nested = Xml(b, "word/charts/_rels/chart1.xml.rels");
            Check(((XmlElement)nested.GetElementsByTagName("Relationship", Relationships)[0]).GetAttribute("Target") == "../media/picture_compressed1.jpg", "Nested relative relationship updated");
            var types = Xml(b, "[Content_Types].xml");
            Check(types.GetElementsByTagName("Override", Types).Cast<XmlElement>().Any(e => e.GetAttribute("PartName") == "/word/media/picture_compressed1.jpg" && e.GetAttribute("ContentType") == "image/jpeg"), "Content type override updated");
        }
        string firstHash = Hash(r.Path);
        var repeat = Program.Compress(input, null);
        Check(repeat.Path.EndsWith("_ultra_1.docx"), "Repeat output uses unique name");
        Check(Hash(r.Path) == firstHash, "Earlier output unchanged");
    }

    static int RunPublished(string exe, string document, string workingDir)
    {
        var info = new ProcessStartInfo(exe) { UseShellExecute = false, WorkingDirectory = workingDir };
        info.ArgumentList.Add("--compress");
        info.ArgumentList.Add(document);
        // Launch by absolute path and point DOTNET_ROOT overrides to a nonexistent directory.
        string missingRoot = Path.Combine(workingDir, "missing-dotnet");
        info.Environment["DOTNET_ROOT"] = missingRoot;
        info.Environment["DOTNET_ROOT_X64"] = missingRoot;
        info.Environment["DOTNET_ROOT_X86"] = missingRoot;
        info.Environment["DOTNET_ROOT(x86)"] = missingRoot;
        info.Environment["DOTNET_MULTILEVEL_LOOKUP"] = "0";
        info.Environment["DOTNET_BUNDLE_EXTRACT_BASE_DIR"] = Path.Combine(workingDir, "bundle-cache");
        using (var process = Process.Start(info))
        {
            if (process == null) throw new Exception("Could not start the published EXE");
            if (!process.WaitForExit(120000))
            {
                process.Kill();
                process.WaitForExit();
                throw new Exception("Published EXE timed out");
            }
            return process.ExitCode;
        }
    }

    static void TestPublished(string root, string exe)
    {
        // Copy the exact distributable EXE to an otherwise empty folder.
        string folder = Path.Combine(root, "published-only");
        Directory.CreateDirectory(folder);
        string isolated = Path.Combine(folder, "DocxCompressor.exe");
        File.Copy(exe, isolated);
        string input = Path.Combine(root, "Автономний тест.docx");
        Package(input, true, false);
        string hash = Hash(input);
        Check(RunPublished(isolated, input, folder) == 0, "Standalone EXE compresses DOCX");
        string output = Path.Combine(root, "Автономний тест_ultra.docx");
        Check(File.Exists(output), "Standalone EXE creates output");
        Check(Hash(input) == hash, "Standalone EXE preserves original SHA-256");
        Check(new FileInfo(output).Length < new FileInfo(input).Length, "Standalone EXE reduces file size");
        using (var a = ZipFile.OpenRead(input))
        using (var b = ZipFile.OpenRead(output))
        {
            Check(Read(a, "word/document.xml").SequenceEqual(Read(b, "word/document.xml")), "Standalone EXE preserves document XML");
            using (var m = new MemoryStream(Read(b, "word/media/picture_compressed1.jpg")))
            using (var image = new Bitmap(m))
                Check(image.Width == 640 && image.Height == 480, "Standalone EXE image dimensions");
        }
        string invalid = Path.Combine(root, "invalid-published.docx");
        File.WriteAllText(invalid, "not a ZIP");
        Check(RunPublished(isolated, invalid, folder) == 1, "Standalone EXE rejects invalid input");
        Check(!File.Exists(Path.Combine(root, "invalid-published_ultra.docx")), "Standalone EXE leaves no invalid output");
    }

    static void TestNoImages(string root)
    {
        string path = Path.Combine(root, "empty.docx");
        Package(path, false, false);
        var r = Program.Compress(path, null);
        Check(r.Candidates == 0 && r.Changed == 0 && File.Exists(r.Path), "Document without pictures");
    }
    static void TestInvalid(string root)
    {
        string path = Path.Combine(root, "invalid.docx");
        File.WriteAllText(path, "not a ZIP");
        bool rejected = false;
        try { Program.Compress(path, null); } catch (InvalidDataException) { rejected = true; }
        Check(rejected && !File.Exists(Path.Combine(root, "invalid_ultra.docx")), "Invalid DOCX rejected without output");
    }
    static void TestSigned(string root)
    {
        string path = Path.Combine(root, "signed.docx");
        Package(path, false, true);
        bool rejected = false;
        try { Program.Compress(path, null); } catch (InvalidDataException) { rejected = true; }
        Check(rejected && !File.Exists(Path.Combine(root, "signed_ultra.docx")), "Package signature detected");
    }
}
