using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Threading;

namespace ControlPpt
{
    /// <summary>Uma requisição recebida pelo servidor, venha do HttpListener ou do TcpHttp.</summary>
    abstract class WebCtx
    {
        public string Method = "GET";
        public string Path = "/";
        public NameValueCollection Query = new NameValueCollection();
        public NameValueCollection Headers = new NameValueCollection();
        public bool IsLocal;
        public bool IsWebSocket;

        public abstract void Send(int code, string type, byte[] body, string cache);

        /// <summary>Aceita o WebSocket e chama onText a cada mensagem de texto, até a conexão fechar.</summary>
        public abstract void RunSocket(Action<string> onText);
    }

    /// <summary>
    /// Servidor HTTP mínimo sobre TcpListener, usado no pacote da Microsoft Store.
    /// Lá o app não roda como administrador e não pode reservar a porta com "netsh http add urlacl",
    /// que o HttpListener exige para aceitar conexões de outros aparelhos. TcpListener não precisa disso.
    /// Atende só o que a página do celular usa: GET/POST sem corpo, keep-alive e WebSocket de texto.
    /// </summary>
    sealed class TcpHttp
    {
        const int MaxClients = 64;
        readonly Action<WebCtx> handler;
        TcpListener listener;
        volatile bool running;
        readonly List<TcpClient> clients = new List<TcpClient>();

        public TcpHttp(Action<WebCtx> handler) { this.handler = handler; }

        public bool Running { get { return running; } }

        public void Start(int port)
        {
            TcpListener l = TcpListener.Create(port); // IPv4 e IPv6 ao mesmo tempo
            l.Start(64);
            listener = l;
            running = true;
            Thread t = new Thread(AcceptLoop);
            t.IsBackground = true;
            t.Start();
        }

        public void Stop()
        {
            running = false;
            try { if (listener != null) listener.Stop(); } catch { }
            lock (clients)
            {
                foreach (TcpClient c in clients) try { c.Close(); } catch { }
                clients.Clear();
            }
        }

        void AcceptLoop()
        {
            while (running)
            {
                TcpClient c;
                try { c = listener.AcceptTcpClient(); }
                catch { if (!running) return; continue; }
                lock (clients)
                {
                    if (clients.Count >= MaxClients) { try { c.Close(); } catch { } continue; }
                    clients.Add(c);
                }
                Thread t = new Thread(Serve);
                t.IsBackground = true;
                t.Start(c);
            }
        }

        void Serve(object o)
        {
            TcpClient client = (TcpClient)o;
            try
            {
                client.NoDelay = true;
                NetworkStream ns = client.GetStream();
                ns.ReadTimeout = 30000;
                ns.WriteTimeout = 15000;
                IPAddress remote = Plain(((IPEndPoint)client.Client.RemoteEndPoint).Address);
                IPAddress local = Plain(((IPEndPoint)client.Client.LocalEndPoint).Address);
                bool isLocal = IPAddress.IsLoopback(remote) || remote.Equals(local);
                ByteReader r = new ByteReader(ns);

                while (running)
                {
                    TcpCtx ctx = TcpCtx.Read(r, ns, isLocal);
                    if (ctx == null) break;
                    handler(ctx);
                    if (ctx.Upgraded || !ctx.Sent || !ctx.KeepAlive) break;
                }
            }
            catch { } // celular desconectou, tempo esgotado ou pedido inválido: fecha a conexão
            finally
            {
                lock (clients) clients.Remove(client);
                try { client.Close(); } catch { }
            }
        }

        static IPAddress Plain(IPAddress a)
        {
            return a.IsIPv4MappedToIPv6 ? a.MapToIPv4() : a;
        }
    }

    /// <summary>Leitura com buffer próprio: o mesmo buffer serve para o HTTP e, depois, para o WebSocket.</summary>
    sealed class ByteReader
    {
        readonly Stream s;
        readonly byte[] buf = new byte[4096];
        int pos, len;

        public ByteReader(Stream s) { this.s = s; }

        /// <summary>Próximo byte; -1 se a conexão fechou.</summary>
        public int Byte()
        {
            if (pos == len)
            {
                len = s.Read(buf, 0, buf.Length);
                pos = 0;
                if (len <= 0) { len = 0; return -1; }
            }
            return buf[pos++];
        }

        public int Need()
        {
            int b = Byte();
            if (b < 0) throw new EndOfStreamException();
            return b;
        }

