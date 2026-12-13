using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Net.WebSockets;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

namespace ControlPpt
{
    class WebServer
    {
        HttpListener listener;   // zip/instalador
        TcpHttp tcp;             // pacote da Microsoft Store
        public bool Running
        {
            get { return (listener != null && listener.IsListening) || (tcp != null && tcp.Running); }
        }
        public bool Lan;           // true = acessível pelo celular; false = só neste PC (falta instalar)
        public string Error = "";
        static byte[] page;
        static readonly Regex KeyRx = new Regex("^[0-9a-f]{16}$");

        public bool Start()
        {
            if (page == null)
            {
                using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("ControlPpt.index.html"))
                using (StreamReader sr = new StreamReader(s, Encoding.UTF8))
                {
                    string html = sr.ReadToEnd()
                        .Replace("{{VERSION}}", Program.Version)
                        .Replace("{{AUTHOR}}", System.Net.WebUtility.HtmlEncode(Program.Author))
                        .Replace("{{REPO}}", System.Net.WebUtility.HtmlEncode(Program.RepoUrl))
                        .Replace("{{REPOHIDE}}", Program.RepoUrl.Length > 0 ? "" : "hidden");
                    page = new UTF8Encoding(false).GetBytes(html);
                }
            }

            if (AppPackage.IsPackaged)
            {
                // Versão da Microsoft Store: sem netsh/administrador; o Firewall é liberado pelo pacote.
                try
                {
                    TcpHttp t2 = new TcpHttp(Handle);
                    t2.Start(Program.Port);
                    tcp = t2;
                    Lan = true;
                    return true;
                }
                catch (Exception e)
                {
                    Error = e.Message;
                    return false;
                }
            }

            string[] prefixes = { "http://+:" + Program.Port + "/", "http://localhost:" + Program.Port + "/" };
            foreach (string p in prefixes)
            {
                HttpListener l = new HttpListener();
                l.Prefixes.Add(p);
                l.IgnoreWriteExceptions = true;
                try
                {
                    l.Start();
                    listener = l;
                    Lan = p.Contains("+");
                    break;
                }
                catch (Exception e)
                {
                    Error = e.Message;
                    try { l.Close(); } catch { }
                }
            }
            if (listener == null) return false;

            Thread t = new Thread(Loop);
            t.IsBackground = true;
            t.Start();
            return true;
        }

        public void Stop()
        {
            try { if (listener != null) listener.Close(); } catch { }
            listener = null;
            if (tcp != null) tcp.Stop();
            tcp = null;
        }

        void Loop()
        {
            HttpListener l = listener;
            while (l != null && l.IsListening)
            {
                HttpListenerContext ctx;
                try { ctx = l.GetContext(); } catch { return; }
                ThreadPool.QueueUserWorkItem(o => Handle(new HttpCtx((HttpListenerContext)o)), ctx);
            }
        }

        static int Int(string s)
        {
            int n;
            return int.TryParse(s, out n) ? n : 0;
        }

