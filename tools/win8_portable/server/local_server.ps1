param(
    [string]$Root = ""
)

$ErrorActionPreference = "Stop"

try {
    if ([string]::IsNullOrWhiteSpace($Root)) {
        $scriptPath = $MyInvocation.MyCommand.Path
        $serverFolder = Split-Path -Parent $scriptPath
        $rootFull = Split-Path -Parent $serverFolder
    } else {
        $cleaned = $Root.Trim().Trim('"').TrimEnd('\', '/')
        $rootFull = [System.IO.Path]::GetFullPath($cleaned)
    }

    $gameDir = Join-Path $rootFull "game"
    $saveDir = Join-Path $rootFull "SaveData"

    if (-not (Test-Path (Join-Path $gameDir "index.html"))) {
        Write-Host "ERROR: game\index.html not found in: $rootFull" -ForegroundColor Red
        exit 1
    }

    if (-not (Test-Path $saveDir)) {
        New-Item -ItemType Directory -Path $saveDir -Force | Out-Null
    }

    $serverCode = @'
using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;

public sealed class VampirePortableHttpServer
{
    private readonly string _gameDir;
    private readonly string _saveFile;
    private readonly object _saveLock = new object();
    private readonly Dictionary<string, string> _mimeTypes;
    private TcpListener _listener;
    private volatile bool _running;

    public int Port { get; private set; }

    public VampirePortableHttpServer(string gameDir, string saveDir)
    {
        _gameDir = Path.GetFullPath(gameDir);
        if (!_gameDir.EndsWith(Path.DirectorySeparatorChar.ToString()))
            _gameDir += Path.DirectorySeparatorChar;
        _saveFile = Path.Combine(Path.GetFullPath(saveDir), "crimson_save.json");

        _mimeTypes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        _mimeTypes[".html"] = "text/html; charset=utf-8";
        _mimeTypes[".htm"] = "text/html; charset=utf-8";
        _mimeTypes[".js"] = "application/javascript; charset=utf-8";
        _mimeTypes[".wasm"] = "application/wasm";
        _mimeTypes[".data"] = "application/octet-stream";
        _mimeTypes[".css"] = "text/css; charset=utf-8";
        _mimeTypes[".json"] = "application/json; charset=utf-8";
        _mimeTypes[".png"] = "image/png";
        _mimeTypes[".jpg"] = "image/jpeg";
        _mimeTypes[".jpeg"] = "image/jpeg";
        _mimeTypes[".ico"] = "image/x-icon";
        _mimeTypes[".svg"] = "image/svg+xml";
        _mimeTypes[".txt"] = "text/plain; charset=utf-8";
        _mimeTypes[".unityweb"] = "application/octet-stream";
    }

    public bool Start(int startPort, int endPort)
    {
        for (int p = startPort; p <= endPort; p++)
        {
            TcpListener candidate = null;
            try
            {
                candidate = new TcpListener(IPAddress.Loopback, p);
                candidate.Start(64);
                _listener = candidate;
                Port = p;
                _running = true;
                Thread acceptThread = new Thread(AcceptLoop);
                acceptThread.IsBackground = true;
                acceptThread.Start();
                return true;
            }
            catch
            {
                if (candidate != null)
                {
                    try { candidate.Stop(); } catch { }
                }
            }
        }
        return false;
    }

    public void Stop()
    {
        _running = false;
        if (_listener != null)
        {
            try { _listener.Stop(); } catch { }
        }
    }

    private void AcceptLoop()
    {
        while (_running)
        {
            try
            {
                TcpClient client = _listener.AcceptTcpClient();
                ThreadPool.QueueUserWorkItem(HandleClient, client);
            }
            catch
            {
                if (!_running) break;
            }
        }
    }

    private void HandleClient(object state)
    {
        TcpClient client = (TcpClient)state;
        try
        {
            client.ReceiveTimeout = 10000;
            client.SendTimeout = 30000;
            using (NetworkStream stream = client.GetStream())
            {
                byte[] headerBuf = ReadHeaderBytes(stream);
                if (headerBuf == null || headerBuf.Length == 0) return;

                int headerEnd = FindHeaderEnd(headerBuf);
                if (headerEnd < 0) return;

                string headerText = Encoding.ASCII.GetString(headerBuf, 0, headerEnd);
                string[] lines = headerText.Split(new string[] { "\r\n" }, StringSplitOptions.None);
                if (lines.Length == 0) return;

                string[] reqParts = lines[0].Split(' ');
                if (reqParts.Length < 2) return;

                string method = reqParts[0].ToUpperInvariant();
                string rawTarget = reqParts[1];
                int qIdx = rawTarget.IndexOf('?');
                string urlPath = qIdx >= 0 ? rawTarget.Substring(0, qIdx) : rawTarget;
                urlPath = Uri.UnescapeDataString(urlPath);

                int contentLength = 0;
                for (int i = 1; i < lines.Length; i++)
                {
                    int colon = lines[i].IndexOf(':');
                    if (colon <= 0) continue;
                    string k = lines[i].Substring(0, colon).Trim();
                    if (k.Equals("Content-Length", StringComparison.OrdinalIgnoreCase))
                    {
                        int parsed;
                        if (int.TryParse(lines[i].Substring(colon + 1).Trim(), out parsed) && parsed > 0)
                            contentLength = parsed;
                    }
                }

                int bodyStart = headerEnd + 4;
                int alreadyRead = headerBuf.Length - bodyStart;

                if (urlPath.Equals("/__portable_save", StringComparison.OrdinalIgnoreCase))
                {
                    HandlePortableSave(stream, method, headerBuf, bodyStart, alreadyRead, contentLength);
                    return;
                }

                if (method != "GET" && method != "HEAD")
                {
                    SendSimple(stream, 405, "Method Not Allowed", "text/plain", new byte[0], false);
                    return;
                }

                if (string.IsNullOrEmpty(urlPath) || urlPath == "/")
                    urlPath = "/index.html";

                string rel = urlPath.TrimStart('/').Replace('/', Path.DirectorySeparatorChar);
                string fullPath = Path.GetFullPath(Path.Combine(_gameDir, rel));
                if (!fullPath.StartsWith(_gameDir, StringComparison.OrdinalIgnoreCase))
                {
                    SendSimple(stream, 403, "Forbidden", "text/plain", new byte[0], false);
                    return;
                }

                if (!File.Exists(fullPath))
                {
                    SendSimple(stream, 404, "Not Found", "text/plain", Encoding.UTF8.GetBytes("Not Found"), method == "HEAD");
                    return;
                }

                string ext = Path.GetExtension(fullPath);
                string mime;
                if (string.IsNullOrEmpty(ext) || !_mimeTypes.TryGetValue(ext, out mime))
                    mime = "application/octet-stream";

                FileInfo fi = new FileInfo(fullPath);
                WriteResponseHeaders(stream, 200, "OK", mime, fi.Length);
                if (method != "HEAD")
                {
                    using (FileStream fs = new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                    {
                        byte[] buf = new byte[65536];
                        int n;
                        while ((n = fs.Read(buf, 0, buf.Length)) > 0)
                        {
                            stream.Write(buf, 0, n);
                        }
                    }
                }
                stream.Flush();
            }
        }
        catch
        {
        }
        finally
        {
            try { client.Close(); } catch { }
        }
    }

    private void HandlePortableSave(NetworkStream stream, string method, byte[] headerBuf, int bodyStart, int alreadyRead, int contentLength)
    {
        if (method == "GET")
        {
            byte[] data = null;
            lock (_saveLock)
            {
                if (File.Exists(_saveFile))
                    data = File.ReadAllBytes(_saveFile);
            }
            if (data == null || data.Length == 0)
                SendSimple(stream, 204, "No Content", "application/json; charset=utf-8", new byte[0], false);
            else
                SendSimple(stream, 200, "OK", "application/json; charset=utf-8", data, false);
            return;
        }

        if (method == "POST")
        {
            if (contentLength <= 0 || contentLength > 4 * 1024 * 1024)
            {
                SendSimple(stream, 400, "Bad Request", "text/plain", new byte[0], false);
                return;
            }
            byte[] body = new byte[contentLength];
            int copied = Math.Min(alreadyRead, contentLength);
            if (copied > 0)
                Buffer.BlockCopy(headerBuf, bodyStart, body, 0, copied);
            while (copied < contentLength)
            {
                int n = stream.Read(body, copied, contentLength - copied);
                if (n <= 0) break;
                copied += n;
            }
            string text = Encoding.UTF8.GetString(body, 0, copied).Trim().TrimStart('\uFEFF');
            if (text.StartsWith("{"))
            {
                lock (_saveLock)
                {
                    string dir = Path.GetDirectoryName(_saveFile);
                    if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                        Directory.CreateDirectory(dir);
                    string tmp = _saveFile + ".tmp";
                    File.WriteAllText(tmp, text, Encoding.UTF8);
                    if (File.Exists(_saveFile)) File.Delete(_saveFile);
                    File.Move(tmp, _saveFile);
                }
            }
            SendSimple(stream, 200, "OK", "application/json; charset=utf-8", Encoding.UTF8.GetBytes("{\"ok\":true}"), false);
            return;
        }

        if (method == "DELETE")
        {
            lock (_saveLock)
            {
                if (File.Exists(_saveFile)) File.Delete(_saveFile);
                if (File.Exists(_saveFile + ".tmp")) File.Delete(_saveFile + ".tmp");
            }
            SendSimple(stream, 200, "OK", "application/json; charset=utf-8", Encoding.UTF8.GetBytes("{\"ok\":true}"), false);
            return;
        }

        SendSimple(stream, 405, "Method Not Allowed", "text/plain", new byte[0], false);
    }

    private static byte[] ReadHeaderBytes(NetworkStream stream)
    {
        using (MemoryStream ms = new MemoryStream())
        {
            byte[] buf = new byte[4096];
            while (ms.Length < 65536)
            {
                int n = stream.Read(buf, 0, buf.Length);
                if (n <= 0) break;
                ms.Write(buf, 0, n);
                byte[] cur = ms.ToArray();
                if (FindHeaderEnd(cur) >= 0) return cur;
            }
            return ms.ToArray();
        }
    }

    private static int FindHeaderEnd(byte[] data)
    {
        for (int i = 0; i <= data.Length - 4; i++)
        {
            if (data[i] == 13 && data[i + 1] == 10 && data[i + 2] == 13 && data[i + 3] == 10)
                return i;
        }
        return -1;
    }

    private static void WriteResponseHeaders(NetworkStream stream, int code, string reason, string contentType, long contentLength)
    {
        string hdr =
            "HTTP/1.1 " + code + " " + reason + "\r\n" +
            "Content-Type: " + contentType + "\r\n" +
            "Content-Length: " + contentLength + "\r\n" +
            "Cache-Control: no-cache, no-store, must-revalidate\r\n" +
            "Connection: close\r\n\r\n";
        byte[] bytes = Encoding.ASCII.GetBytes(hdr);
        stream.Write(bytes, 0, bytes.Length);
    }

    private static void SendSimple(NetworkStream stream, int code, string reason, string contentType, byte[] body, bool headOnly)
    {
        WriteResponseHeaders(stream, code, reason, contentType, body.Length);
        if (!headOnly && body.Length > 0)
            stream.Write(body, 0, body.Length);
        stream.Flush();
    }
}
'@

    function Open-GameUrl([string]$targetUrl) {
        Write-Host "Server ready at: $targetUrl" -ForegroundColor Green
        Write-Host "Portable save folder: $saveDir" -ForegroundColor Cyan
        Write-Host ""
        Write-Host "Opening your web browser... (If it does not open, paste the URL above into Firefox or Chrome.)"
        Write-Host "Keep this window open while playing. Press Ctrl+C or close this window to exit."
        try {
            Start-Process $targetUrl
        } catch {
            try {
                cmd.exe /c start "" "$targetUrl" | Out-Null
            } catch {
                Write-Host "Open this URL manually in your browser: $targetUrl" -ForegroundColor Yellow
            }
        }
    }

    function Start-PurePowerShellServer([string]$gDir, [string]$sDir) {
        $gamePrefix = [System.IO.Path]::GetFullPath($gDir).TrimEnd('\') + '\'
        $saveFile = Join-Path ([System.IO.Path]::GetFullPath($sDir)) "crimson_save.json"
        $mimeMap = @{
            ".html" = "text/html; charset=utf-8"
            ".htm"  = "text/html; charset=utf-8"
            ".js"   = "application/javascript; charset=utf-8"
            ".wasm" = "application/wasm"
            ".data" = "application/octet-stream"
            ".css"  = "text/css; charset=utf-8"
            ".json" = "application/json; charset=utf-8"
            ".png"  = "image/png"
            ".ico"  = "image/x-icon"
            ".svg"  = "image/svg+xml"
            ".txt"  = "text/plain; charset=utf-8"
        }

        $listener = $null
        $chosenPort = 0
        for ($p = 48713; $p -le 48730; $p++) {
            try {
                $cand = New-Object System.Net.Sockets.TcpListener([System.Net.IPAddress]::Loopback, $p)
                $cand.Start(32)
                $listener = $cand
                $chosenPort = $p
                break
            } catch {
                if ($cand) { try { $cand.Stop() } catch {} }
            }
        }
        if (-not $listener) {
            throw "Could not bind any local loopback port (48713-48730)."
        }

        Open-GameUrl ("http://127.0.0.1:" + $chosenPort + "/")

        try {
            while ($true) {
                $client = $listener.AcceptTcpClient()
                try {
                    $client.ReceiveTimeout = 10000
                    $client.SendTimeout = 30000
                    $stream = $client.GetStream()
                    $reader = New-Object System.IO.StreamReader($stream, [System.Text.Encoding]::ASCII)
                    $reqLine = $reader.ReadLine()
                    if ([string]::IsNullOrEmpty($reqLine)) { continue }
                    $contentLen = 0
                    while ($true) {
                        $line = $reader.ReadLine()
                        if ([string]::IsNullOrEmpty($line)) { break }
                        if ($line -match '^(?i)Content-Length:\s*(\d+)') {
                            $contentLen = [int]$Matches[1]
                        }
                    }
                    $parts = $reqLine.Split(' ')
                    if ($parts.Length -lt 2) { continue }
                    $method = $parts[0].ToUpperInvariant()
                    $rawPath = ($parts[1] -split '\?')[0]
                    $urlPath = [System.Uri]::UnescapeDataString($rawPath)

                    if ($urlPath -ieq "/__portable_save") {
                        if ($method -eq "GET") {
                            if (Test-Path $saveFile) {
                                $bytes = [System.IO.File]::ReadAllBytes($saveFile)
                                $hdr = [System.Text.Encoding]::ASCII.GetBytes("HTTP/1.1 200 OK`r`nContent-Type: application/json; charset=utf-8`r`nContent-Length: $($bytes.Length)`r`nCache-Control: no-store`r`nConnection: close`r`n`r`n")
                                $stream.Write($hdr, 0, $hdr.Length)
                                $stream.Write($bytes, 0, $bytes.Length)
                            } else {
                                $hdr = [System.Text.Encoding]::ASCII.GetBytes("HTTP/1.1 204 No Content`r`nContent-Length: 0`r`nConnection: close`r`n`r`n")
                                $stream.Write($hdr, 0, $hdr.Length)
                            }
                        } elseif ($method -eq "POST" -and $contentLen -gt 0 -and $contentLen -le 4194304) {
                            $chars = New-Object char[] $contentLen
                            $readTotal = 0
                            while ($readTotal -lt $contentLen) {
                                $r = $reader.Read($chars, $readTotal, $contentLen - $readTotal)
                                if ($r -le 0) { break }
                                $readTotal += $r
                            }
                            $txt = (New-Object string($chars, 0, $readTotal)).Trim()
                            if ($txt.StartsWith("{")) {
                                [System.IO.File]::WriteAllText($saveFile, $txt, [System.Text.Encoding]::UTF8)
                            }
                            $ok = [System.Text.Encoding]::UTF8.GetBytes('{"ok":true}')
                            $hdr = [System.Text.Encoding]::ASCII.GetBytes("HTTP/1.1 200 OK`r`nContent-Type: application/json`r`nContent-Length: $($ok.Length)`r`nConnection: close`r`n`r`n")
                            $stream.Write($hdr, 0, $hdr.Length)
                            $stream.Write($ok, 0, $ok.Length)
                        } elseif ($method -eq "DELETE") {
                            if (Test-Path $saveFile) { Remove-Item $saveFile -Force }
                            $ok = [System.Text.Encoding]::UTF8.GetBytes('{"ok":true}')
                            $hdr = [System.Text.Encoding]::ASCII.GetBytes("HTTP/1.1 200 OK`r`nContent-Type: application/json`r`nContent-Length: $($ok.Length)`r`nConnection: close`r`n`r`n")
                            $stream.Write($hdr, 0, $hdr.Length)
                            $stream.Write($ok, 0, $ok.Length)
                        }
                        $stream.Flush()
                        continue
                    }

                    if ($urlPath -eq "/" -or [string]::IsNullOrEmpty($urlPath)) { $urlPath = "/index.html" }
                    $rel = $urlPath.TrimStart('/').Replace('/', '\')
                    $full = [System.IO.Path]::GetFullPath((Join-Path $gamePrefix $rel))
                    if (-not $full.StartsWith($gamePrefix, [System.StringComparison]::OrdinalIgnoreCase) -or -not (Test-Path $full -PathType Leaf)) {
                        $hdr = [System.Text.Encoding]::ASCII.GetBytes("HTTP/1.1 404 Not Found`r`nContent-Length: 0`r`nConnection: close`r`n`r`n")
                        $stream.Write($hdr, 0, $hdr.Length)
                        $stream.Flush()
                        continue
                    }
                    $ext = [System.IO.Path]::GetExtension($full).ToLowerInvariant()
                    $mime = if ($mimeMap.ContainsKey($ext)) { $mimeMap[$ext] } else { "application/octet-stream" }
                    $fi = New-Object System.IO.FileInfo($full)
                    $hdr = [System.Text.Encoding]::ASCII.GetBytes("HTTP/1.1 200 OK`r`nContent-Type: $mime`r`nContent-Length: $($fi.Length)`r`nCache-Control: no-cache`r`nConnection: close`r`n`r`n")
                    $stream.Write($hdr, 0, $hdr.Length)
                    if ($method -ne "HEAD") {
                        $fs = [System.IO.File]::OpenRead($full)
                        try {
                            $buf = New-Object byte[] 65536
                            while (($n = $fs.Read($buf, 0, $buf.Length)) -gt 0) {
                                $stream.Write($buf, 0, $n)
                            }
                        } finally {
                            $fs.Close()
                        }
                    }
                    $stream.Flush()
                } catch {
                } finally {
                    try { $client.Close() } catch {}
                }
            }
        } finally {
            try { $listener.Stop() } catch {}
        }
    }

    $usedCSharp = $false
    try {
        if (-not ("VampirePortableHttpServer" -as [type])) {
            Add-Type -TypeDefinition $serverCode -ErrorAction Stop
        }
        $usedCSharp = $true
    } catch {
        Write-Host "Note: Using built-in PowerShell server fallback." -ForegroundColor Yellow
        $usedCSharp = $false
    }

    if ($usedCSharp) {
        $server = New-Object VampirePortableHttpServer($gameDir, $saveDir)
        if (-not $server.Start(48713, 48730)) {
            throw "Could not bind any local loopback port (48713-48730)."
        }

        Open-GameUrl ("http://127.0.0.1:" + $server.Port + "/")

        try {
            while ($true) {
                Start-Sleep -Seconds 1
            }
        } finally {
            $server.Stop()
        }
    } else {
        Start-PurePowerShellServer -gDir $gameDir -sDir $saveDir
    }
} catch {
    Write-Host ""
    Write-Host "ERROR: $($_.Exception.Message)" -ForegroundColor Red
    exit 1
}
