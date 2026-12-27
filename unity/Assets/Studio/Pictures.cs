// Any picture file -> pixels. ffmpeg reads it (png, jpg, webp, gif...) and makes huge ones smaller.
using System;
using System.IO;
using System.Text;
using System.Threading.Tasks;

public static class Pictures
{
    public static readonly string[] KINDS = { ".png", ".jpg", ".jpeg", ".webp", ".bmp", ".gif", ".tif", ".tiff", ".avif" };

    public static Task<(string file, int w, int h, byte[] pixels)> Load(string file, int most = 1600) => Task.Run(() =>
    {
        string temp = Path.Combine(Path.GetTempPath(), "avatar_picture_" + Guid.NewGuid().ToString("N") + ".pam");
        try
        {
            try { Voice.Run("ffmpeg", $"-hide_banner -loglevel error -y -i \"{file}\" -frames:v 1 -vf \"scale='min({most},iw)':'min({most},ih)':force_original_aspect_ratio=decrease\" -pix_fmt rgba \"{temp}\""); }
            catch (Exception e) when (e is not Voice.NoFfmpeg) { throw new Exception("Could not open " + Path.GetFileName(file) + ". Try a PNG or JPG.", e); }
            return Read(file, File.ReadAllBytes(temp));
        }
        finally { File.Delete(temp); }
    });

    // PAM: a few lines of text, then plain pixels, top row first.
    public static (string, int, int, byte[]) Read(string file, byte[] b)
    {
        string head = Encoding.ASCII.GetString(b, 0, Math.Min(b.Length, 300)); int end = head.IndexOf("ENDHDR\n") + 7, w = 0, h = 0;
        foreach (var line in head.Substring(0, end).Split('\n')) { var p = line.Split(' '); if (p[0] == "WIDTH") w = int.Parse(p[1]); if (p[0] == "HEIGHT") h = int.Parse(p[1]); }
        if (w < 1 || h < 1 || b.Length - end < w * h * 4) throw new Exception("Could not read " + Path.GetFileName(file) + ".");
        var pixels = new byte[w * h * 4]; Buffer.BlockCopy(b, end, pixels, 0, pixels.Length);
        return (file, w, h, pixels);
    }
}