        void Handle(WebCtx req)
        {
            try
            {
                string path = req.Path.ToLowerInvariant();
                if (path == "/" || path == "/index.html")
                {
                    req.Send(200, "text/html; charset=utf-8", page, "no-cache");
                    return;
                }
                if (path == "/qr")
                {
                    // Só no próprio computador: a página mostra o PIN.
                    if (!req.IsLocal) { req.Send(403, "text/plain; charset=utf-8", Encoding.UTF8.GetBytes("Abra esta página no computador."), "no-store"); return; }
                    req.Send(200, "text/html; charset=utf-8", Encoding.UTF8.GetBytes(QrPage()), "no-store");
                    return;
                }
                if (!path.StartsWith("/api/") && path != "/ws")
                {
                    req.Send(404, "text/plain; charset=utf-8", Encoding.UTF8.GetBytes("404"), "no-store");
                    return;
                }

                string pin = req.Headers["X-Pin"];
                if (string.IsNullOrEmpty(pin)) pin = req.Query["pin"];
                if (pin != Settings.Pin)
                {
                    Thread.Sleep(400); // atrasa tentativas de adivinhar o PIN
                    Json(req, 401, "{\"error\":\"PIN incorreto\"}");
                    return;
                }

                switch (path)
                {
                    case "/ws":
                        if (!req.IsWebSocket) { Json(req, 400, "{\"error\":\"websocket\"}"); return; }
                        PointerSocket(req);
                        return;
                    case "/api/state":
                        Json(req, 200, Ppt.State());
                        return;
                    case "/api/cmd":
                        if (req.Method != "POST") { Json(req, 405, "{\"error\":\"use POST\"}"); return; }
                        Json(req, 200, Ppt.Command(req.Query["a"] ?? "", Int(req.Query["n"])));
                        return;
                    case "/api/slides":
                        Json(req, 200, Ppt.Slides());
                        return;
                    case "/api/ptrtest":
                        {
                            if (!req.IsLocal) { Json(req, 403, "{}"); return; }
                            System.Drawing.Size s = Native.PrimaryScreenPixels(); // monitor principal começa em 0,0
                            Pointer.TestAt(new System.Drawing.Point(s.Width / 2, s.Height / 2));
                            Thread.Sleep(300);
                            Json(req, 200, "{\"dot\":" + (Pointer.DotVisible ? "true" : "false") + ",\"x\":" + (s.Width / 2) + ",\"y\":" + (s.Height / 2) + "}");
                            return;
                        }
                    case "/api/diag":
                        {
                            System.Drawing.Rectangle r = System.Drawing.Rectangle.Empty;
                            string err = "";
                            try { r = Ppt.SlideRect(); } catch (Exception ex) { err = ex.GetType().Name + ": " + ex.Message; }
                            Json(req, 200, "{\"msgs\":" + Pointer.Msgs + ",\"info\":" + Ppt.Js(Pointer.Info) + ",\"dot\":" + (Pointer.DotVisible ? "true" : "false") +
                                ",\"rect\":[" + r.X + "," + r.Y + "," + r.Width + "," + r.Height + "],\"err\":" + Ppt.Js(err) + "}");
                            return;
                        }
                    case "/api/refresh":
                        Ppt.ClearCache();
                        Json(req, 200, "{\"ok\":true}");
                        return;
                    case "/api/slide":
                        {
                            string k = req.Query["k"] ?? "";
                            int id = Int(req.Query["id"]);
                            string f = (KeyRx.IsMatch(k) && id > 0) ? Ppt.GetImage(k, id) : null;
                            if (f == null) { Json(req, 404, "{\"error\":\"slide não encontrado\"}"); return; }
                            req.Send(200, "image/jpeg", File.ReadAllBytes(f), "private, max-age=86400");
                            return;
                        }
                }
                Json(req, 404, "{\"error\":\"não encontrado\"}");
            }
            catch (Exception e)
            {
                try { Json(req, 500, "{\"error\":" + Ppt.Js(Ppt.Friendly(e)) + "}"); } catch { }
            }
        }

        /// <summary>Conexão contínua com o celular no modo ponteiro (movimentos sem atraso).</summary>
        static void PointerSocket(WebCtx req)
        {
            Interlocked.Increment(ref Pointer.Connections);
            try { req.RunSocket(Pointer.Handle); }
            catch { } // celular desconectou ou a rede caiu: só encerra esta conexão
            finally
            {
                Interlocked.Decrement(ref Pointer.Connections);
                Pointer.Up();
            }
        }

        static void Json(WebCtx req, int code, string json)
        {
            req.Send(code, "application/json; charset=utf-8", Encoding.UTF8.GetBytes(json), "no-store");
        }

        /// <summary>Pedido recebido pelo HttpListener (versão do zip/instalador).</summary>
        sealed class HttpCtx : WebCtx
        {
            readonly HttpListenerContext ctx;

            public HttpCtx(HttpListenerContext c)
            {
                ctx = c;
                HttpListenerRequest r = c.Request;
                Method = r.HttpMethod;
                Path = r.Url.AbsolutePath;
                Query = r.QueryString;
                Headers = r.Headers;
                IsLocal = r.IsLocal;
                IsWebSocket = r.IsWebSocketRequest;
            }

            public override void Send(int code, string type, byte[] body, string cache)
            {
                HttpListenerResponse res = ctx.Response;
                try
                {
                    res.StatusCode = code;
                    res.ContentType = type;
                    res.Headers["Cache-Control"] = cache;
                    res.ContentLength64 = body.Length;
                    res.OutputStream.Write(body, 0, body.Length);
                }
                finally
                {
                    try { res.Close(); } catch { }
                }
            }

