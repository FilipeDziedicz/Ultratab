const ALLOWED_HOSTS = new Set(["localhost", "127.0.0.1", "::1"]);
const HAS_AUTHORITY_SCHEME = /^[a-zA-Z][a-zA-Z\d+.-]*:\/\//;
const BARE_SCHEME = /^(javascript|data|file|blob|about|chrome|chrome-extension|mailto|vbscript):/i;

export const LOCAL_ADDRESS_HINT =
  "Use http or https on localhost, 127.0.0.1, or ::1. A port and path are allowed.";

export const LOCAL_ADDRESS_REJECT =
  "Only local addresses are allowed. Use http or https on localhost, 127.0.0.1, or ::1.";

function hostIsAllowed(hostname) {
  let host = String(hostname || "").toLowerCase();
  if (host.startsWith("[") && host.endsWith("]")) {
    host = host.slice(1, -1);
  }
  if (host.endsWith(".")) {
    host = host.slice(0, -1);
  }
  return ALLOWED_HOSTS.has(host);
}

/**
 * Accept http(s) URLs whose host is localhost, 127.0.0.1, or ::1.
 * A missing scheme is treated as http. Other hosts are rejected.
 */
export function validateLocalAddress(input) {
  const raw = String(input ?? "").trim();
  if (!raw) {
    return { ok: false, error: "Enter a local address." };
  }

  if (BARE_SCHEME.test(raw)) {
    return {
      ok: false,
      error: "Only http and https addresses are allowed.",
    };
  }

  const withScheme = HAS_AUTHORITY_SCHEME.test(raw) ? raw : `http://${raw}`;
  let parsed;
  try {
    parsed = new URL(withScheme);
  } catch {
    return { ok: false, error: "That address is not a valid URL." };
  }

  if (parsed.protocol !== "http:" && parsed.protocol !== "https:") {
    return {
      ok: false,
      error: "Only http and https addresses are allowed.",
    };
  }

  if (parsed.username || parsed.password) {
    return {
      ok: false,
      error: "Addresses with a username or password are not allowed.",
    };
  }

  if (!hostIsAllowed(parsed.hostname)) {
    return { ok: false, error: LOCAL_ADDRESS_REJECT };
  }

  return { ok: true, url: parsed.href };
}
