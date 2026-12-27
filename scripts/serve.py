#!/usr/bin/env python3
"""Static server for the Unity WebGL build.

python3 -m http.server does not know .wasm/.data MIME types on every Python
version, and a wrong Content-Type makes the browser refuse to instantiate the
WebAssembly module - the page then sits on Unity's loading bar forever. This
serves the right types and adds the cross-origin isolation headers Unity wants.
"""
import functools
import http.server
import mimetypes
import os
import sys

PORT = int(sys.argv[1]) if len(sys.argv) > 1 else 8080
ROOT = sys.argv[2] if len(sys.argv) > 2 else "build/WebGL"

mimetypes.add_type("application/wasm", ".wasm")
mimetypes.add_type("application/octet-stream", ".data")
mimetypes.add_type("application/octet-stream", ".mem")
mimetypes.add_type("text/javascript", ".js")
mimetypes.add_type("application/json", ".json")


class Handler(http.server.SimpleHTTPRequestHandler):
    def end_headers(self):
        self.send_header("Cross-Origin-Opener-Policy", "same-origin")
        self.send_header("Cross-Origin-Embedder-Policy", "require-corp")
        self.send_header("Cache-Control", "no-store")
        super().end_headers()

    def log_message(self, fmt, *args):
        sys.stderr.write("%s %s\n" % (self.address_string(), fmt % args))


handler = functools.partial(Handler, directory=ROOT)
print("serving %s on %d" % (os.path.abspath(ROOT), PORT), flush=True)
http.server.ThreadingHTTPServer(("127.0.0.1", PORT), handler).serve_forever()
