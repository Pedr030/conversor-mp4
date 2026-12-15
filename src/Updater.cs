// Atualizacao dentro do app: consulta a ultima release no GitHub, baixa o .exe novo e troca o atual
using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace ConversorMP4
{
    class UpdateInfo { public string Tag, Url; public bool Newer; }

    static class Updater
    {
        public const string Version = "1.3.1";
        const string DefaultApi = "https://api.github.com/repos/Pedr030/conversor-mp4/releases/latest";

        static string Api
        {
            get { var o = Environment.GetEnvironmentVariable("CONVERSOR_UPDATE_API"); return string.IsNullOrEmpty(o) ? DefaultApi : o; }
        }

        static WebClient Client()
        {
            ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072 | (SecurityProtocolType)768 | (SecurityProtocolType)192;
            var wc = new WebClient { Encoding = System.Text.Encoding.UTF8 };
            wc.Headers["User-Agent"] = "ConversorMP4-updater";
            wc.Headers["Accept"] = "application/vnd.github+json";
            return wc;
        }

        static int[] Parse(string v)
        {
            var m = Regex.Match(v ?? "", @"(\d+)(?:\.(\d+))?(?:\.(\d+))?");
            if (!m.Success) return new[] { 0, 0, 0 };
            return new[] { int.Parse(m.Groups[1].Value), m.Groups[2].Success ? int.Parse(m.Groups[2].Value) : 0, m.Groups[3].Success ? int.Parse(m.Groups[3].Value) : 0 };
        }

        static bool IsNewer(string tag)
        {
            int[] a = Parse(tag), b = Parse(Version);
            for (int i = 0; i < 3; i++) { if (a[i] != b[i]) return a[i] > b[i]; }
            return false;
        }

        // devolve null e preenche "error" se nao conseguiu consultar
        public static UpdateInfo Check(out string error)
        {
            error = null;
            try
            {
                string json;
                using (var wc = Client()) json = wc.DownloadString(Api);
                var tag = Regex.Match(json, "\"tag_name\"\\s*:\\s*\"([^\"]+)\"");
                var url = Regex.Match(json, "\"browser_download_url\"\\s*:\\s*\"([^\"]*ConversorMP4\\.exe)\"");
                if (!tag.Success || !url.Success) { error = "A Ãºltima versÃ£o nÃ£o tem o arquivo ConversorMP4.exe."; return null; }
                return new UpdateInfo { Tag = tag.Groups[1].Value, Url = url.Groups[1].Value.Replace("\\/", "/"), Newer = IsNewer(tag.Groups[1].Value) };
            }
            catch (WebException ex)
            {
                var r = ex.Response as HttpWebResponse;
                if (r != null && r.StatusCode == HttpStatusCode.NotFound) error = "NÃ£o encontrei a versÃ£o no GitHub (o repositÃ³rio pode estar privado).";
                else if (r != null && (int)r.StatusCode == 403) error = "O GitHub limitou as consultas por agora. Tente de novo mais tarde.";
                else error = "Sem conexÃ£o com a internet.";
                return null;
            }
            catch (Exception ex) { error = ex.Message; return null; }
        }

        // baixa para uma pasta temporaria; devolve o caminho do arquivo ou null
        public static string Download(UpdateInfo u, Action<int> progress, out string error)
        {
            error = null;
            string tmp = Path.Combine(Path.GetTempPath(), "ConversorMP4_update_" + Guid.NewGuid().ToString("N") + ".exe");
            try
            {
                using (var wc = Client())
                {
                    var done = new System.Threading.ManualResetEvent(false); Exception fail = null;
                    wc.DownloadProgressChanged += (s, e) => { if (progress != null) progress(e.ProgressPercentage); };
                    wc.DownloadFileCompleted += (s, e) => { fail = e.Error; done.Set(); };
                    wc.DownloadFileAsync(new Uri(u.Url), tmp);
                    done.WaitOne();
                    if (fail != null) throw fail;
                }
                var fi = new FileInfo(tmp);
                bool ok = fi.Length > 50 * 1024;
                if (ok) using (var fs = File.OpenRead(tmp)) ok = fs.ReadByte() == 'M' && fs.ReadByte() == 'Z';
                if (!ok) { error = "O arquivo baixado nÃ£o parece um programa vÃ¡lido."; try { File.Delete(tmp); } catch { } return null; }
                return tmp;
            }
            catch (Exception ex) { error = "Falha no download: " + ex.Message; try { File.Delete(tmp); } catch { } return null; }
        }

        // O Windows deixa renomear um .exe em uso: o atual vira .old, o novo ocupa o lugar e abre.
        public static bool Apply(string newExe, out string error)
        {
            error = null;
            string me = Application.ExecutablePath, old = me + ".old";
            try
            {
                if (File.Exists(old)) File.Delete(old);
                File.Move(me, old);
                try { File.Copy(newExe, me); }
                catch { try { File.Move(old, me); } catch { } throw; }
                try { File.Delete(newExe); } catch { }
                Process.Start(new ProcessStartInfo(me) { UseShellExecute = false });
                return true;
            }
            catch (Exception ex)
            {
                error = "NÃ£o consegui trocar o programa (" + ex.Message + "). Se ele estÃ¡ em uma pasta protegida, mova-o para outra pasta e tente de novo.";
                return false;
            }
        }

        public static void Cleanup()
        {
            try { var old = Application.ExecutablePath + ".old"; if (File.Exists(old)) File.Delete(old); } catch { }
        }
    }
}