        /// <summary>Uma linha ASCII sem o CRLF; null se a conexão fechou antes de começar.</summary>
        public string Line(int max)
        {
            StringBuilder sb = new StringBuilder();
            while (true)
            {
                int b = Byte();
                if (b < 0) { if (sb.Length == 0) return null; throw new EndOfStreamException(); }
                if (b == '\n') break;
                if (b != '\r') sb.Append((char)b);
                if (sb.Length > max) throw new InvalidDataException("linha longa demais");
            }
            return sb.ToString();
        }

        public void Exact(byte[] dst, int n)
        {
            for (int i = 0; i < n; i++) dst[i] = (byte)Need();
        }

        public void Skip(long n)
        {
            for (long i = 0; i < n; i++) Need();
        }
    }

    sealed class TcpCtx : WebCtx
    {
        readonly ByteReader r;
        readonly NetworkStream ns;
        readonly object writeLock = new object();
        public bool KeepAlive = true;
        public bool Sent;
        public bool Upgraded;

        TcpCtx(ByteReader r, NetworkStream ns) { this.r = r; this.ns = ns; }

        /// <summary>Lê um pedido HTTP; null se a conexão fechou sem pedido.</summary>
        public static TcpCtx Read(ByteReader r, NetworkStream ns, bool isLocal)
        {
            string first = r.Line(8192);
            while (first != null && first.Length == 0) first = r.Line(8192); // CRLF solto entre pedidos
            if (first == null) return null;

            string[] parts = first.Split(' ');
            if (parts.Length != 3 || !parts[2].StartsWith("HTTP/1.")) throw new InvalidDataException("pedido inválido");

            TcpCtx c = new TcpCtx(r, ns);
            c.IsLocal = isLocal;
            c.Method = parts[0].ToUpperInvariant();
            string target = parts[1];
            int q = target.IndexOf('?');
            c.Path = q >= 0 ? target.Substring(0, q) : target;
            if (q >= 0) ParseQuery(target.Substring(q + 1), c.Query);

            for (int i = 0; ; i++)
            {
                if (i > 100) throw new InvalidDataException("cabeçalhos demais");
                string h = r.Line(8192);
                if (h == null) throw new EndOfStreamException();
                if (h.Length == 0) break;
                int colon = h.IndexOf(':');
                if (colon <= 0) continue;
                c.Headers.Add(h.Substring(0, colon).Trim(), h.Substring(colon + 1).Trim());
            }

            string conn = (c.Headers["Connection"] ?? "").ToLowerInvariant();
            c.KeepAlive = parts[2] == "HTTP/1.1" ? !conn.Contains("close") : conn.Contains("keep-alive");
            c.IsWebSocket = c.Method == "GET" && conn.Contains("upgrade") &&
                            string.Equals(c.Headers["Upgrade"], "websocket", StringComparison.OrdinalIgnoreCase);

            // A página do celular não manda corpo; se vier, é descartado (com limite).
            if (c.Headers["Transfer-Encoding"] != null) throw new InvalidDataException("corpo não suportado");
            long length;
            if (long.TryParse(c.Headers["Content-Length"], out length) && length > 0)
            {
                if (length > 65536) throw new InvalidDataException("corpo grande demais");
                r.Skip(length);
            }
            return c;
        }

        static void ParseQuery(string qs, NameValueCollection into)
        {
            foreach (string pair in qs.Split('&'))
            {
                if (pair.Length == 0) continue;
                int eq = pair.IndexOf('=');
                string k = eq >= 0 ? pair.Substring(0, eq) : pair;
                string v = eq >= 0 ? pair.Substring(eq + 1) : "";
                try { into.Add(Decode(k), Decode(v)); } catch { }
            }
        }

        static string Decode(string s)
        {
            return Uri.UnescapeDataString(s.Replace('+', ' '));
        }

        public override void Send(int code, string type, byte[] body, string cache)
        {
            string head = "HTTP/1.1 " + code + " " + Reason(code) + "\r\n" +
                          "Content-Type: " + type + "\r\n" +
                          "Content-Length: " + body.Length + "\r\n" +
                          "Cache-Control: " + cache + "\r\n" +
                          "Connection: " + (KeepAlive ? "keep-alive" : "close") + "\r\n\r\n";
            byte[] h = Encoding.ASCII.GetBytes(head);
            byte[] all = new byte[h.Length + (Method == "HEAD" ? 0 : body.Length)];
            Buffer.BlockCopy(h, 0, all, 0, h.Length);
            if (Method != "HEAD") Buffer.BlockCopy(body, 0, all, h.Length, body.Length);
            try
            {
                ns.Write(all, 0, all.Length);
                Sent = true;
            }
            catch
            {
                KeepAlive = false;
                throw;
            }
        }