            public override void RunSocket(Action<string> onText)
            {
                byte[] buf = new byte[256];
                using (WebSocket ws = ctx.AcceptWebSocketAsync(null).Result.WebSocket)
                {
                    while (ws.State == WebSocketState.Open)
                    {
                        WebSocketReceiveResult r = ws.ReceiveAsync(new ArraySegment<byte>(buf), CancellationToken.None).Result;
                        if (r.MessageType == WebSocketMessageType.Close)
                        {
                            try { ws.CloseAsync(WebSocketCloseStatus.NormalClosure, "", CancellationToken.None).Wait(1000); } catch { }
                            break;
                        }
                        if (!r.EndOfMessage || r.MessageType != WebSocketMessageType.Text) continue;
                        onText(Encoding.ASCII.GetString(buf, 0, r.Count));
                    }
                }
            }
        }

        /// <summary>Endereço que o celular abre; já leva o PIN, então quem escaneia o QR entra direto.</summary>
        public static string PhoneUrl(string ip)
        {
            return "http://" + ip + ":" + Program.Port + "/#pin=" + Settings.Pin;
        }

        static string QrPage()
        {
            List<string> addrs = Addresses();
            StringBuilder sb = new StringBuilder();
            sb.Append("<!DOCTYPE html><html lang=\"pt-BR\"><head><meta charset=\"utf-8\"><title>Control.ppt - QR Code</title>")
              .Append("<meta http-equiv=\"refresh\" content=\"30\">")
              .Append("<style>body{margin:0;min-height:100vh;display:flex;flex-direction:column;align-items:center;justify-content:center;")
              .Append("font-family:'Segoe UI',system-ui,sans-serif;background:#fff;color:#111;text-align:center;padding:24px;box-sizing:border-box}")
              .Append("h1{font-size:34px;margin:0 0 6px}p{font-size:20px;color:#555;margin:4px 0}.qr{width:min(70vh,80vw);margin:18px 0}")
              .Append(".qr svg{width:100%;height:auto;display:block}.url{font-size:26px;font-weight:700;color:#1d4ed8}.pin{font-size:26px;font-weight:700}")
              .Append(".alt{display:flex;gap:28px;flex-wrap:wrap;justify-content:center;margin-top:28px}.alt div{width:200px}.alt small{font-size:14px;color:#555}")
              .Append("</style></head><body>");
            if (addrs.Count == 0)
            {
                sb.Append("<h1>Sem rede</h1><p>Conecte este computador ao Wi-Fi.</p>");
            }
            else
            {
                sb.Append("<h1>Aponte a câmera do celular</h1><p>O celular precisa estar no mesmo Wi-Fi deste computador.</p>");
                sb.Append("<div class=\"qr\">").Append(QrCode.ToSvg(PhoneUrl(addrs[0]))).Append("</div>");
                sb.Append("<p>ou digite no navegador: <span class=\"url\">http://").Append(addrs[0]).Append(':').Append(Program.Port)
                  .Append("</span> &nbsp; PIN <span class=\"pin\">").Append(Settings.Pin).Append("</span></p>");
                if (addrs.Count > 1)
                {
                    sb.Append("<p style=\"margin-top:26px\">Não funcionou? Tente um destes:</p><div class=\"alt\">");
                    for (int i = 1; i < addrs.Count; i++)
                        sb.Append("<div>").Append(QrCode.ToSvg(PhoneUrl(addrs[i]))).Append("<small>").Append(addrs[i]).Append("</small></div>");
                    sb.Append("</div>");
                }
            }
            sb.Append("</body></html>");
            return sb.ToString();
        }

        /// <summary>IPs IPv4 desta máquina; os da placa com gateway (o Wi-Fi/cabo de verdade) primeiro.</summary>
        public static List<string> Addresses()
        {
            List<string> main = new List<string>(), other = new List<string>();
            try
            {
                foreach (NetworkInterface ni in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (ni.OperationalStatus != OperationalStatus.Up) continue;
                    if (ni.NetworkInterfaceType == NetworkInterfaceType.Loopback ||
                        ni.NetworkInterfaceType == NetworkInterfaceType.Tunnel) continue;
                    IPInterfaceProperties ip = ni.GetIPProperties();
                    bool gw = false;
                    foreach (GatewayIPAddressInformation g in ip.GatewayAddresses)
                        if (g.Address.AddressFamily == AddressFamily.InterNetwork && !g.Address.Equals(IPAddress.Any)) gw = true;
                    foreach (UnicastIPAddressInformation u in ip.UnicastAddresses)
                    {
                        if (u.Address.AddressFamily != AddressFamily.InterNetwork) continue;
                        string s = u.Address.ToString();
                        if (s.StartsWith("169.254.")) continue;
                        (gw ? main : other).Add(s);
                    }
                }
            }
            catch { }
            main.AddRange(other);
            return main;
        }
    }
}
