#!/usr/bin/env python3
"""Static server for the Unity WebGL build.

Unity's loader requests WebGL.wasm.gz / .data.gz / .framework.js.gz directly
(gzip compression, decompression-fallback disabled), so the server must send
`Content-Encoding: gzip` and the *decompressed* MIME type for each file.
A plain `python -m http.server` does neither, which makes the loader fail with
"Unable to parse Build/WebGL.framework.js.gz".
"""

import http.server
import os
import socketserver
import sys

PORT = int(sys.argv[1]) if len(sys.argv) > 1 else 8080
DIRECTORY = os.path.join(os.path.dirname(os.path.abspath(__file__)), "WebGL")


class UnityWebGLHandler(http.server.SimpleHTTPRequestHandler):
    def __init__(self, *args, **kwargs):
        super().__init__(*args, directory=DIRECTORY, **kwargs)

    def guess_type(self, path):
        p = path.lower()
        if p.endswith(".wasm.gz") or p.endswith(".wasm"):
            return "application/wasm"
        if p.endswith(".js.gz") or p.endswith(".js"):
            return "application/javascript"
        if p.endswith(".data.gz") or p.endswith(".data"):
            return "application/octet-stream"
        return super().guess_type(path)

    def end_headers(self):
        path = self.path.split("?", 1)[0]
        if path.endswith(".gz"):
            self.send_header("Content-Encoding", "gzip")
        # Never cache during local testing so rebuilds show up immediately.
        self.send_header("Cache-Control", "no-store")
        super().end_headers()

    def log_message(self, fmt, *args):
        sys.stderr.write("[serve_webgl] " + (fmt % args) + "\n")


class Server(socketserver.ThreadingTCPServer):
    allow_reuse_address = True
    daemon_threads = True


if __name__ == "__main__":
    if not os.path.isdir(DIRECTORY):
        sys.exit(f"WebGL build folder not found: {DIRECTORY}")
    with Server(("127.0.0.1", PORT), UnityWebGLHandler) as httpd:
        print(f"Serving Unity WebGL build at http://127.0.0.1:{PORT}/  (dir: {DIRECTORY})")
        httpd.serve_forever()