        static string Reason(int code)
        {
            switch (code)
            {
                case 200: return "OK";
                case 400: return "Bad Request";
                case 401: return "Unauthorized";
                case 403: return "Forbidden";
                case 404: return "Not Found";
                case 405: return "Method Not Allowed";
                case 500: return "Internal Server Error";
                default: return "Status";
            }
        }

        // ---------- WebSocket (RFC 6455), só o necessário ----------

        const int MaxMessage = 8192;
        const string WsGuid = "258EAFA5-E914-47DA-95CA-C5AB0DC85B11";

        public override void RunSocket(Action<string> onText)
        {
            string key = Headers["Sec-WebSocket-Key"];
            if (string.IsNullOrEmpty(key) || Headers["Sec-WebSocket-Version"] != "13")
            {
                KeepAlive = false;
                Send(400, "text/plain; charset=utf-8", Encoding.UTF8.GetBytes("websocket"), "no-store");
                return;
            }
            string accept;
            using (SHA1 sha = SHA1.Create())
                accept = Convert.ToBase64String(sha.ComputeHash(Encoding.ASCII.GetBytes(key.Trim() + WsGuid)));
            byte[] hs = Encoding.ASCII.GetBytes("HTTP/1.1 101 Switching Protocols\r\nUpgrade: websocket\r\n" +
                                                "Connection: Upgrade\r\nSec-WebSocket-Accept: " + accept + "\r\n\r\n");
            ns.Write(hs, 0, hs.Length);
            Upgraded = true;

            // O navegador responde aos pings; sem resposta por 60 s, a conexão é dada como morta
            // (celular saiu do Wi-Fi), e o ponteiro deixa de aparecer como "ativado".
            ns.ReadTimeout = 60000;
            using (Timer ping = new Timer(o => { try { Frame(0x9, new byte[0]); } catch { } }, null, 20000, 20000))
            {
                MemoryStream msg = null;  // mensagem de texto em pedaços
                bool skipping = false;    // pedaços de uma mensagem binária: ignorados
                byte[] mask = new byte[4];
                while (true)
                {
                    int b0 = r.Need(), b1 = r.Need();
                    bool fin = (b0 & 0x80) != 0;
                    int op = b0 & 0x0F;
                    long len = b1 & 0x7F;
                    if (len == 126) len = (r.Need() << 8) | r.Need();
                    else if (len == 127) { len = 0; for (int i = 0; i < 8; i++) len = (len << 8) | (uint)r.Need(); }
                    if ((b1 & 0x80) == 0 || len < 0 || len > MaxMessage) { TryClose(1002); return; } // cliente sempre mascara
                    r.Exact(mask, 4);
                    byte[] data = new byte[len];
                    r.Exact(data, (int)len);
                    for (int i = 0; i < data.Length; i++) data[i] ^= mask[i & 3];

                    switch (op)
                    {
                        case 0x8: // fechar
                            TryClose(data.Length >= 2 ? (data[0] << 8) | data[1] : 1000);
                            return;
                        case 0x9: Frame(0xA, data); continue; // ping -> pong
                        case 0xA: continue;                   // pong
                        case 0x1: msg = new MemoryStream(); skipping = false; break;
                        case 0x2: msg = null; skipping = true; break;
                        case 0x0: if (msg == null && !skipping) { TryClose(1002); return; } break;
                        default: TryClose(1002); return;
                    }
                    if (skipping) { if (fin) skipping = false; continue; }
                    msg.Write(data, 0, data.Length);
                    if (msg.Length > MaxMessage) { TryClose(1009); return; }
                    if (fin)
                    {
                        onText(Encoding.UTF8.GetString(msg.ToArray()));
                        msg = null;
                    }
                }
            }
        }

        void Frame(int op, byte[] payload)
        {
            byte[] f;
            if (payload.Length < 126)
            {
                f = new byte[2 + payload.Length];
                f[1] = (byte)payload.Length;
                Buffer.BlockCopy(payload, 0, f, 2, payload.Length);
            }
            else
            {
                f = new byte[4 + payload.Length];
                f[1] = 126;
                f[2] = (byte)(payload.Length >> 8);
                f[3] = (byte)payload.Length;
                Buffer.BlockCopy(payload, 0, f, 4, payload.Length);
            }
            f[0] = (byte)(0x80 | op);
            lock (writeLock) ns.Write(f, 0, f.Length);
        }

        void TryClose(int status)
        {
            try { Frame(0x8, new byte[] { (byte)(status >> 8), (byte)status }); } catch { }
        }
    }
}
