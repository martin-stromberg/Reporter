# Licensed under the PolyForm Noncommercial License 1.0.0 - see the LICENSE file in the project root for details.

"""Manual test feed server for on-device iOS verification (issue #226).

Serves plain-HTTP test endpoints on 0.0.0.0:8080 so an iOS device or simulator
on the same network can add cleartext feeds and the transport behavior can be
verified by hand:

  /feeds/<name>.xml     valid RSS feed whose channel title carries <name>
  /redirect-chain       302 -> /redirect-chain-hop -> /feeds/redirect-chain.xml
  /redirect-loop        302 onto itself; /loop-stats shows the hit count
  /loop-stats           JSON {"count": n} of /redirect-loop hits
  /loop-stats/reset     resets the loop counter
  /images/<name>.png    valid PNG; /images/remote-followup.png hits are counted
  /image-stats          JSON {"count": n} of remote-followup.png hits

Usage:  python scripts/devtools/TestFeedServer.py [port]
"""

import base64
import json
import sys
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer

# A valid 64x48 PNG, same bytes as the E2E StubFeedServer image.
STUB_IMAGE_BASE64 = (
    "iVBORw0KGgoAAAANSUhEUgAAAEAAAAAwCAYAAAChS3wfAAAAAXNSR0IArs4c6QAAAARnQU1BAACxjwv8YQUAAAAJcEhZcwAADsMAAA7DAcdvqGQAAAC5SURBVGhD7dChbQQBFEPBrS6FpZfrIP1t+JDD1n9giIEl+/n5/Xsvewyu6QCDazrA4JoOMLjm6wHv55nmHnWAgSxc4x51gIEsXOMedYCBLFzjHnWAgSxc4x51gIEsXOMedYCBLFzjHnWAgSxc4x51gIEsXOMedYCBLFzjHnWAwTUdYHBNBxhc0wEG15w/4B9CubXDbrBBzQAAAABJRU5ErkJggg=="
)

PNG_BYTES = base64.b64decode(STUB_IMAGE_BASE64)

FEED_TEMPLATE = """<?xml version="1.0" encoding="utf-8"?>
<rss version="2.0">
  <channel>
    <title>Test Feed {name}</title>
    <link>{base}/site</link>
    <description>Manual test feed for iOS transport verification.</description>
    <item>
      <title>{name} article</title>
      <link>{base}/article/{name}-1</link>
      <guid>{name}-article-1</guid>
      <pubDate>Wed, 17 Sep 2025 10:00:00 GMT</pubDate>
      <enclosure url="{base}/images/article.png" type="image/png" length="292"/>
      <description><![CDATA[<p>Article body with an inline <img src="{base}/images/article.png" /> image.</p><p>Follow-up remote <img src="{base}/images/remote-followup.png" /> image.</p>]]></description>
    </item>
  </channel>
</rss>
"""


class Handler(BaseHTTPRequestHandler):
    loop_hits = 0
    followup_image_hits = 0

    def _send(self, status, body, content_type="text/plain; charset=utf-8", headers=None):
        data = body.encode("utf-8") if isinstance(body, str) else body
        self.send_response(status)
        self.send_header("Content-Type", content_type)
        self.send_header("Content-Length", str(len(data)))
        for key, value in (headers or {}).items():
            self.send_header(key, value)
        self.end_headers()
        self.wfile.write(data)

    def _redirect(self, location):
        self.send_response(302)
        self.send_header("Location", location)
        self.send_header("Content-Length", "0")
        self.end_headers()

    def _base_url(self):
        host = self.headers.get("Host", "localhost")
        return f"http://{host}"

    def do_GET(self):  # noqa: N802 - stdlib handler naming convention
        path = self.path.split("?", 1)[0]

        if path == "/redirect-loop":
            Handler.loop_hits += 1
            self._redirect("/redirect-loop")
            return

        if path == "/loop-stats":
            self._send(200, json.dumps({"count": Handler.loop_hits}), "application/json")
            return

        if path == "/loop-stats/reset":
            Handler.loop_hits = 0
            self._send(200, "ok")
            return

        if path == "/redirect-chain":
            self._redirect("/redirect-chain-hop")
            return

        if path == "/redirect-chain-hop":
            self._redirect("/feeds/redirect-chain.xml")
            return

        if path == "/image-stats":
            self._send(200, json.dumps({"count": Handler.followup_image_hits}), "application/json")
            return

        if path == "/images/remote-followup.png":
            Handler.followup_image_hits += 1
            self._send(200, PNG_BYTES, "image/png")
            return

        if path.startswith("/images/") and path.endswith(".png"):
            self._send(200, PNG_BYTES, "image/png")
            return

        if path.startswith("/feeds/") and path.endswith(".xml"):
            name = path[len("/feeds/"):-len(".xml")]
            body = FEED_TEMPLATE.replace("{name}", name).replace("{base}", self._base_url())
            self._send(200, body, "application/rss+xml")
            return

        self._send(404, "not found")

    def log_message(self, fmt, *args):
        sys.stdout.write("%s - %s\n" % (self.address_string(), fmt % args))


def main():
    port = int(sys.argv[1]) if len(sys.argv) > 1 else 8080
    server = ThreadingHTTPServer(("0.0.0.0", port), Handler)
    print(f"TestFeedServer listening on http://0.0.0.0:{port} — reachable from devices on the same network.")
    try:
        server.serve_forever()
    except KeyboardInterrupt:
        server.shutdown()


if __name__ == "__main__":
    main()
