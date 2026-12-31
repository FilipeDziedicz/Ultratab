import assert from "node:assert/strict";
import { describe, it } from "node:test";
import { validateLocalAddress } from "../url.js";

describe("validateLocalAddress", () => {
  it("accepts localhost, 127.0.0.1, and ::1 with ports and paths", () => {
    const cases = [
      ["http://localhost:3000/app", "http://localhost:3000/app"],
      ["https://127.0.0.1:8443/status", "https://127.0.0.1:8443/status"],
      ["http://[::1]:8080/docs", "http://[::1]:8080/docs"],
      ["localhost:5173", "http://localhost:5173/"],
      ["https://localhost", "https://localhost/"],
    ];
    for (const [input, url] of cases) {
      assert.deepEqual(validateLocalAddress(input), { ok: true, url });
    }
  });

  it("rejects remote hosts and lookalikes", () => {
    for (const input of [
      "https://example.com",
      "http://localhost.evil.com",
      "http://127.0.0.1.nip.io",
      "http://0.0.0.0:3000",
      "http://192.168.0.1",
    ]) {
      const result = validateLocalAddress(input);
      assert.equal(result.ok, false);
      assert.match(result.error, /Only local addresses are allowed/);
    }
  });

  it("rejects non-http schemes and credentials", () => {
    assert.equal(validateLocalAddress("file:///tmp/app.html").ok, false);
    assert.equal(validateLocalAddress("javascript:alert(1)").ok, false);
    assert.equal(validateLocalAddress("http://user:pass@localhost:3000").ok, false);
  });
});
