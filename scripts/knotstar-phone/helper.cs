// The phone helper. Mods can't go online, so this does it for the phone apps: it asks e621 for a page of posts, gets the
// pictures and turns videos into frames the phone can draw. It talks to e621.net and nobody else, and sends the search and
// nothing about you or your PC. Everything it gets is deleted when it closes.
//
// The mod writes ask.txt, the helper answers with page.txt, full.txt, video.txt and the picture files (.px: plain pixels).
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace PhoneArt {
    // What never shows up, whatever the settings say. Not a setting on purpose.
    public static class Never {
        static readonly Regex Tag = new Regex(@"^((young|cub|loli|lolicon|shota|shotacon)(_.*)?|toddler|toddlercon|baby|babyfur|infant|child|children|preteen|tween|underage|minor|teenager|adolescent|aged_down|aged_up|age_regression)$");
        public static bool Has(string tag) { return Tag.IsMatch(tag.ToLowerInvariant().TrimStart('-', '~')); }
        public static bool Any(IEnumerable<string> tags) { foreach (string t in tags) if (Has(t)) return true; return false; }
    }

    public class Post {
        public int Id, Score, Width, Height; public string Rating, Artist, Thumb, Picture, Video; public double Length; public bool Sound;
        public static string Str(IDictionary d, string k) { return d != null && d.Contains(k) ? d[k] as string : null; }
        public static IDictionary Sub(IDictionary d, string k) { return d != null && d.Contains(k) ? d[k] as IDictionary : null; }
        public static double Num(IDictionary d, string k) { return d != null && d.Contains(k) && d[k] != null ? Convert.ToDouble(d[k]) : 0; }
        // null for anything that can't or mustn't be shown.
        public static Post Read(IDictionary d, string rating, bool video) {
            Post p = new Post(); p.Id = (int)Num(d, "id"); p.Rating = Str(d, "rating") ?? "e";
            if (p.Id <= 0 || "sqe".IndexOf(p.Rating, StringComparison.Ordinal) < 0 || "sqe".IndexOf(p.Rating, StringComparison.Ordinal) > "sqe".IndexOf(rating, StringComparison.Ordinal)) return null;
            List<string> all = new List<string>(), artists = new List<string>(); object tags = d.Contains("tags") ? d["tags"] : null; IDictionary groups = tags as IDictionary;
            if (groups != null) { foreach (DictionaryEntry g in groups) { IEnumerable l = g.Value as IEnumerable; if (l == null) return null; foreach (object t in l) { all.Add(t.ToString()); if ((string)g.Key == "artist") artists.Add(t.ToString()); } } }
            else { IEnumerable l = tags as IEnumerable; if (l == null || tags is string) return null; foreach (object t in l) all.Add(t.ToString()); }
            if (all.Count == 0 || Never.Any(all)) return null;       // no tags means nobody has checked it yet
            foreach (string skip in new[] { "sound_warning", "epilepsy_warning", "conditional_dnp", "unknown_artist" }) artists.Remove(skip);
            for (int i = 0; i < artists.Count; i++) artists[i] = artists[i].Replace("_(artist)", "").Replace('_', ' ');
            p.Artist = artists.Count == 0 ? "" : string.Join(", ", artists.GetRange(0, Math.Min(3, artists.Count)).ToArray());
            p.Score = (int)Num(Sub(Sub(d, "stats"), "score"), "total");
            IDictionary f = Sub(d, "files"), o = Sub(f, "original"), s = Sub(f, "sample"); p.Width = (int)Num(o, "width"); p.Height = (int)Num(o, "height"); p.Length = Num(Sub(f, "meta"), "duration");
            p.Thumb = Str(Sub(f, "preview"), "jpg"); p.Picture = Str(s, "jpg") ?? Str(o, "url"); p.Sound = !all.Contains("no_sound") && (all.Contains("sound") || !video);
            if (video) { IDictionary v = Sub(f, "video"); IDictionary small = Sub(Sub(v, "samples"), "480p"), whole = Sub(Sub(v, "variants"), "mp4"); p.Video = Str(small, "url") ?? Str(whole, "url"); if (p.Video == null) return null; }
            return p.Thumb == null || p.Picture == null ? null : p;
        }
    }

    public static class Search {
        // What to ask e621 for, or null when it's something we never show.
        public static string Build(string typed, string rating, string sort, bool video) {
            List<string> q = new List<string>();
            foreach (string raw in (typed ?? "").ToLowerInvariant().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries)) {
                string t = Regex.Replace(raw, @"[^a-z0-9_:()~*/.,<>=!'&+-]", ""); if (t.Length == 0 || t == "(" || t == ")" || t.Contains("rating:") || t.Contains("order:") || t.Contains("type:") || t.Contains("status:") || t.Contains("limit:")) continue;
                if (Never.Has(t)) { if (t[0] == '-') continue; return null; }
                if (q.Count < 30) q.Add(t);
            }
            if (rating == "s") q.Add("rating:s"); else if (rating == "q") q.Add("-rating:e");
            q.Add(video ? "type:webm" : "-animated"); q.Add("-young"); q.Add("-aged_up"); q.Add("-aged_down");
            if (sort == "hot") q.Add("order:hot"); else if (sort == "top") q.Add("order:score");
            return string.Join(" ", q.ToArray());
        }
    }

    public static class Net {
        public static string Offline;           // our tests read from a folder instead
        static readonly object gate = new object(); static DateTime last = DateTime.MinValue;
        public static byte[] Get(string url, int most) {
            Uri u = new Uri(url); if (u.Scheme != "https" || (u.Host != "e621.net" && u.Host != "static1.e621.net")) throw new InvalidOperationException("not e621: " + u.Host);
            if (Offline != null) { string f = Path.Combine(Offline, Path.GetFileName(u.AbsolutePath)); if (u.AbsolutePath == "/posts.json") File.AppendAllText(Path.Combine(Offline, "asked.log"), Uri.UnescapeDataString(u.Query) + "\n"); return File.ReadAllBytes(f); }
            if (u.Host == "e621.net") lock (gate) { double wait = 1.1 - (DateTime.UtcNow - last).TotalSeconds; if (wait > 0) Thread.Sleep((int)(wait * 1000)); last = DateTime.UtcNow; }      // e621 asks for one search a second
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12; ServicePointManager.DefaultConnectionLimit = 8;
            HttpWebRequest r = (HttpWebRequest)WebRequest.Create(u); r.UserAgent = "PhoneGallery/0.1 (game phone picture app)"; r.AllowAutoRedirect = false; r.Timeout = 20000; r.ReadWriteTimeout = 20000; r.AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate;
            using (HttpWebResponse a = (HttpWebResponse)r.GetResponse()) { if (a.StatusCode != HttpStatusCode.OK) throw new WebException("e621 said " + (int)a.StatusCode);
                using (Stream s = a.GetResponseStream()) using (MemoryStream m = new MemoryStream()) { byte[] b = new byte[65536]; int n; while ((n = s.Read(b, 0, b.Length)) > 0) { m.Write(b, 0, n); if (m.Length > most) throw new WebException("too big"); } return m.ToArray(); } }
        }
    }

    public static class Pixels {
        // A square cut from the middle, for the grid.
        public static byte[] Square(byte[] file, int side) { BitmapSource b = Read(file); double k = (double)side / Math.Min(b.PixelWidth, b.PixelHeight); BitmapSource s = Scale(b, k);
            int w = Math.Min(side, s.PixelWidth), h = Math.Min(side, s.PixelHeight); byte[] o = new byte[side * side * 4]; s.CopyPixels(new Int32Rect((s.PixelWidth - w) / 2, (s.PixelHeight - h) / 2, w, h), o, side * 4, 0); return o; }
        public static byte[] Fit(byte[] file, int most, out int w, out int h) { BitmapSource b = Read(file); double k = Math.Min(1.0, (double)most / Math.Max(b.PixelWidth, b.PixelHeight)); BitmapSource s = Scale(b, k); w = Math.Min(most, s.PixelWidth); h = Math.Min(most, s.PixelHeight); byte[] o = new byte[w * h * 4]; s.CopyPixels(new Int32Rect(0, 0, w, h), o, w * 4, 0); return o; }
        static BitmapSource Read(byte[] file) { using (MemoryStream m = new MemoryStream(file)) return BitmapDecoder.Create(m, BitmapCreateOptions.IgnoreColorProfile | BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad).Frames[0]; }
        static BitmapSource Scale(BitmapSource b, double k) { BitmapSource p = new FormatConvertedBitmap(b, PixelFormats.Pbgra32, null, 0); return Math.Abs(k - 1) < 1e-9 ? p : new TransformedBitmap(p, new ScaleTransform(Math.Ceiling(b.PixelWidth * k) / b.PixelWidth, Math.Ceiling(b.PixelHeight * k) / b.PixelHeight)); }
        // Makes a video frame smaller, four neighbours at a time.
        public static void Shrink(byte[] a, int aw, int ah, int stride, int start, byte[] b, int bw, int bh) {
            for (int y = 0; y < bh; y++) { long fy = Math.Max(0, ((2L * y + 1) * ah * 128) / bh - 128); int y0 = (int)(fy >> 8), ty = (int)(fy & 255), y1 = Math.Min(ah - 1, y0 + 1); int r0 = start + y0 * stride, r1 = start + y1 * stride, o = y * bw * 4;
                for (int x = 0; x < bw; x++, o += 4) { long fx = Math.Max(0, ((2L * x + 1) * aw * 128) / bw - 128); int x0 = (int)(fx >> 8), tx = (int)(fx & 255), x1 = Math.Min(aw - 1, x0 + 1) * 4; x0 *= 4;
                    for (int c = 0; c < 3; c++) { int up = a[r0 + x0 + c] * (256 - tx) + a[r0 + x1 + c] * tx, dn = a[r1 + x0 + c] * (256 - tx) + a[r1 + x1 + c] * tx; b[o + c] = (byte)((up * (256 - ty) + dn * ty) >> 16); } b[o + 3] = 255; } }
        }
    }

    // Windows' own video decoder (Media Foundation).
    [ComImport, Guid("2cd2d921-c447-44a7-a13c-4adabfc247e3"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IAttrs { void a0(); void a1(); void a2(); void a3(); [PreserveSig] int GetUINT32(ref Guid k, out int v); [PreserveSig] int GetUINT64(ref Guid k, out long v); void a6(); void a7(); void a8(); void a9(); void a10(); void a11(); [PreserveSig] int GetBlob(ref Guid k, [Out, MarshalAs(UnmanagedType.LPArray, SizeParamIndex = 2)] byte[] b, int size, out int got); void a13(); void a14(); void a15(); void a16(); void a17(); void SetUINT32(ref Guid k, int v); void SetUINT64(ref Guid k, long v); void a20(); void SetGUID(ref Guid k, ref Guid v); void a22(); void a23(); void a24(); void a25(); void a26(); void a27(); void a28(); void a29(); }
    [ComImport, Guid("44ae0fa8-ea31-4109-8d2e-4cae4997c555"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IMediaType { void a0(); void a1(); void a2(); void a3(); [PreserveSig] int GetUINT32(ref Guid k, out int v); [PreserveSig] int GetUINT64(ref Guid k, out long v); void a6(); void a7(); void a8(); void a9(); void a10(); void a11(); [PreserveSig] int GetBlob(ref Guid k, [Out, MarshalAs(UnmanagedType.LPArray, SizeParamIndex = 2)] byte[] b, int size, out int got); void a13(); void a14(); void a15(); void a16(); void a17(); void SetUINT32(ref Guid k, int v); void SetUINT64(ref Guid k, long v); void a20(); void SetGUID(ref Guid k, ref Guid v); void a22(); void a23(); void a24(); void a25(); void a26(); void a27(); void a28(); void a29(); void m0(); void m1(); void m2(); void m3(); void m4(); }
    [ComImport, Guid("045FA593-8799-42b8-BC8D-8968C6453507"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IBuf { void Lock(out IntPtr p, out int max, out int len); void Unlock(); void b2(); void b3(); void b4(); }
    [ComImport, Guid("c40a00f2-b93a-4d80-ae8c-5a1c634f58e4"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface ISample { void a0(); void a1(); void a2(); void a3(); void a4(); void a5(); void a6(); void a7(); void a8(); void a9(); void a10(); void a11(); void a12(); void a13(); void a14(); void a15(); void a16(); void a17(); void a18(); void a19(); void a20(); void a21(); void a22(); void a23(); void a24(); void a25(); void a26(); void a27(); void a28(); void a29(); void s0(); void s1(); void s2(); void s3(); void s4(); void s5(); void s6(); void s7(); void ConvertToContiguousBuffer(out IBuf b); void s9(); void s10(); void s11(); void s12(); void s13(); }
    [ComImport, Guid("70ae66f2-c809-4e4f-8915-bdcb406b7993"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IReader { void r0(); [PreserveSig] int SetStreamSelection(int stream, bool on); void r2(); [PreserveSig] int GetCurrentMediaType(int stream, out IMediaType t); [PreserveSig] int SetCurrentMediaType(int stream, IntPtr none, IMediaType t); void r5(); [PreserveSig] int ReadSample(int stream, int control, out int actual, out int flags, out long time, out ISample s); void r7(); void r8(); void r9(); }

    public class Film : IDisposable {
        [DllImport("mfplat.dll", ExactSpelling = true)] static extern int MFStartup(int version, int flags);
        [DllImport("mfplat.dll", ExactSpelling = true)] static extern int MFCreateAttributes(out IAttrs a, int n);
        [DllImport("mfplat.dll", ExactSpelling = true)] static extern int MFCreateMediaType(out IMediaType t);
        [DllImport("mfreadwrite.dll", ExactSpelling = true, CharSet = CharSet.Unicode)] static extern int MFCreateSourceReaderFromURL(string url, IAttrs a, out IReader r);
        static Guid PROCESS = new Guid("fb394f3d-ccf1-42ee-bbb3-f9b845d5681d"), MAJOR = new Guid("48eba18e-f8c9-4687-bf11-0a74c9f96a8f"), SUB = new Guid("f7e34c9a-42e8-4714-b74b-cb29d72c35e5"), SIZE = new Guid("1652c33d-d6b2-4012-b834-72030849a37d"), RATE = new Guid("c459a2e8-3d2c-4e44-b132-fee5156c7bb0"), STRIDE = new Guid("644b4e48-1e02-4516-b0eb-c01ca9d49ac6"), AREA = new Guid("d7388766-18fe-48c6-a177-ee894867c8c4"),
            VIDEO = new Guid("73646976-0000-0010-8000-00AA00389B71"), AUDIO = new Guid("73647561-0000-0010-8000-00AA00389B71"), RGB32 = new Guid("00000016-0000-0010-8000-00AA00389B71"), PCM = new Guid("00000001-0000-0010-8000-00AA00389B71"), CHANNELS = new Guid("37e48bf5-645e-4c5b-89de-ada9e29b696a"), HZ = new Guid("5faeeae7-0290-4c31-9e8a-c534f68d9dba"), BITS = new Guid("f2deb57f-40fa-4764-aa33-ed4f2d1ff669");
        const int V = unchecked((int)0xFFFFFFFC), A = unchecked((int)0xFFFFFFFD), ALL = unchecked((int)0xFFFFFFFE);
        IReader r; int stride; byte[] raw; public int Width, Height, OutWidth, OutHeight; public double Fps;
        static void Ok(int hr, string what) { if (hr < 0) throw new InvalidOperationException(what + " failed: 0x" + hr.ToString("X8")); }
        static IReader Open(string file, bool video) { Ok(MFStartup(0x00020070, 0), "starting the decoder"); IAttrs a; Ok(MFCreateAttributes(out a, 1), "attributes"); if (video) a.SetUINT32(ref PROCESS, 1); IReader r; Ok(MFCreateSourceReaderFromURL(file, a, out r), "opening the video"); r.SetStreamSelection(ALL, false); return r; }
        public Film(string file, int most) {
            r = Open(file, true); Ok(r.SetStreamSelection(V, true), "finding the picture"); IMediaType t; Ok(MFCreateMediaType(out t), "type"); t.SetGUID(ref MAJOR, ref VIDEO); t.SetGUID(ref SUB, ref RGB32); Ok(r.SetCurrentMediaType(V, IntPtr.Zero, t), "decoding"); Shape(); long f; IMediaType c; Ok(r.GetCurrentMediaType(V, out c), "type");
            Fps = c.GetUINT64(ref RATE, out f) >= 0 && (int)f != 0 ? (double)(int)(f >> 32) / (int)f : 30; if (Fps < 1 || Fps > 240) Fps = 30; while (Fps > 31) Fps /= 2; double k = Math.Min(1.0, (double)most / Math.Max(Width, Height)); OutWidth = Math.Max(2, (int)Math.Round(Width * k)); OutHeight = Math.Max(2, (int)Math.Round(Height * k)); }
        void Shape() { IMediaType c; Ok(r.GetCurrentMediaType(V, out c), "type"); long s; Ok(c.GetUINT64(ref SIZE, out s), "size"); int w = (int)(s >> 32), h = (int)s; if (c.GetUINT32(ref STRIDE, out stride) < 0) stride = w * 4; byte[] b = new byte[16]; int got; Width = w; Height = h; if (c.GetBlob(ref AREA, b, 16, out got) >= 0) { int cw = BitConverter.ToInt32(b, 8), ch = BitConverter.ToInt32(b, 12); if (cw > 0 && cw <= w) Width = cw; if (ch > 0 && ch <= h) Height = ch; } full = h; }
        int full;
        // The next picture, false at the end. time in seconds.
        public bool Next(byte[] to, out double time) {
            time = 0; for (; ; ) { int s, flags; long t; ISample p; Ok(r.ReadSample(V, 0, out s, out flags, out t, out p), "reading"); if ((flags & 0x20) != 0) Shape(); if ((flags & 1) != 0) throw new InvalidOperationException("the video is broken"); if (p == null) { if ((flags & 2) != 0) return false; continue; }
                IBuf b; p.ConvertToContiguousBuffer(out b); IntPtr at; int max, len; b.Lock(out at, out max, out len); if (raw == null || raw.Length < len) raw = new byte[len]; Marshal.Copy(at, raw, 0, len); b.Unlock(); Marshal.ReleaseComObject(b); Marshal.ReleaseComObject(p);
                int row = Math.Abs(stride); if (len < row * full) throw new InvalidOperationException("the video frame is too small"); Pixels.Shrink(raw, Width, Height, stride, stride < 0 ? row * (full - 1) : 0, to, OutWidth, OutHeight); time = t / 1e7; return true; } }
        public void Dispose() { if (r != null) { Marshal.ReleaseComObject(r); r = null; } }
        // The sound as a wav file, false without any. 12 minutes is as long as the game's sound player takes.
        public static bool Sound(string file, string wav, Func<bool> stop) {
            IReader r = Open(file, false); try { if (r.SetStreamSelection(A, true) < 0) return false; IMediaType t; Ok(MFCreateMediaType(out t), "type"); t.SetGUID(ref MAJOR, ref AUDIO); t.SetGUID(ref SUB, ref PCM); t.SetUINT32(ref BITS, 16); if (r.SetCurrentMediaType(A, IntPtr.Zero, t) < 0) return false; IMediaType c; Ok(r.GetCurrentMediaType(A, out c), "type"); int ch, hz; c.GetUINT32(ref CHANNELS, out ch); c.GetUINT32(ref HZ, out hz);
                using (FileStream f = new FileStream(wav, FileMode.Create, FileAccess.Write)) using (BinaryWriter w = new BinaryWriter(f)) { w.Write(new byte[44]); byte[] raw = new byte[0]; long most = 12L * 60 * hz * ch * 2;
                    for (; f.Length < most;) { if (stop()) return false; int s, flags; long tm; ISample p; Ok(r.ReadSample(A, 0, out s, out flags, out tm, out p), "sound"); if (p != null) { IBuf b; p.ConvertToContiguousBuffer(out b); IntPtr at; int max, len; b.Lock(out at, out max, out len); if (raw.Length < len) raw = new byte[len]; Marshal.Copy(at, raw, 0, len); b.Unlock(); Marshal.ReleaseComObject(b); Marshal.ReleaseComObject(p); w.Write(raw, 0, len); } if ((flags & 3) != 0) break; }
                    int size = (int)f.Length - 44; f.Position = 0; w.Write(Encoding.ASCII.GetBytes("RIFF")); w.Write(size + 36); w.Write(Encoding.ASCII.GetBytes("WAVEfmt ")); w.Write(16); w.Write((short)1); w.Write((short)ch); w.Write(hz); w.Write(hz * ch * 2); w.Write((short)(ch * 2)); w.Write((short)16); w.Write(Encoding.ASCII.GetBytes("data")); w.Write(size); return size > 0; }
            } finally { Marshal.ReleaseComObject(r); } }
    }

    public class Helper {
        public const int PER = 15, SIDE = 164, PHOTO = 1024, FILM = 640, RING = 48, AHEAD = 40;
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern bool MoveFileEx(string a, string b, int flags);
        readonly string dir, tmp; readonly JavaScriptSerializer json = new JavaScriptSerializer(); readonly Dictionary<string, List<Post>> pages = new Dictionary<string, List<Post>>(); readonly Dictionary<string, byte[]> small = new Dictionary<string, byte[]>(); readonly Queue<string> order = new Queue<string>();
        Dictionary<string, string> ask = new Dictionary<string, string>(); volatile List<Post> now = new List<Post>(); volatile int pageJob, openJob, play; volatile bool quit; int sounds; public Action<string> Log = delegate { };
        public Helper(string folder) { dir = Path.GetFullPath(folder); tmp = Path.Combine(Path.GetTempPath(), "phone-art-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(tmp); json.MaxJsonLength = 64 << 20; json.RecursionLimit = 64; }
        string At(string name) { return Path.Combine(dir, name); }
        // The mod never sees half a file: it's written next to the old one and then swapped in.
        void Put(string name, byte[] data) { string t = At(name + ".new"); File.WriteAllBytes(t, data); for (int i = 0; i < 40; i++) { if (MoveFileEx(t, At(name), 1)) return; Thread.Sleep(5); } throw new IOException("can't write " + name); }
        void Say(string name, Dictionary<string, object> d) { Put(name, new UTF8Encoding(false).GetBytes(json.Serialize(d))); }
        static Dictionary<string, object> D(params object[] kv) { Dictionary<string, object> d = new Dictionary<string, object>(); for (int i = 0; i < kv.Length; i += 2) d[(string)kv[i]] = kv[i + 1]; return d; }
        string A(string k) { string v; return ask.TryGetValue(k, out v) ? v : ""; }
        int I(string k) { int v; return int.TryParse(A(k), out v) ? v : 0; }
        static string Why(Exception e) { WebException w = e as WebException; if (w == null) return e.Message; HttpWebResponse r = w.Response as HttpWebResponse; if (r != null) return (int)r.StatusCode == 503 || (int)r.StatusCode == 429 ? "e621 is busy, try again in a moment" : "e621 said " + (int)r.StatusCode; return w.Status == WebExceptionStatus.ProtocolError || w.Status == WebExceptionStatus.UnknownError ? w.Message : "can't reach e621"; }
        public void Print() { Log = Console.WriteLine; }          // the loaders call Log from their own threads, where a PowerShell block can't run
        void Note(string line) { try { Log(line); } catch (Exception) { } }          // a log that breaks never stops the helper
        void Job(string name, Action a) { Thread t = new Thread(delegate () { try { a(); } catch (Exception e) { Note(name + ": " + e.Message); } }); t.IsBackground = true; t.SetApartmentState(ApartmentState.MTA); t.Start(); }

        void Page(int n, int job, string typed, string rating, string sort, bool video, int page) {
            try {
                Say("page.txt", D("n", n, "state", "loading")); string q = Search.Build(typed, rating, sort, video); if (q == null) { now = new List<Post>(); Say("page.txt", D("n", n, "state", "never")); return; }
                string url = "https://e621.net/posts.json?mode=extended&limit=" + PER + "&page=" + Math.Max(1, Math.Min(750, page)) + "&tags=" + Uri.EscapeDataString(q); List<Post> list;
                lock (pages) pages.TryGetValue(url, out list);
                if (list == null) { object o = json.DeserializeObject(Encoding.UTF8.GetString(Net.Get(url, 16 << 20))); IDictionary d = o as IDictionary; IEnumerable posts = (d != null && d.Contains("posts") ? d["posts"] : o) as IEnumerable; if (posts == null || (d != null && !d.Contains("posts"))) throw new WebException("e621 sent something odd"); list = new List<Post>(); foreach (object x in posts) { Post p = x is IDictionary ? Post.Read((IDictionary)x, rating, video) : null; if (p != null && list.Count < PER) list.Add(p); } lock (pages) { if (pages.Count > 40) pages.Clear(); pages[url] = list; } }
                if (job != pageJob) return; now = list; bool[] ready = new bool[list.Count]; object gate = new object();
                Action tell = delegate { lock (gate) { if (job != pageJob) return; List<object> l = new List<object>(); for (int i = 0; i < list.Count; i++) { Post p = list[i]; l.Add(D("id", p.Id, "artist", p.Artist, "score", p.Score, "w", p.Width, "h", p.Height, "len", p.Length, "ready", ready[i])); } Say("page.txt", D("n", n, "state", "ok", "posts", l)); } };
                tell(); int next = -1; for (int k = 0; k < 4; k++) Job("pictures", delegate { for (; ; ) { int i = Interlocked.Increment(ref next); if (i >= list.Count || job != pageJob || quit) return; try { byte[] px; string t = list[i].Thumb; lock (small) small.TryGetValue(t, out px); if (px == null) { px = Pixels.Square(Net.Get(t, 8 << 20), SIDE); lock (small) if (!small.ContainsKey(t)) { small[t] = px; order.Enqueue(t); if (order.Count > 150) small.Remove(order.Dequeue()); } } lock (gate) { if (job != pageJob) return; Put("t" + (i + 1).ToString("00") + ".px", px); ready[i] = true; } tell(); } catch (Exception e) { Note("picture " + list[i].Id + ": " + Why(e)); } } });
            } catch (Exception e) { Note("page: " + e.Message); if (job == pageJob) Say("page.txt", D("n", n, "state", "error", "why", Why(e))); }
        }
        void Photo(Post p, int job) {
            try { Say("full.txt", D("id", p.Id, "state", "loading")); int w, h; byte[] px = Pixels.Fit(Net.Get(p.Picture, 30 << 20), PHOTO, out w, out h); if (job != openJob) return; Put("full.px", px); Say("full.txt", D("id", p.Id, "state", "ok", "w", w, "h", h)); }
            catch (Exception e) { Note("photo: " + e.Message); if (job == openJob) Say("full.txt", D("id", p.Id, "state", "error", "why", Why(e))); }
        }
        // Frames go round in RING files. Numbers keep counting up when the video starts over, so the mod only ever moves forward.
        void Movie(Post p, int job) {
            string file = Path.Combine(tmp, job + ".mp4"); try {
                Say("video.txt", D("id", p.Id, "state", "loading")); File.WriteAllBytes(file, Net.Get(p.Video, 200 << 20)); if (job != openJob) return; string wav = "snd" + (sounds++ % 8) + ".wav"; bool loud = false; try { loud = Film.Sound(file, At(wav), delegate { return job != openJob || quit; }); } catch (Exception e) { Note("sound: " + e.Message); }
                long g = 0; int total = 0; byte[] px = null;
                while (job == openJob && !quit) using (Film f = new Film(file, FILM)) {
                    if (px == null) px = new byte[f.OutWidth * f.OutHeight * 4]; Action<string> tell = delegate (string s) { Say("video.txt", D("id", p.Id, "state", s, "w", f.OutWidth, "h", f.OutHeight, "fps", f.Fps, "total", total, "ready", g, "sound", loud ? wav : "")); }; double t; int k = 0;
                    byte[] cur = new byte[px.Length]; bool more = f.Next(cur, out t); double first = t; if (!more) throw new InvalidOperationException("the video is empty");
                    while (more) { double t2; bool has = f.Next(px, out t2); t2 -= first; if (!has) t2 = Math.Max(t - first, (k + 0.5) / f.Fps) + 0.5 / f.Fps;      // the last frame stays for one more
                        while ((k + 0.5) / f.Fps <= t2 && (total == 0 || k < total)) { while (g >= play + AHEAD) { if (job != openJob || quit) return; Thread.Sleep(4); } if (job != openJob || quit) return; Frame((int)(g % RING), cur); g++; k++; if (g % 4 == 0 || g < 3) tell("ok"); }
                        byte[] swap = cur; cur = px; px = swap; t = t2 + first; more = has; }
                    if (total == 0) total = Math.Max(1, k); tell("ok"); }
            } catch (Exception e) { Note("video: " + e.Message); if (job == openJob) Say("video.txt", D("id", p.Id, "state", "error", "why", Why(e))); }
            finally { try { File.Delete(file); } catch (IOException) { } }
        }
        void Frame(int i, byte[] px) { string f = At("v" + i.ToString("00") + ".px"); for (int k = 0; ; k++) try { using (FileStream s = new FileStream(f, FileMode.Create, FileAccess.Write, FileShare.Read, 1 << 16)) s.Write(px, 0, px.Length); File.SetAttributes(f, FileAttributes.Temporary); return; } catch (IOException) { if (k > 40) throw; Thread.Sleep(3); } }

        public void Clean() { Clean(true); }
        // A question the mod asked before the helper was up stays.
        void Clean(bool asked) { foreach (string f in Directory.GetFiles(dir)) { string n = Path.GetFileName(f); if ((asked || n != "ask.txt") && Regex.IsMatch(n, @"^(t\d\d|v\d\d|full)\.px(\.new)?$|^snd\d\.wav$|^(page|full|video|helper|ask)\.txt(\.new)?$")) try { File.Delete(f); } catch (IOException) { } catch (UnauthorizedAccessException) { } } }
        public void Stop() { quit = true; }
        // Runs until Stop, or until the game has been gone for `idle` seconds. The launcher says which program the game is, and then it runs until that one closes.
        public void Run(double idle) { Run(idle, 0); }
        static bool Gone(System.Diagnostics.Process g, string name) { if (!g.HasExited) return false; System.Diagnostics.Process[] more = System.Diagnostics.Process.GetProcessesByName(name); foreach (System.Diagnostics.Process m in more) m.Dispose(); return more.Length == 0; }
        public void Run(double idle, int game) {
            System.Diagnostics.Process g = null; string name = null; bool gone = false; if (game > 0) { try { g = System.Diagnostics.Process.GetProcessById(game); name = g.ProcessName; } catch (ArgumentException) { return; } catch (InvalidOperationException) { return; } }
            Clean(false); string seen = null; int n = -1, open = 0, beat = 0; DateTime heard = DateTime.UtcNow, told = DateTime.MinValue;
            try { while (!quit) {
                if ((DateTime.UtcNow - told).TotalSeconds > 1.5) { told = DateTime.UtcNow; gone = g != null && Gone(g, name); Put("helper.txt", Encoding.ASCII.GetBytes((++beat).ToString())); }
                string text = null; try { if (File.Exists(At("ask.txt"))) using (FileStream s = new FileStream(At("ask.txt"), FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete)) using (StreamReader r = new StreamReader(s, Encoding.UTF8)) text = r.ReadToEnd(); } catch (IOException) { }
                if (text != null && text != seen && text.EndsWith("end\n")) { seen = text; heard = DateTime.UtcNow; Dictionary<string, string> d = new Dictionary<string, string>(); foreach (string l in text.Split('\n')) { int e = l.IndexOf('='); if (e > 0) d[l.Substring(0, e)] = l.Substring(e + 1); } ask = d; play = I("frame"); bool video = A("view") == "videos"; string rating = A("rating"); if (rating != "q" && rating != "e") rating = "s";
                    if (I("n") != n) { n = I("n"); int job = ++pageJob, want = n, pg = I("page"); string typed = A("tags"), sort = A("sort"); if (A("view") == "") { now = new List<Post>(); } else Job("page", delegate { Page(want, job, typed, rating, sort, video, pg); }); }
                    if (I("open") != open) { open = I("open"); int job = ++openJob; play = 0; foreach (Post p in now) if (p.Id == open) { Post one = p; if (video) Job("video", delegate { Movie(one, job); }); else Job("photo", delegate { Photo(one, job); }); break; } } }
                if (g != null ? gone : (DateTime.UtcNow - heard).TotalSeconds > idle) break; Thread.Sleep(20); } }
            finally { quit = true; pageJob++; openJob++; Thread.Sleep(150); Clean(); try { Directory.Delete(tmp, true); } catch (IOException) { } catch (UnauthorizedAccessException) { } }
        }
    }
}
