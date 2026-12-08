// The patterns the moderation workflow (.github/workflows/moderation.yml, ADR 0020) looks for in issues and comments
// written by people outside the project. This is the one place to add, remove or tune a pattern; the tests in
// scripts/tests/moderation.test.js show what each one is meant to catch and to leave alone.
//
// "strong" rules hide the text on their own: they describe commands that run code from the internet, which nobody
// needs to paste into a mod manager's issue. "weak" rules are common in honest posts too (a Dropbox link, a .zip, the
// word "password"), so the text is hidden only when at least WEAK_RULES_NEEDED different weak rules match. The usual
// lure ("download the fix: <file host>/fix.zip, password: 1234") matches three.
//
// Patterns run on normalized text (see moderate.js): Unicode NFKC, zero-width characters removed, PowerShell's escape
// backtick inside a word removed, and links to this repository replaced by "[repository link]".
"use strict";

const WEAK_RULES_NEEDED = 2;

const FILE_HOSTS = [
  "mediafire\\.com",
  "mega\\.nz",
  "mega\\.co\\.nz",
  "dropbox\\.com",
  "dropboxusercontent\\.com",
  "drive\\.google\\.com",
  "1drv\\.ms",
  "onedrive\\.live\\.com",
  "gofile\\.io",
  "pixeldrain\\.com",
  "catbox\\.moe",
  "transfer\\.sh",
  "wetransfer\\.com",
  "we\\.tl",
  "sendspace\\.com",
  "4shared\\.com",
  "files\\.fm",
  "krakenfiles\\.com",
  "anonfiles\\.com",
  "qu\\.ax",
  "bit\\.ly",
  "tinyurl\\.com",
  "t\\.ly",
  "is\\.gd",
  "cutt\\.ly",
  "rebrand\\.ly",
  "shorturl\\.at",
];

const RISKY_EXTENSIONS = "zip|rar|7z|exe|msi|scr|bat|cmd|ps1|vbs|hta|lnk|iso|jar";

const RULES = [
  // Strong: running downloaded or hidden code.
  { name: "powershell-invoke-expression", strength: "strong", pattern: /\b(?:iex|invoke-expression)\b/i },
  {
    name: "powershell-encoded-command",
    strength: "strong",
    pattern: /\b(?:powershell|pwsh)(?:\.exe)?\b[^\n]*\s-(?:e|ec|enc|encodedcommand)(?:\s|$)/im,
  },
  { name: "powershell-format-obfuscation", strength: "strong", pattern: /-f\s*["'][^"'\n]*["']\s*,\s*["']/i },
  { name: "mshta", strength: "strong", pattern: /\bmshta(?:\.exe)?\b/i },
  { name: "certutil-download", strength: "strong", pattern: /\bcertutil(?:\.exe)?\b[^\n]*-urlcache/i },
  { name: "regsvr32-remote-script", strength: "strong", pattern: /\bregsvr32(?:\.exe)?\b[^\n]*\/i:\s*https?:/i },
  { name: "pipe-to-shell", strength: "strong", pattern: /\b(?:curl|wget)\b[^\n|]*\|\s*(?:sudo\s+)?(?:ba|z)?sh\b/i },

  // Weak: each alone is common in honest posts.
  { name: "file-host-link", strength: "weak", pattern: new RegExp(`(?:^|[^\\w.-])(?:[\\w-]+\\.)*(?:${FILE_HOSTS.join("|")})(?:[/:?#]|\\b)`, "i") },
  {
    name: "archive-or-executable-link",
    strength: "weak",
    pattern: new RegExp(`https?://\\S+?\\.(?:${RISKY_EXTENSIONS})(?=[?#)\\]>"'\\s]|$)`, "im"),
  },
  { name: "password-hint", strength: "weak", pattern: /\b(?:pass(?:word|code|wd)?|pw)\s*(?:[:=]|is\b)/i },
  {
    name: "download-cradle",
    strength: "weak",
    pattern: /\b(?:irm|iwr|invoke-restmethod|invoke-webrequest|downloadstring|downloadfile|start-bitstransfer|net\.webclient)\b/i,
  },
  { name: "run-dialog-lure", strength: "weak", pattern: /\b(?:win(?:dows)?(?:\s*key)?\s*\+\s*r\b|run dialog)/i },
  { name: "base64-decode", strength: "weak", pattern: /\bfrombase64string\b/i },
];

module.exports = { RULES, WEAK_RULES_NEEDED };
